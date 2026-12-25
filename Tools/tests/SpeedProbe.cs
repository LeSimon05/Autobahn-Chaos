#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Part T: the modes Kein Tempolimit and Vollgas (dropdown in GlobalSettings): rising speed, waves, fuel, hits, best scores.
public class SpeedProbe : Probe
{
    const float WaveDistance = 15f; // speed 15, one wave per second

    PlayerController pc;
    GlobalSettings g;
    UIController ui;
    bool watchDigits;
    int framesWatched, wrongDigits;

    // Update replaces the digits, and Unity removes the old ones later in the same frame, but before it draws
    void LateUpdate()
    {
        if (!watchDigits)
            return;

        framesWatched++;
        if (Digits != Score)
            wrongDigits++;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Launch<SpeedProbe>("T");
    }

    string Score => F<TextMeshProUGUI>(ui, "scoreText").text;
    int Kmh => F<int>(g, "kmh");
    string Digits => string.Concat(FindFirstObjectByType<ScoreUIController>().GetComponentsInChildren<Image>()
        .OrderBy(d => d.rectTransform.anchoredPosition.x).Select(d => Array.IndexOf(F<Sprite[]>(FindFirstObjectByType<ScoreUIController>(), "digitSprites"), d.sprite)));

    void Find()
    {
        pc = FindFirstObjectByType<PlayerController>();
        ui = FindFirstObjectByType<UIController>();
        g = F<GlobalSettings>(pc, "global");
    }

    IEnumerator Fresh(bool god, bool spawner)
    {
        g.StartGame();
        yield return Frames(2);
        Find();
        S(pc, "godMode", god);
        if (!spawner)
            Destroy(FindFirstObjectByType<ObstacleSpawnerController>().gameObject);
        yield return Frames(1);
    }

    GameObject Unit => F<GameObject>(ui, "speedUnit");
    static float Pitch => FindFirstObjectByType<CarSoundController>().GetComponent<AudioSource>().pitch;
    static int Gear => F<int>(FindFirstObjectByType<CarSoundController>(), "currentGear");

    IEnumerator Shot(string n)
    {
        var c = ui.GetComponentInParent<Canvas>().rootCanvas;
        var cam = Camera.main;
        var rt = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 5;
        yield return Frames(2);
        cam.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        SaveScreenshot(image, n);
        RenderTexture.active = null;
        cam.targetTexture = null;
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        yield return Frames(2);
    }

    // the left bar: 0 empty, 1 full
    float Level => 1 + F<Image>(ui, "healthBar").rectTransform.anchoredPosition.y / 455;
    float TargetLevel => 1 + F<float>(ui, "targetHealthY") / 455;
    bool HasSpeedScale => F<Image>(ui, "foreground").sprite == F<Sprite>(ui, "speedForeground");
    RectTransform BestMark => F<RectTransform>(ui, "bestMark");

    static float Bottom(ObstacleController o) => o.GetComponent<SpriteRenderer>().bounds.min.y;

    IEnumerator Start()
    {
        yield return Frames(3);
        RemoveRealDevices();
        Time.captureFramerate = 60;
        Find();

        string names = string.Join(", ", new SerializedObject(g).FindProperty("mode").enumDisplayNames);
        Check("dropdown shows the three modes", names == "Classic, Kein Tempolimit, Vollgas", names);

        // --- Classic
        yield return Fresh(true, true);
        Check("normal mode starts with score 0", Score == "0" && Digits == "0", $"{Score} {Digits}");
        Check("normal mode shows no unit", !Unit.activeInHierarchy);
        Check("normal mode has the health bar", !HasSpeedScale && !BestMark.gameObject.activeInHierarchy && Level == 1, Level);
        yield return Frames(360);
        Check("normal mode keeps its speed", g.GetSpeed() == 15f && g.GetSpeedFactor() == 1f && int.Parse(Score) >= 3, $"speed {g.GetSpeed()} score {Score}");

        // --- Kein Tempolimit
        S(g, "mode", GameMode.KeinTempolimit);
        yield return Fresh(true, true);
        Check("starts at 130 km/h with the normal speed", Score == "130" && Digits == "130" && g.GetSpeed() == 15f, $"{Score} {Digits} speed {g.GetSpeed()}");
        Check("Kein Tempolimit has the health bar", !HasSpeedScale && !BestMark.gameObject.activeInHierarchy && Level == 1, Level);
        Check("unit below the digits", Unit.activeInHierarchy && Unit.GetComponent<TextMeshProUGUI>().text == "KM/H");

        float carTop = pc.GetComponent<PolygonCollider2D>().bounds.max.y;
        var road = FindFirstObjectByType<MapScrolling>().transform;
        var last = new Dictionary<ObstacleController, float>();
        var reached = new Dictionary<int, float>();
        ObstacleController wave = null;
        float roadY = road.position.y, drift = 0, nearest = 99, farthest = 0, start = Time.time;
        int waves = 0, unequal = 0, doubleBefore = 0, doubleAfter = 0;
        var open = new List<int>();
        var openLater = new HashSet<int>();
        watchDigits = true;
        while (Kmh < 320 && Time.time - start < 200)
        {
            yield return null;
            float roadStep = road.position.y - roadY;
            roadY = road.position.y;
            var now = new Dictionary<ObstacleController, float>();
            var added = new List<ObstacleController>();
            foreach (var o in FindObjectsByType<ObstacleController>(FindObjectsSortMode.None))
            {
                now[o] = o.transform.position.y;
                if (last.TryGetValue(o, out float before))
                {
                    if (roadStep < 0)
                        drift = Mathf.Max(drift, Mathf.Abs(now[o] - before - roadStep));
                    continue;
                }
                added.Add(o);
            }
            if (added.Count > 0) // both objects of a wave appear in the same frame
            {
                if (wave != null)
                {
                    waves++;
                    nearest = Mathf.Min(nearest, Bottom(added[0]) - Bottom(wave));
                    farthest = Mathf.Max(farthest, Bottom(added[0]) - Bottom(wave));
                }
                wave = added[0];

                var blocked = added.Where(o => !o.CompareTag("Fuel Can")).Select(o => Mathf.RoundToInt(o.transform.position.x / g.GetLaneWidth()));
                var next = new[] { -1, 0, 1 }.Except(blocked).ToList();
                bool needsDouble = open.Any(from => next.All(to => Mathf.Abs(to - from) > 1));
                if (added.Count != 2 || next.Count == 0)
                    unequal++;
                if (Kmh > 150) // at 150 the speed can have changed since the wave appeared
                {
                    doubleAfter += needsDouble ? 1 : 0;
                    openLater.UnionWith(next);
                }
                else if (Kmh < 150)
                    doubleBefore += needsDouble ? 1 : 0;
                open = next;
            }
            last = now;
            if (Score != Kmh.ToString() || Mathf.Abs(g.GetSpeed() - 15f * Kmh / 130f) > .001f)
                unequal++;
            foreach (int step in new[] { 150, 185, 200, 250, 315 })
                if (Kmh >= step && !reached.ContainsKey(step))
                    reached[step] = Time.time - start;
        }
        yield return null;
        watchDigits = false;
        Console.WriteLine("PROBE info reached " + string.Join(", ", reached.Select(r => $"{r.Key} km/h after {r.Value:F0} s")));
        Check("speed keeps rising beyond 315 km/h", Kmh >= 320, Kmh);
        Check("one km/h per wave, score is the speed", unequal == 0, $"{unequal} frames differ");
        Check("digits always show the score", framesWatched > 5000 && wrongDigits == 0, $"{wrongDigits} of {framesWatched} frames wrong, digits {Digits} score {Score}");
        Check("obstacles never drift on the road", drift < .001f, drift);
        // a wave can only appear with a frame, at 320 km/h that is up to 0.62 units late
        Check("same distance between all waves", waves > 150 && nearest > WaveDistance - .7f && farthest < WaveDistance + .7f, $"{waves} waves, {nearest:F2} to {farthest:F2}");

        Check("no forced double lane change from 150 km/h", doubleAfter == 0 && openLater.Count == 3, $"{doubleAfter} after, {doubleBefore} before, open lanes {string.Join(" ", openLater)}");

        foreach (var size in new[] { (1080, 1920), (1080, 2400), (1080, 1440) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint) size.Item1, (uint) size.Item2, "probe");
            yield return Frames(4);
            yield return Shot($"speed_{size.Item1}x{size.Item2}");
            float way = Camera.main.orthographicSize - carTop;
            Console.WriteLine($"PROBE info {size}: {way:F2} units in view, " + string.Join(", ", new[] { 130, 185, 200, 250, 315 }.Select(k => $"{k} km/h {way / (15f * k / 130f):F2} s")));
        }
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "probe");

        // --- fuel
        yield return Fresh(false, false);
        S(g, "kmh", 260);
        int f0 = F<int>(pc, "fuel");
        yield return Frames(300);
        int f1 = F<int>(pc, "fuel");
        Check("fuel burns per distance: twice as fast at 260 km/h", Mathf.Abs(f0 - f1 - 40) <= 1, f0 - f1);
        Call(pc, "Move", 1);
        Call(pc, "Move", 1);
        f0 = F<int>(pc, "fuel");
        yield return Frames(45);
        f1 = F<int>(pc, "fuel");
        Check("emergency lane as well (48 units in 0.75 s)", Mathf.Abs(f0 - f1 - 48) <= 2, f0 - f1);

        // --- hits at high speed
        foreach (var mode in new[] { GameMode.KeinTempolimit, GameMode.Vollgas })
        foreach (var (name, damage) in new[] { ("obstacle 1", 50), ("obstacle 2", 10), ("obstacle 3", 20), ("fuel can", 0) })
        {
            S(g, "mode", mode);
            yield return Fresh(false, false);
            S(g, "kmh", 400);
            S(pc, "fuel", 50);
            var o = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab"));
            o.transform.position = new Vector3(pc.transform.position.x, carTop + 8, 0);
            yield return Frames(45);
            int health = F<int>(pc, "health"), fuel = F<int>(pc, "fuel");
            if (name == "fuel can")
                Check(mode + ": fuel can still refills at 400 km/h", g.IsRunning() && health == 100 && fuel > 80, $"health {health} fuel {fuel}");
            else if (mode == GameMode.Vollgas)
                Check($"{mode}: {name} ends the run with one hit at 400 km/h", !g.IsRunning() && health == 0 && TargetLevel == 0, $"health {health} bar {TargetLevel}");
            else
                Check($"{mode}: {name} costs {damage} health at 400 km/h", g.IsRunning() && health == 100 - damage && Mathf.Abs(TargetLevel - health / 100f) < .001f, $"health {health} bar {TargetLevel}");
        }

        // --- Vollgas: end of the run and best scores
        S(g, "mode", GameMode.Classic);
        Check("Classic: best score starts at 0", g.GetBestScore() == 0 && !g.SubmitScore(0) && g.SubmitScore(7), g.GetBestScore());
        S(g, "mode", GameMode.KeinTempolimit);
        Check("Kein Tempolimit: best score starts at 130", g.GetBestScore() == 130 && !g.SubmitScore(130) && g.SubmitScore(300) && !g.SubmitScore(299), g.GetBestScore());
        S(g, "mode", GameMode.Vollgas);
        Check("Vollgas: best score starts at 150", g.GetBestScore() == 150 && !g.SubmitScore(150), g.GetBestScore());
        S(g, "kmh", 999);
        SceneManager.LoadScene("GameScene"); // like pressing Play in this scene, without StartGame
        yield return Frames(2);
        Find();
        Check("Vollgas starts at 150 km/h, also without the menu", Score == "150" && Digits == "150" && Kmh == 150 && Unit.activeInHierarchy, $"{Score} {Digits} speed {g.GetSpeed()}");

        // many waves at once, only their lanes matter
        var spawner = FindFirstObjectByType<ObstacleSpawnerController>();
        var firstWaves = new HashSet<string>();
        int doubles = 0;
        for (int i = 0; i < 300; i++)
        {
            var before = i < 60 ? new List<int>() : F<List<int>>(spawner, "openLanes");
            if (i < 60)
            {
                S(spawner, "openLanes", before);
                S(spawner, "currentObstacleLane", 0);
            }
            Call(spawner, "SpawnWave");
            var after = F<List<int>>(spawner, "openLanes");
            if (i < 60)
                firstWaves.Add(string.Join(",", after));
            else if (before.Any(from => after.All(to => Mathf.Abs(to - from) > 1)))
                doubles++;
        }
        Check("Vollgas never forces a double lane change", doubles == 0, $"{doubles} of 240 waves");
        Check("Vollgas does not always start with the same wave", new[] { "-1", "0", "1" }.All(firstWaves.Contains), string.Join(" / ", firstWaves));

        // --- engine sound of the two fast modes
        foreach (var (mode, firstGear, firstPitch, gearEnds) in new[] { (GameMode.KeinTempolimit, 3, 1.425f, new[] { 150, 170, 198, 234, 278 }), (GameMode.Vollgas, 4, 1.5f, new[] { 170, 198, 234, 278 }) })
        {
            S(g, "mode", mode);
            S(g, "kmh", 400); // left over from the last run
            yield return Fresh(true, false);
            Check($"{mode}: engine starts in gear {firstGear} with the pitch of the start speed", Gear == firstGear && Mathf.Abs(Pitch - firstPitch) < .01f, $"gear {Gear}, {Pitch}");
            float rise = 0, slowest = 9, fastest = 0, pitchBefore = Pitch, wrongPitch = 0;
            var shifts = new List<int>();
            bool falling = false;
            for (int i = 1; Kmh < 300; i++)
            {
                if (i % 40 == 0) // about the pace of the waves
                    g.CountPassedWave();
                yield return null;
                rise = Mathf.Max(rise, Pitch - pitchBefore);
                if (Kmh >= 157 && Kmh < 168)
                {
                    slowest = Mathf.Min(slowest, Pitch - pitchBefore);
                    fastest = Mathf.Max(fastest, Pitch - pitchBefore);
                }
                bool fell = Pitch < pitchBefore - .0001f;
                if (fell && !falling)
                    shifts.Add(Kmh);
                falling = fell;
                pitchBefore = Pitch;
            }
            Check($"{mode}: engine only shifts up, at {string.Join(", ", gearEnds)} km/h", Gear == 8 && shifts.Count == gearEnds.Length && shifts.Select((kmh, i) => kmh - gearEnds[i]).All(late => late >= 0 && late <= 3), $"{string.Join(" ", shifts)}, gear {Gear}");
            Check($"{mode}: engine revs rise without steps", rise > 0 && rise < .0015f, rise);
            Check($"{mode}: engine revs rise evenly between the waves", slowest > .7f * fastest, $"{slowest} to {fastest} per frame");
            var pitches = new List<string>();
            var speeds = new List<(int, int, float)> { (160, 4, 1.875f), (168, 4, 2.175f), (172, 5, 1.6232f), (222, 6, 2.05f), (240, 7, 1.7966f), (300, 8, 1.9904f), (330, 8, 2.25f), (400, 8, 2.25f), (160, 4, 1.875f) };
            if (mode == GameMode.KeinTempolimit)
                speeds = new List<(int, int, float)> { (140, 3, 1.8375f), (152, 4, 1.575f), (300, 8, 1.9904f), (131, 3, 1.4663f) };
            foreach (var (kmh, gear, pitch) in speeds)
            {
                S(g, "kmh", kmh);
                yield return Frames(300);
                float first = Pitch;
                yield return Frames(120);
                wrongPitch = Mathf.Max(wrongPitch, Mathf.Abs(first - pitch), Mathf.Abs(Pitch - pitch));
                if (Gear != gear)
                    wrongPitch = 9;
                pitches.Add($"{kmh}: {Pitch:F2} in {Gear}");
            }
            Check($"{mode}: every speed has its own engine pitch", wrongPitch < .005f, string.Join(", ", pitches));
        }
        S(g, "mode", GameMode.Classic);
        yield return Fresh(true, false);
        float highest = 0, lowest = 9;
        for (int i = 0; i < 900; i++)
        {
            yield return null;
            highest = Mathf.Max(highest, Pitch);
            lowest = Mathf.Min(lowest, Pitch);
        }
        Check("engine shifts on its own in Classic", Gear > 1 && lowest < 1.1f && highest > 2.9f, $"{lowest:F2} to {highest:F2}");
        S(g, "mode", GameMode.Vollgas);

        yield return Fresh(true, true);
        Check("Vollgas starts at 150 km/h from the menu", Score == "150" && Digits == "150" && Mathf.Abs(g.GetSpeed() - 15f * 150 / 130) < .001f, $"{Score} {Digits} speed {g.GetSpeed()}");
        Check("speed bar starts empty and without a mark", HasSpeedScale && Level < .001f && !BestMark.gameObject.activeInHierarchy, Level);
        float behind = 0, before0 = Level, falls = 0;
        IEnumerator Watch(int frames, bool untilCrash)
        {
            for (int i = 0; i < frames && (!untilCrash || g.IsRunning()); i++)
            {
                yield return null;
                behind = Mathf.Max(behind, Mathf.Abs(Level - (Kmh - 150) / 180f));
                falls = Mathf.Max(falls, before0 - Level);
                before0 = Level;
            }
        }
        yield return Watch(480, false);
        S(pc, "godMode", false);
        yield return Watch(60 * 60, true);
        int crashed = Kmh;
        yield return Watch(120, false);
        Check("speed bar follows the speed", behind < .02f, behind);
        Check("speed bar stays at the speed of the crash", !g.IsRunning() && Kmh == crashed && falls < .0001f && Mathf.Abs(Level - (crashed - 150) / 180f) < .001f, $"{crashed} km/h, bar {150 + Level * 180:F1}, fell by {falls}");
        yield return Shot("crash_vollgas");
        var sign = FindFirstObjectByType<DeathScreenController>(FindObjectsInactive.Include);
        string text = F<TextMeshProUGUI>(sign, "scoreText").text, best = F<TextMeshProUGUI>(sign, "bestText").text;
        int end = Kmh;
        Check("sign shows the reached speed", sign.gameObject.activeSelf && end > 152 && text == "SCORE " + end && best == "NEW BEST!", $"{end}: {text}, {best}");
        string saved = string.Join(" ", new[] { "BestScore", "BestKmh", "BestKmhVollgas" }.Select(key => PlayerPrefs.GetInt(key)));
        Check("every mode saves its own best score", saved == $"7 300 {end}", saved);
        sign.Retry();
        yield return Frames(3);
        Find();
        Check("retry starts at 150 km/h again", Score == "150" && Kmh == 150, $"{Score} speed {g.GetSpeed()}");
        Check("after the retry the mark shows the new best speed", Level < .001f && BestMark.gameObject.activeInHierarchy && Mathf.Abs(BestMark.anchoredPosition.y / 455 + 1 - (end - 150) / 180f) < .001f, $"bar {Level}, mark {BestMark.anchoredPosition.y / 455 * 180 + 330:F1}, best {end}");
        S(g, "kmh", 250);
        g.OpenMenu();
        yield return Frames(3);
        Check("menu road has the normal speed", g.GetSpeed() == 15f, g.GetSpeed());
        S(g, "bestScores", new int[3]);
        Call(g, "OnEnable"); // like after a restart
        var loaded = new List<int>();
        foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
        {
            S(g, "mode", mode);
            loaded.Add(g.GetBestScore());
        }
        Check("every mode loads its own best score", string.Join(" ", loaded) == saved, string.Join(" ", loaded));
        Done();
    }
}
#endif
