#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Part D: death screen from the crash to the restart or the menu. Part H: hover and click on its buttons.
// Part X: nothing stays marked on the next death screen.
public class DeathScreenProbe : Probe
{
    static int loads;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (a, b) => loads++;
        Launch<DeathScreenProbe>("DHX");
    }

    PlayerController pc;
    UIController ui;
    DeathScreenController d;
    GlobalSettings g;
    Keyboard kb;
    Gamepad pad;
    Mouse mouse;
    Touchscreen ts;
    string Txt(string n) => F<TextMeshProUGUI>(d, n).text;
    bool Ready => F<bool>(d, "ready");
    string Scene => SceneManager.GetActiveScene().name;

    void Find()
    {
        pc = FindFirstObjectByType<PlayerController>();
        ui = FindFirstObjectByType<UIController>();
        d = F<DeathScreenController>(ui, "deathScreen");
        g = F<GlobalSettings>(pc, "global");
    }

    Vector2 Mid(string button)
    {
        var w = new Vector3[4];
        ((RectTransform) d.transform.Find("Sign/Content/" + button)).GetWorldCorners(w);
        return (w[0] + w[2]) / 2;
    }

    IEnumerator Key(Key k)
    {
        InputSystem.QueueStateEvent(kb, new KeyboardState(k));
        yield return Frames(2);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return Frames(2);
    }

    IEnumerator South()
    {
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
        yield return Frames(2);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return Frames(2);
    }

    void M(Vector2 p, bool down) => InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left, down));

    IEnumerator Click(Vector2 p)
    {
        M(p, false);
        yield return Frames(2);
        M(p, true);
        yield return Frames(3);
        M(p, false);
        yield return Frames(3);
    }

    void Tp(TouchPhase ph, Vector2 p, Vector2 dl = default) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = ph, position = p, delta = dl });

    IEnumerator Tap(Vector2 p)
    {
        Tp(TouchPhase.Began, p);
        yield return Frames(3);
        Tp(TouchPhase.Ended, p);
        yield return Frames(3);
    }

    IEnumerator New(int score)
    {
        g.StartGame();
        yield return Frames(2);
        Find();
        Destroy(FindFirstObjectByType<ObstacleSpawnerController>().gameObject);
        yield return Frames(1);
        for (int i = 0; i < score; i++)
            ui.IncreaseScore();
    }

    IEnumerator Die(string prefab, int score)
    {
        yield return New(score);
        if (prefab == null)
        {
            S(pc, "fuel", 1);
            S(pc, "burnedFuel", .99f);
        }
        else
        {
            S(pc, "health", 10);
            var o = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefab + ".prefab"));
            o.transform.position = pc.transform.position;
        }
        int n = 0;
        while (g.IsRunning() && n++ < 60)
            yield return Frames(1);
        loads = 0;
    }

    IEnumerator Hang()
    {
        int n = 0;
        while (!Ready && n++ < 200)
            yield return Frames(1);
        foreach (var b in d.GetComponentsInChildren<Button>())
        {
            var c = b.colors;
            c.fadeDuration = 0;
            b.colors = c;
        }
        yield return Frames(2);
    }

    string Look(string n)
    {
        var c = d.transform.Find("Sign/Content/" + n).GetComponent<CanvasRenderer>().GetColor();
        return c.r > .95f ? "white" : c.r < .66f ? "dark" : Mathf.Abs(c.r - .769f) < .02f ? "normal" : "fading";
    }

    string Both => Look("Retry Button") + "/" + Look("Menu Button");

    IEnumerator Is(string n, string want)
    {
        yield return Frames(6);
        Check(n, Both == want && loads == 0, Both + " want " + want + (loads > 0 ? " LOADED" : ""));
    }

    // dies in the running scene, without loading it again
    IEnumerator DieHere()
    {
        Find();
        var sp = FindFirstObjectByType<ObstacleSpawnerController>();
        if (sp)
            Destroy(sp.gameObject);
        S(pc, "health", 10);
        var o = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/obstacle 1.prefab"));
        o.transform.position = pc.transform.position;
        int n = 0;
        while (g.IsRunning() && n++ < 60)
            yield return Frames(1);
        loads = 0;
    }

    string Sel => EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : "none";

    IEnumerator Again()
    {
        yield return Die("obstacle 1", 1);
        yield return Hang();
        Vector2 r = Mid("Retry Button"), m = Mid("Menu Button"), off = new Vector2(540, 300);
        foreach (var way in new[] { "moves away while driving", "moves away before the new scene is ready", "moves away while the sign drops", "stays on Retry", "stays on Retry, then moves away" })
        {
            Console.WriteLine("PROBE --- " + way);
            M(r, false);
            yield return Frames(2);
            M(r, true);
            yield return Frames(3);
            M(r, false);
            if (way.Contains("before"))
            {
                yield return null;
                M(off, false);
            }
            yield return Frames(20);
            if (way.Contains("driving"))
            {
                for (int i = 1; i <= 5; i++)
                {
                    M(Vector2.Lerp(r, off, i / 5f), false);
                    yield return Frames(2);
                }
            }
            yield return DieHere();
            if (way.Contains("drops"))
            {
                yield return Frames(20);
                M(off, false);
            }
            yield return Hang();
            if (way.Contains("then"))
            {
                yield return Frames(5);
                M(off, false);
                yield return Frames(5);
            }
            yield return Frames(5);
            bool on = way == "stays on Retry";
            Check($"clicked Retry, mouse {way}: {(on ? "Retry may be lit" : "nothing lit")}", on ? Sel != "Menu Button" : Sel == "none" && Both == "normal/normal", Sel + " " + Both + " mouse " + Mouse.current.position.ReadValue());
        }
        yield return Tap(r);
        yield return Frames(20);
        yield return DieHere();
        yield return Hang();
        yield return Frames(5);
        Check("tapped Retry with a finger: nothing lit on the next sign", Sel == "none" && Both == "normal/normal", Sel + " " + Both);
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return Frames(20);
        yield return DieHere();
        yield return Hang();
        yield return Frames(5);
        Check("Enter: nothing lit on the next sign", Sel == "none" && Both == "normal/normal", Sel + " " + Both);
        yield return South();
        yield return Frames(20);
        yield return DieHere();
        yield return Hang();
        yield return Frames(5);
        Check("gamepad: nothing lit on the next sign", Sel == "none" && Both == "normal/normal", Sel + " " + Both);
    }

    IEnumerator Hover()
    {
        yield return Die("obstacle 1", 11);
        yield return Hang();
        Vector2 r = Mid("Retry Button"), m = Mid("Menu Button"), off = new Vector2(540, 1250), gap = (r + m) / 2;
        yield return Is("start: nothing lit", "normal/normal");
        M(r, false);
        yield return Is("hover Retry", "white/normal");
        M(m, false);
        yield return Is("hover Menu: only Menu lit", "normal/white");
        M(off, false);
        yield return Is("mouse gone: nothing lit", "normal/normal");
        M(m, false);
        yield return Frames(3);
        M(m, true);
        yield return Is("press Menu", "normal/dark");
        M(off, true);
        yield return Is("drag off Menu, still held", "normal/normal");
        M(off, false);
        yield return Is("release outside", "normal/normal");
        M(r, false);
        yield return Is("then hover Retry", "white/normal");
        M(r, true);
        yield return Is("press Retry", "dark/normal");
        M(off, true);
        yield return Is("drag off Retry, still held", "normal/normal");
        M(off, false);
        yield return Is("release outside again", "normal/normal");
        M(m, false);
        yield return Is("then hover Menu", "normal/white");
        M(gap, false);
        yield return Is("mouse between the buttons", "normal/normal");
        M(m, true);
        yield return Frames(3);
        M(r, true);
        yield return Is("press Menu, drag onto Retry", "white/normal");
        M(r, false);
        yield return Is("release on Retry: no click", "white/normal");
        M(off, false);
        yield return Is("mouse gone again", "normal/normal");
        yield return Key(UnityEngine.InputSystem.Key.RightArrow);
        yield return Is("first arrow key marks Retry", "white/normal");
        yield return Key(UnityEngine.InputSystem.Key.RightArrow);
        yield return Is("second arrow key marks Menu", "normal/white");
        M(r, false);
        yield return Is("mouse onto Retry", "white/normal");
        yield return Key(UnityEngine.InputSystem.Key.RightArrow);
        yield return Is("arrow key right while the mouse rests on Retry", "normal/white");
        yield return Key(UnityEngine.InputSystem.Key.LeftArrow);
        yield return Is("arrow key left", "white/normal");
        M(off, false);
        yield return Frames(3);
        Tp(TouchPhase.Began, m);
        yield return Is("finger on Menu", "normal/dark");
        Tp(TouchPhase.Moved, off, off - m);
        yield return Is("finger slides off", "normal/normal");
        Tp(TouchPhase.Ended, off);
        yield return Is("finger lifted", "normal/normal");
        var rnd = new System.Random(5);
        int bad = 0;
        string first = "";
        var spots = new[] { r, m, off, gap };
        bool held = false;
        int at = 2, from = 2;
        for (int i = 0; i < 400 && loads == 0; i++)
        {
            at = rnd.Next(4);
            M(spots[at], held);
            yield return Frames(2);
            if (!held && rnd.Next(2) == 0)
            {
                held = true;
                from = at;
                M(spots[at], true);
            }
            else if (held && rnd.Next(2) == 0)
            {
                if (at == from)
                {
                    at = (from + 1 + rnd.Next(3)) % 4;
                    M(spots[at], true);
                    yield return Frames(2);
                }
                held = false;
                M(spots[at], false);
            }
            yield return Frames(3);
            int mark = at;
            string look = held && at == from && at < 2 ? "dark" : "white", want = mark == 0 ? look + "/normal" : mark == 1 ? "normal/" + look : "normal/normal";
            if (Both != want)
            {
                bad++;
                if (first == "")
                    first = $"step {i} at {at} from {from} held {held}: {Both} want {want}";
            }
        }
        Check("400 random moves and presses: exactly the right button marked", bad == 0 && loads == 0, $"wrong {bad}, loads {loads} {first}");
        M(off, held);
        yield return Frames(2);
        M(off, false);
        yield return Frames(2);
        yield return Die("obstacle 1", 1);
        yield return Hang();
        M(m, false);
        yield return Frames(3);
        M(m, true);
        yield return Frames(3);
        M(off, true);
        yield return Frames(3);
        M(m, true);
        yield return Is("press, off and back on Menu", "normal/dark");
        M(m, false);
        yield return Frames(10);
        Check("release on Menu opens the menu once", loads == 1 && Scene == "MainMenu", $"{loads} {Scene}");
        yield return Frames(5);
        g.StartGame();
        yield return Frames(3);
        yield return Die("obstacle 1", 1);
        yield return Hang();
        M(r, false);
        yield return Frames(3);
        M(r, true);
        yield return Frames(3);
        M(r, false);
        yield return Frames(10);
        Check("click on Retry restarts once", loads == 1 && Scene == "GameScene", $"{loads} {Scene}");
    }

    IEnumerator Start()
    {
        Time.captureFramerate = 60;
        yield return Frames(3);
        Find();
        RemoveRealDevices();
        kb = InputSystem.AddDevice<Keyboard>();
        pad = InputSystem.AddDevice<Gamepad>();
        mouse = InputSystem.AddDevice<Mouse>();
        ts = InputSystem.AddDevice<Touchscreen>();
        Check("sign hidden while driving", !d.gameObject.activeSelf);
        Vector3 cam0 = Camera.main.transform.position;
        if (Part == "X")
        {
            yield return Again();
            Done();
            yield break;
        }
        if (Part == "H")
        {
            yield return Hover();
            Done();
            yield break;
        }
        // --- causes, texts, scores
        g.SetCarVolume(.6f);
        int[] sc = { 5, 3, 5, 9 };
        string[] bestWant = { "NEW BEST!", "BEST 5", "BEST 5", "NEW BEST!" };
        string[] pre = { "obstacle 1", "obstacle 3", "obstacle 2", null }, why = { "You hit a pothole", "You hit a branch", "You hit a cone", "You ran out of fuel" };
        for (int i = 0; i < 4; i++)
        {
            yield return Die(pre[i], sc[i]);
            int f = 0;
            bool shook = false, flashed = false;
            var snd = F<AudioSource>(d, "crashSound");
            bool played = snd.isPlaying;
            float vol = snd.volume;
            var pos = pc.transform.position;
            while (!Ready && f < 200)
            {
                f++;
                shook |= Camera.main.transform.position != cam0;
                flashed |= F<Image>(d, "flash").color.a > .1f;
                yield return Frames(1);
            }
            yield return Frames(3);
            Check($"{why[i]}: texts", Txt("reasonText") == why[i] && Txt("headlineText") == (pre[i] != null ? "TOTALSCHADEN" : "TANK LEER") && Txt("scoreText") == "SCORE " + sc[i] && Txt("bestText") == bestWant[i], Txt("headlineText") + " / " + Txt("reasonText") + " / " + Txt("scoreText") + " / " + Txt("bestText"));
            Check($"{why[i]}: effects", pre[i] != null ? shook && flashed && played && Mathf.Approximately(vol, .6f) : !shook && !flashed && !played, $"shake {shook} flash {flashed} sound {played} at {vol}");
            Check($"{why[i]}: buttons unlock after {(pre[i] != null ? .75 : .9)} s", Mathf.Abs(f / 60f - (pre[i] != null ? .75f : .9f)) < .06f, $"{f / 60f:F2} s");
            Check($"{why[i]}: at rest", Camera.main.transform.position == cam0 && F<Image>(d, "flash").color.a == 0 && F<RectTransform>(d, "sign").anchoredPosition == new Vector2(0, 600) && pc.transform.position == pos && pc.GetComponentsInChildren<ParticleSystem>().All(x => !x.isEmitting) && EventSystem.current.currentSelectedGameObject == null, $"sign {F<RectTransform>(d, "sign").anchoredPosition} selected {EventSystem.current.currentSelectedGameObject}");
        }
        Check("best score saved", PlayerPrefs.GetInt("BestScore") == 9, PlayerPrefs.GetInt("BestScore"));
        // --- nothing restarts before the sign hangs
        foreach (var kind in new[] { "obstacle 1", null })
        {
            yield return Die(kind, 1);
            var target = new Vector2(540 - 225, 960 + 600 - 206);
            int f = 0;
            while (!Ready && f < 200)
            {
                bool on = f % 4 < 2;
                InputSystem.QueueStateEvent(kb, on ? new KeyboardState(UnityEngine.InputSystem.Key.Space, UnityEngine.InputSystem.Key.Enter) : new KeyboardState());
                InputSystem.QueueStateEvent(pad, on ? new GamepadState().WithButton(GamepadButton.South) : new GamepadState());
                M(target, on);
                var p = target + new Vector2(f % 4 * 60, 0);
                Tp(f % 4 == 0 ? TouchPhase.Began : f % 4 == 3 ? TouchPhase.Ended : TouchPhase.Moved, p, new Vector2(60, 0));
                f++;
                yield return Frames(1);
            }
            Check("wild input before the sign hangs does not restart", loads == 0 && !g.IsRunning(), $"{f} frames, loads {loads}");
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            InputSystem.QueueStateEvent(pad, new GamepadState());
            M(target, false);
            Tp(TouchPhase.Ended, target);
            yield return Frames(5);
        }
        yield return Die("obstacle 1", 1);
        InputSystem.QueueStateEvent(kb, new KeyboardState(UnityEngine.InputSystem.Key.Space));
        Tp(TouchPhase.Began, new Vector2(500, 300));
        yield return Hang();
        Check("held Space and a finger that is still down do not restart", loads == 0, loads);
        var rb = Mid("Retry Button");
        Tp(TouchPhase.Moved, rb, rb - new Vector2(500, 300));
        yield return Frames(2);
        Tp(TouchPhase.Ended, rb);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return Frames(5);
        Check("late swipe that ends on Retry does not restart", loads == 0, loads);
        yield return Tap(new Vector2(540, 700));
        yield return Click(new Vector2(540, 960 + 600 + 200));
        Check("tap on the road or on the sign does nothing", loads == 0, loads);
        yield return Frames(3);
        Check("nothing is selected after a click next to the buttons", EventSystem.current.currentSelectedGameObject == null, EventSystem.current.currentSelectedGameObject);
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return Frames(10);
        Check("Enter still restarts after that", loads == 1, loads);
        Find();
        // --- every way to restart
        foreach (var way in new[] { "Space", "Enter", "gamepad South", "mouse", "touch", "arrow then Enter", "stick then South", "Space while Menu is hovered" })
        {
            M(new Vector2(20, 20), false);
            yield return Die("obstacle 2", 2);
            yield return Hang();
            var at = Mid("Retry Button");
            Check(way + ": nothing selected before", EventSystem.current.currentSelectedGameObject == null, EventSystem.current.currentSelectedGameObject);
            switch (way)
            {
                case "Space":
                    yield return Key(UnityEngine.InputSystem.Key.Space);
                    break;
                case "Enter":
                    yield return Key(UnityEngine.InputSystem.Key.Enter);
                    break;
                case "gamepad South":
                    yield return South();
                    break;
                case "mouse":
                    yield return Click(at);
                    break;
                case "touch":
                    yield return Tap(at);
                    break;
                case "arrow then Enter":
                    yield return Key(UnityEngine.InputSystem.Key.LeftArrow);
                    yield return Key(UnityEngine.InputSystem.Key.Enter);
                    break;
                case "stick then South":
                    InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(1, 0) });
                    yield return Frames(2);
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    yield return Frames(2);
                    Check("stick marks Retry first", EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.name == "Retry Button", EventSystem.current.currentSelectedGameObject);
                    yield return South();
                    break;
                case "Space while Menu is hovered":
                    M(Mid("Menu Button"), false);
                    yield return Frames(3);
                    yield return Key(UnityEngine.InputSystem.Key.Space);
                    break;
            }
            yield return Frames(30);
            Find();
            Check($"{way} restarts once", loads == 1 && Scene == "GameScene" && g.IsRunning() && !d.gameObject.activeSelf && F<int>(pc, "lane") == 0 && F<int>(pc, "health") == 100, $"loads {loads} running {g.IsRunning()} lane {F<int>(pc, "lane")}");
        }
        // --- short window
        yield return Die("obstacle 3", 2);
        yield return Hang();
        PlayModeWindow.SetCustomRenderingResolution(1080, 1300, "probe");
        yield return Frames(6);
        {
            var s = F<RectTransform>(d, "sign");
            float top = s.anchoredPosition.y + 320, half = ((RectTransform) d.transform).rect.height / 2;
            Check("sign stays inside a short window", top <= half - 39, $"top {top} screen {half}");
        }
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "probe");
        yield return Frames(6);
        // --- menu
        g.SetMusicVolume(.5f);
        for (int round = 1; round <= 2; round++)
        {
            yield return Die(null, 1);
            yield return Hang();
            if (round == 1)
            {
                yield return Key(UnityEngine.InputSystem.Key.RightArrow);
                yield return Key(UnityEngine.InputSystem.Key.RightArrow);
                yield return Key(UnityEngine.InputSystem.Key.Enter);
            }
            else
                yield return Tap(Mid("Menu Button"));
            yield return Frames(100);
            var a = FindObjectsByType<AudioController>(FindObjectsSortMode.None);
            Check($"menu visit {round}: one music player at menu volume", loads == 1 && Scene == "MainMenu" && a.Length == 1 && a[0] == g.GetBackgroundMusic() && a[0].GetComponent<AudioSource>().isPlaying && Mathf.Abs(a[0].GetComponent<AudioSource>().volume - .5f) < .001f, $"loads {loads} scene {Scene} players {a.Length} volume {a[0].GetComponent<AudioSource>().volume}");
            var set = FindFirstObjectByType<SettingsMenuController>(FindObjectsInactive.Include);
            set.Open();
            set.OnMusicVolumeChanged(.8f);
            yield return Frames(2);
            Check($"menu visit {round}: settings slider controls that player", Mathf.Abs(a[0].GetComponent<AudioSource>().volume - .8f) < .001f, a[0].GetComponent<AudioSource>().volume);
            set.OnMusicVolumeChanged(.5f);
            set.Close();
            yield return Frames(400);
            FindFirstObjectByType<MainMenuUIController>().OnButtonClick(GameObject.FindGameObjectWithTag("Start Button"));
            yield return Frames(100);
            a = FindObjectsByType<AudioController>(FindObjectsSortMode.None);
            Check($"game after menu visit {round}: one player at ingame volume", Scene == "GameScene" && a.Length == 1 && Mathf.Abs(a[0].GetComponent<AudioSource>().volume - .05f) < .001f, $"{a.Length} at {a[0].GetComponent<AudioSource>().volume}");
            Find();
        }
        // --- ten quick deaths, then real runs with the spawner until the car dies
        int total = 0;
        for (int i = 0; i < 10; i++)
        {
            yield return Die(i % 2 == 0 ? "obstacle 1" : null, i);
            yield return Hang();
            yield return Key(UnityEngine.InputSystem.Key.Space);
            yield return Frames(3);
            total += loads;
        }
        Find();
        Check("ten quick deaths and restarts", total == 10 && g.IsRunning() && FindObjectsByType<AudioController>(FindObjectsSortMode.None).Length == 1, total);
        for (int i = 0; i < 3; i++)
        {
            g.StartGame();
            yield return Frames(2);
            Find();
            int n = 0;
            var r = new System.Random(i);
            while (g.IsRunning() && n++ < 2400)
            {
                if (n % 50 == 0)
                    Call(pc, "Move", r.Next(2) * 2 - 1);
                yield return Frames(1);
            }
            yield return Hang();
            yield return Frames(60);
            string shown = "SCORE " + F<TextMeshProUGUI>(ui, "scoreText").text;
            Check($"real run {i + 1}: sign and cluster show the same score", d.gameObject.activeSelf && Txt("scoreText") == shown, $"{n / 60f:F1} s, {shown}, {Txt("reasonText")}, health {F<int>(pc, "health")} fuel {F<int>(pc, "fuel")}");
        }
        Done();
    }
}
#endif
