#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Part C: position and colors of the health and fuel bar at different levels and screen sizes.
public class ClusterProbe : Probe
{
    int W = 1080, H = 1920;
    Texture2D shot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Launch<ClusterProbe>("C");
    }

    IEnumerator Shot(string n)
    {
        PlayModeWindow.SetCustomRenderingResolution((uint) W, (uint) H, "probe");
        yield return Frames(3);
        var c = FindFirstObjectByType<UIController>().GetComponentInParent<Canvas>().rootCanvas;
        var cam = Camera.main;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var old = c.renderMode;
        cam.targetTexture = rt;
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 5;
        yield return null;
        yield return null;
        cam.Render();
        RenderTexture.active = rt;
        if (shot)
            Destroy(shot);
        shot = new Texture2D(W, H, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        shot.Apply();
        SaveScreenshot(shot, n);
        RenderTexture.active = null;
        cam.targetTexture = null;
        c.renderMode = old;
        yield return Frames(2);
    }

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    static bool Near(Color a, int r, int g, int b, int tol = 10) => Mathf.Abs(a.r * 255 - r) <= tol && Mathf.Abs(a.g * 255 - g) <= tol && Mathf.Abs(a.b * 255 - b) <= tol;

    // color at a point of the 1080 x 540 cluster, measured from its top left corner
    Color At(float x, float y)
    {
        float s = W / 1080f;
        return shot.GetPixel((int) (x * s), (int) ((540 - y) * s));
    }

    IEnumerator Start()
    {
        yield return Frames(3);
        RemoveRealDevices();
        var pc = FindFirstObjectByType<PlayerController>();
        var ui = FindFirstObjectByType<UIController>();
        var sp = FindFirstObjectByType<ObstacleSpawnerController>();
        pc.enabled = false;
        Destroy(sp.gameObject);
        yield return Frames(1);
        foreach (var o in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
            if (!o.GetComponentInParent<PlayerController>() && o.isTrigger)
            {
                Console.WriteLine("PROBE removed " + o.name);
                Destroy(o.gameObject);
            }
        yield return Frames(2);
        var bars = new[] { F<Image>(ui, "healthBar"), F<Image>(ui, "fuelBar") };
        string[] n = { "health", "fuel" };
        int score = 0;
        IEnumerator Settle()
        {
            int i = 0;
            while (i++ < 3000 && (Mathf.Abs(bars[0].rectTransform.anchoredPosition.y - F<float>(ui, "targetHealthY")) > .02f || Mathf.Abs(bars[1].rectTransform.anchoredPosition.y - F<float>(ui, "targetFuelY")) > .02f))
                yield return Frames(1);
        }
        foreach (var (h, f, s, size) in new[] { (100, 100, 0, 1080), (62, 38, 47, 1080), (75, 50, 86, 1080), (20, 15, 128, 1080), (62, 38, 128, 904), (90, 3, 130, 1010), (-40, 0, 131, 1080), (140, 101, 132, 1080) })
        {
            W = size;
            H = size * 16 / 9;
            ui.UpdateHealth(h);
            ui.UpdateFuel(f);
            while (score < s)
            {
                ui.IncreaseScore();
                score++;
            }
            yield return Settle();
            if (h <= 25 || f <= 25)
                yield return new WaitForSeconds(.6f);
            string id = $"{h}_{f}_{size}";
            yield return Shot("game_" + id);
            for (int k = 0; k < 2; k++)
            {
                float v = Mathf.Clamp01((k == 0 ? h : f) / 100f), want = 42.5f + (1 - v) * 455, cx = k == 0 ? 215 : 865;
                var bar = bars[k].rectTransform;
                var needle = (RectTransform) bar.Find("Needle");
                var a = new Vector3[4];
                var b = new Vector3[4];
                bar.GetWorldCorners(a);
                needle.GetWorldCorners(b);
                Check($"{id} {n[k]}: needle sits on the bar's edge", (a[1] - b[1]).magnitude < .02f && (a[2] - b[2]).magnitude < .02f, a[1] + " " + b[1]);
                // x inside the band at a given height, from the drawn lines
                float X(float y)
                {
                    float l = y < 189 ? Mathf.Lerp(222, 92, (y - 42) / 147) : Mathf.Lerp(92, 232, (y - 189) / 308);
                    return k == 0 ? l + 60 : 1080 - l - 60;
                }
                int top = -1, bot = -1;
                for (int y = 44; y < 497; y++)
                {
                    if (Near(At(X(y), y), 255, 255, 255, 30))
                    {
                        if (top < 0)
                            top = y;
                        bot = y;
                    }
                }
                if (v > .03f)
                    Check($"{id} {n[k]}: white line drawn at the value", Mathf.Abs(top - Mathf.Max(want, 44)) <= 2 && Mathf.Abs(bot - (want + 10)) <= 2, $"rows {top}-{bot} want {want:0}-{want + 10:0}");
                else
                    Check($"{id} {n[k]}: no line when empty", v > 0 || top < 0, $"rows {top}-{bot}");
                if (want + 25 < 495)
                {
                    var c = At(X(want + 25), want + 25);
                    Check($"{id} {n[k]}: fill colour", k == 0 ? Near(c, 16, 100, 212) : Near(c, 208, 16, 42), Hex(c));
                }
                if (want > 70)
                {
                    var c = At(X(want - 20), want - 20);
                    Check($"{id} {n[k]}: empty band tinted", k == 0 ? Near(c, 9, 32, 62) : Near(c, 56, 12, 24), Hex(c));
                }
            }
        }
        // corners of the cluster are plain black, right inner line is red
        Check("plain black background", Near(At(20, 300), 0, 0, 0, 3) && Near(At(1060, 8), 0, 0, 0, 3) && Near(At(540, 520), 0, 0, 0, 3), Hex(At(20, 300)) + " " + Hex(At(1060, 8)));
        // Real crashes and a real fuel can move the needles. The car only runs until the hit, because the
        // fuel bar never comes to rest while fuel burns.
        W = 1080;
        H = 1920;
        ui.UpdateHealth(100);
        ui.UpdateFuel(100);
        foreach (var name in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("obstacle") || p.ToLower().Contains("fuel") || p.ToLower().Contains("can")))
        {
            S(pc, "health", 100);
            S(pc, "fuel", 60);
            ui.UpdateHealth(100);
            ui.UpdateFuel(60);
            yield return Settle();
            pc.enabled = true;
            var o = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(name));
            o.transform.position = pc.transform.position;
            yield return new WaitForSeconds(.3f);
            pc.enabled = false;
            if (o)
                Destroy(o);
            yield return Settle();
            int h = F<int>(pc, "health"), f = F<int>(pc, "fuel");
            Check($"hit {System.IO.Path.GetFileNameWithoutExtension(name)}: bars show health {h} and fuel {f}", (h < 100 || f > 60) && Mathf.Abs(bars[0].rectTransform.anchoredPosition.y - (h - 100) * 4.55f) < .1f && Mathf.Abs(bars[1].rectTransform.anchoredPosition.y - (f - 100) * 4.55f) < .1f, bars[0].rectTransform.anchoredPosition.y + " " + bars[1].rectTransform.anchoredPosition.y);
        }
        Done();
    }
}
#endif
