#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Part S: settings menu, volumes in the menu and in the game.
public class SettingsProbe : Probe
{
    static int W = 540, H = 960;
    static RenderTexture rt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (Part != "S")
            return;

        SceneManager.sceneLoaded += (a, b) => Setup();
        Launch<SettingsProbe>("S");
    }

    static void Setup()
    {
        if (rt == null || rt.width != W || rt.height != H)
            rt = new RenderTexture(W, H, 24);
        var cam = Camera.main;
        cam.targetTexture = rt;
        var c = FindFirstObjectByType<CanvasScaler>().GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 5;
        c.sortingOrder = 100;
        Canvas.ForceUpdateCanvases();
    }

    static IEnumerator Shot(string n)
    {
        Camera.main.orthographicSize = 16.875f / (2f * W / H);
        yield return null;
        yield return null;
        Camera.main.Render();
        var old = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(W, H, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        t.Apply();
        RenderTexture.active = old;
        SaveScreenshot(t, n);
    }

    static GameObject Hit(Transform target, out PointerEventData e)
    {
        var r = (RectTransform) target;
        var p = RectTransformUtility.WorldToScreenPoint(Camera.main, r.TransformPoint(r.rect.center));
        e = new PointerEventData(EventSystem.current) { position = p, button = PointerEventData.InputButton.Left };
        var l = new List<RaycastResult>();
        target.GetComponentInParent<Canvas>().rootCanvas.GetComponent<GraphicRaycaster>().Raycast(e, l);
        return l.Count > 0 ? l[0].gameObject : null;
    }

    IEnumerator Start()
    {
        RemoveRealDevices();
        Time.timeScale = 4;
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1;
        yield return null;
        var canvas = FindFirstObjectByType<MainMenuUIController>();
        var global = F<GlobalSettings>(canvas, "global");
        var menu = F<SettingsMenuController>(canvas, "settingsMenu");
        var pedal = canvas.transform.Find("Controls/SettingsButton");
        var start = canvas.transform.Find("Controls/StartButton");
        var music = F<AudioController>(canvas, "backgroundMusic").GetComponent<AudioSource>();
        Check("default volumes 100%", global.GetMusicVolume() == 1 && global.GetCarVolume() == 1);
        Check("menu closed at start", !menu.gameObject.activeSelf);
        Check("menu music at 1", music.volume == 1, music.volume);
        yield return Shot("menu");
        var h = Hit(pedal, out var e);
        Check("pedal receives click", h == pedal.gameObject, h);
        ExecuteEvents.ExecuteHierarchy(h, e, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.ExecuteHierarchy(h, e, ExecuteEvents.pointerClickHandler);
        yield return null;
        Check("settings open", menu.gameObject.activeInHierarchy);
        var ms = F<Slider>(menu, "musicSlider");
        var cs = F<Slider>(menu, "carSlider");
        var pre = F<AudioSource>(menu, "carPreview");
        Check("music slider selected", EventSystem.current.currentSelectedGameObject == ms.gameObject);
        foreach (var p in new[] { pedal, start })
        {
            h = Hit(p, out _);
            Check("panel blocks " + p.name, h != null && h.transform.IsChildOf(menu.transform), h);
        }
        yield return Shot("settings_100");
        ms.value = 0.4f;
        yield return null;
        Check("music follows slider", Mathf.Approximately(music.volume, 0.4f), music.volume);
        cs.value = 0.37f;
        yield return null;
        Check("car preview plays at slider volume", pre.isPlaying && Mathf.Approximately(pre.volume, 0.37f), pre.volume);
        yield return Shot("settings_changed");
        yield return new WaitForSeconds(1.2f);
        Check("car preview stops", !pre.isPlaying);
        var ax = new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Left, moveVector = Vector2.left };
        ExecuteEvents.Execute(ms.gameObject, ax, ExecuteEvents.moveHandler);
        Check("arrow key moves slider", Mathf.Approximately(ms.value, 0.3f), ms.value);
        ms.value = 0.4f;
        ax = new AxisEventData(EventSystem.current) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
        ExecuteEvents.Execute(ms.gameObject, ax, ExecuteEvents.moveHandler);
        Check("arrow down selects car slider", EventSystem.current.currentSelectedGameObject == cs.gameObject, EventSystem.current.currentSelectedGameObject);
        music.GetComponent<AudioController>().Play();
        yield return new WaitForSeconds(1.2f);
        Check("menu music loop keeps 0.4", Mathf.Approximately(music.volume, 0.4f), music.volume);
        var back = menu.transform.Find("Content/Back Button");
        h = Hit(back, out e);
        Check("back receives click", h == back.gameObject, h);
        ExecuteEvents.ExecuteHierarchy(h, e, ExecuteEvents.pointerClickHandler);
        yield return null;
        Check("settings closed", !menu.gameObject.activeSelf);
        Check("volumes saved", Mathf.Approximately(PlayerPrefs.GetFloat("MusicVolume"), 0.4f) && Mathf.Approximately(PlayerPrefs.GetFloat("CarVolume"), 0.37f));
        ExecuteEvents.ExecuteHierarchy(pedal.gameObject, e, ExecuteEvents.pointerExitHandler);
        yield return new WaitForSeconds(0.6f);
        yield return Shot("menu_after");
        foreach (var (n, w, hh) in new[] { ("9x20", 540, 1200), ("3x4", 720, 960) })
        {
            W = w;
            H = hh;
            Setup();
            yield return null;
            menu.Open();
            yield return Shot("settings_" + n);
            menu.Close();
        }
        W = 540;
        H = 960;
        Setup();
        yield return null;
        h = Hit(start, out e);
        Check("start pedal works", h == start.gameObject, h);
        ExecuteEvents.ExecuteHierarchy(h, e, ExecuteEvents.pointerClickHandler);
        yield return null;
        yield return null;
        Check("game scene loaded", SceneManager.GetActiveScene().name == "GameScene");
        var car = FindFirstObjectByType<CarSoundController>();
        var src = car.GetComponents<AudioSource>();
        Check("car starts at 0.37", Mathf.Approximately(src[0].volume, 0.37f) && src[1].volume == 0, src[0].volume + "/" + src[1].volume);
        var pc = FindFirstObjectByType<PlayerController>();
        S(pc, "godMode", true);
        yield return new WaitForSeconds(1.3f);
        Check("ingame music 0.1 x 0.4", Mathf.Approximately(music.volume, 0.04f), music.volume);
        float max = 0;
        int fades = 0;
        AudioSource act = F<AudioSource>(car, "activeAudioSource");
        for (float t = 0; t < 7; t += Time.deltaTime)
        {
            max = Mathf.Max(max, src[0].volume, src[1].volume);
            var a = F<AudioSource>(car, "activeAudioSource");
            if (a != act)
            {
                act = a;
                fades++;
            }
            yield return null;
        }
        Check("engine crossfade still runs, never above 0.37", fades >= 2 && max <= 0.3701f, $"fades={fades} max={max}");
        yield return Shot("game");
        music.GetComponent<AudioController>().Play();
        yield return new WaitForSeconds(1.2f);
        Check("ingame music loop keeps 0.04", Mathf.Approximately(music.volume, 0.04f), music.volume);
        global.SetCarVolume(0);
        global.SetMusicVolume(0);
        global.StartGame();
        yield return null;
        yield return null;
        car = FindFirstObjectByType<CarSoundController>();
        src = car.GetComponents<AudioSource>();
        max = 0;
        for (float t = 0; t < 3; t += Time.deltaTime)
        {
            max = Mathf.Max(max, src[0].volume, src[1].volume);
            yield return null;
        }
        Check("both volumes 0 after restart", max == 0 && music.volume == 0, max + "/" + music.volume);
        Done();
    }
}
#endif
