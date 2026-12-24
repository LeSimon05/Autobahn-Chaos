#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Part M: menu layout at three screen sizes, mode sign and its animations, start with keyboard and gamepad.
public class MenuProbe : Probe
{
    MainMenuUIController menu;
    GlobalSettings g;
    Keyboard kb;
    Gamepad pad;
    Mouse mouse;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Launch<MenuProbe>("M");
    }

    static WaitForSecondsRealtime R(float s) => new WaitForSecondsRealtime(s);
    static string Scene => SceneManager.GetActiveScene().name;
    static string Selected => EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : "nothing";

    void Find()
    {
        menu = FindFirstObjectByType<MainMenuUIController>();
        g = F<GlobalSettings>(menu, "global");
    }

    RectTransform At(string path) => (RectTransform) menu.transform.Find(path);

    // in units of the canvas, measured from the middle of the screen
    Rect Box(string path)
    {
        var w = new Vector3[4];
        At(path).GetWorldCorners(w);
        Vector2 a = menu.transform.InverseTransformPoint(w[0]), b = menu.transform.InverseTransformPoint(w[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    // screen position of a point in units of the canvas
    Vector2 Screen_(Vector2 p) => menu.transform.TransformPoint(p);

    string Hit(Vector2 p)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Screen_(p) }, hits);
        return hits.Count > 0 ? hits[0].gameObject.name : "nothing";
    }

    IEnumerator Shot(string n)
    {
        float speed = Time.timeScale;
        Time.timeScale = 0;
        var c = menu.GetComponentInParent<Canvas>().rootCanvas;
        var cam = Camera.main;
        var rt = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 5;
        yield return Frames(3);
        cam.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        SaveScreenshot(image, n);
        RenderTexture.active = null;
        cam.targetTexture = null;
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        yield return Frames(3);
        Time.timeScale = speed;
    }

    IEnumerator Press(Key k)
    {
        InputSystem.QueueStateEvent(kb, new KeyboardState(k));
        yield return R(.1f);
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return R(.1f);
    }

    IEnumerator Press(GamepadButton b)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(b));
        yield return R(.1f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return R(.1f);
    }

    IEnumerator Click(Vector2 p)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Screen_(p) });
        yield return R(.05f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Screen_(p) }.WithButton(MouseButton.Left));
        yield return R(.05f);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Screen_(p) });
        yield return R(.4f);
    }

    IEnumerator Menu()
    {
        g.OpenMenu();
        yield return R(.3f);
        Find();
    }

    // rotation of the plate, 0 = flat, 90 = only its edge is visible
    float Turn => Mathf.Abs(Mathf.DeltaAngle(0, At("Controls/Mode Sign/Plate").localEulerAngles.x));
    float SignX => At("Controls/Mode Sign").anchoredPosition.x;

    // fixed 60 frames per second
    IEnumerator Animations()
    {
        S(g, "chosenMode", null);
        S(g, "mode", GameMode.KeinTempolimit);
        g.OpenMenu();
        yield return null;
        yield return null;
        Find();
        Time.captureFramerate = 60;
        yield return null;
        Check("sign waits outside of the screen", Box("Controls/Mode Sign").xMax <= -540, Box("Controls/Mode Sign").xMax);

        // intro
        float signStart = -1, signEnd = -1, pedalStart = -1, pedalEnd = -1, farthest = -999, begin = Time.time;
        var pedal = At("Controls/StartButton");
        bool changedEarly = false;
        int shot = 0;
        for (int i = 0; i < 60 * 8 && (signEnd < 0 || pedalEnd < 0); i++)
        {
            yield return null;
            float now = Time.time - begin, pedalTurn = Mathf.Abs(Mathf.DeltaAngle(0, pedal.localEulerAngles.x));
            farthest = Mathf.Max(farthest, SignX);
            if (signStart < 0 && SignX > -759)
                signStart = now;
            if (pedalStart < 0 && pedalTurn < 89)
                pedalStart = now;
            if (pedalStart > 0 && pedalEnd < 0 && pedalTurn < .01f)
                pedalEnd = now;
            if (signStart > 0 && signEnd < 0 && F<Animator>(FindFirstObjectByType<ModeSign>(), "animator").GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                signEnd = now;
            changedEarly |= Turn > 0 || Name != "KEIN TEMPOLIMIT";
            if (signStart > 0 && shot < 5 && now - signStart > shot * .2f)
                yield return Shot("intro_" + shot++);
        }
        Check("sign moves in together with the pedals", signStart > 0 && signEnd > signStart && Mathf.Abs(signStart - pedalStart) < .35f && Mathf.Abs(signEnd - pedalEnd) < .35f, $"sign {signStart:F2} to {signEnd:F2} s, pedals {pedalStart:F2} to {pedalEnd:F2} s");
        Check("sign ends in its place", Mathf.Abs(SignX + 297f) < .1f && farthest < -275 && !changedEarly, $"x {SignX:F1}, farthest {farthest:F1}");

        // flip
        yield return Flip("KEIN TEMPOLIMIT", "VOLLGAS", true);
        yield return Flip("VOLLGAS", "CLASSIC", false);

        // fast taps
        var sign = FindFirstObjectByType<ModeSign>();
        for (int i = 0; i < 5; i++)
        {
            sign.ShowNextMode();
            for (int k = 0; k < 4; k++)
                yield return null;
        }
        for (int k = 0; k < 30; k++)
            yield return null;
        Check("5 fast taps end with the right text", g.GetMode() == GameMode.Vollgas && Name == "VOLLGAS" && Turn == 0, $"{g.GetMode()} {Name} {Turn}");

        // a slow computer, the whole flip fits into one frame
        Time.captureFramerate = 3;
        for (int i = 0; i < 3; i++)
        {
            sign.ShowNextMode();
            for (int k = 0; k < 4; k++)
                yield return null;
            Check($"right text at 3 frames per second, tap {i + 1}", (int) g.GetMode() == i % 3 && Header == $"MODE {i % 3 + 1}/3" && Turn == 0, $"{g.GetMode()} {Header} {Turn}");
        }

        // tapped while it is still moving in
        g.OpenMenu();
        yield return null;
        yield return null;
        Find();
        Time.captureFramerate = 60;
        for (int i = 0; i < 60 * 8 && SignX < -600; i++)
            yield return null;
        float before = SignX, jump = 0;
        FindFirstObjectByType<ModeSign>().ShowNextMode();
        for (int i = 0; i < 90; i++)
        {
            float last = SignX;
            yield return null;
            jump = Mathf.Max(jump, Mathf.Abs(SignX - last));
        }
        Check("a tap while moving in does not disturb the movement", before < -400 && jump < 25 && Mathf.Abs(SignX + 297f) < .1f && Name == "CLASSIC", $"tapped at {before:F0}, largest step {jump:F1}, now {SignX:F1} {Name}");
        Time.captureFramerate = 0;
        S(g, "chosenMode", null);
    }

    IEnumerator Flip(string from, string to, bool shots)
    {
        float x = SignX, changedAt = -1, moved = 0;
        string old = Name;
        FindFirstObjectByType<ModeSign>().ShowNextMode();
        int frames = 0;
        for (int i = 0; i < 40; i++)
        {
            yield return null;
            moved = Mathf.Max(moved, Mathf.Abs(SignX - x));
            if (Turn > 0)
                frames++;
            if (changedAt < 0 && Name != old)
                changedAt = Turn;
            if (shots && i < 16 && i % 3 == 0)
                yield return Shot("flip_" + i / 3);
        }
        Check($"flip from {from} to {to}", old == from && Name == to && changedAt > 60 && Turn == 0 && moved < .1f && Hit(Box("Controls/Mode Sign").center) == "Mode Sign", $"{old} to {Name}, text changed at {changedAt:F0} degrees, {frames} frames, now {Turn}, moved {moved:F1}");
    }

    string Name => At("Controls/Mode Sign/Plate/Name").GetComponent<TextMeshProUGUI>().text.Replace("\n", " ");
    string Header => At("Controls/Mode Sign/Plate/Header").GetComponent<TextMeshProUGUI>().text;

    IEnumerator Start()
    {
        yield return null;
        RemoveRealDevices();
        Find();
        S(g, "mode", GameMode.KeinTempolimit);
        kb = InputSystem.AddDevice<Keyboard>();
        pad = InputSystem.AddDevice<Gamepad>();
        yield return Animations();
        yield return Menu();
        Time.timeScale = 6;
        yield return R(2f);
        Time.timeScale = 1;
        yield return R(.3f);

        // --- layout
        foreach (int height in new[] { 1440, 1600, 1920, 2400 })
        {
            PlayModeWindow.SetCustomRenderingResolution(1080, (uint) height, "probe");
            yield return Frames(4);
            var sign = Box("Controls/Mode Sign");
            var start = Box("Controls/StartButton");
            var settings = Box("Controls/SettingsButton");
            // the visible part of the logo, see the transparent border of its texture
            var box = Box("Logo Area/Logo");
            float cell = box.height / 810;
            var logo = Rect.MinMaxRect(box.xMin + 59 * cell, box.yMax - 594 * cell, box.xMin + 1021 * cell, box.yMax - 16 * cell);
            float unit = 1080 / (2 * Camera.main.orthographicSize * Camera.main.aspect);
            var c = GameObject.Find("Main Car").GetComponent<PolygonCollider2D>().bounds;
            var car = Rect.MinMaxRect(c.min.x * unit, c.min.y * unit, c.max.x * unit, c.max.y * unit);
            Check($"{height}: logo is complete and above the pedals", logo.yMax <= height / 2 && logo.yMin >= start.yMax, $"logo {logo.yMin:F0} to {logo.yMax:F0}, screen {height / 2}, start pedal {start.yMax:F0}, scale {box.height / 810:F2}");
            Check($"{height}: sign touches nothing", sign.xMin >= -540 && !sign.Overlaps(logo) && !sign.Overlaps(start) && !sign.Overlaps(settings) && !sign.Overlaps(car), $"sign {sign}, car {car}");
            float signCenter = Box("Controls/Mode Sign").center.x, pedalCenter = Box("Controls/SettingsButton").center.x;
            Check($"{height}: sign is centered above the settings pedal", Mathf.Abs(signCenter - pedalCenter) < .1f, $"{signCenter:F1} {pedalCenter:F1}");
            Check($"{height}: pedals are completely on the screen", settings.xMin >= -540 && start.xMax <= 540 && Mathf.Abs(settings.xMin + start.xMax) < .1f, $"{settings.xMin:F0} to {start.xMax:F0}");
            var points = new[] { new Vector2(sign.xMin + 25, sign.yMin + 25), new Vector2(sign.xMax - 25, sign.yMax - 25), sign.center };
            Check($"{height}: whole sign can be clicked", points.All(p => Hit(p) == "Mode Sign"), string.Join(" ", points.Select(Hit)));
            Vector2 label = new Vector2(start.center.x + 100, start.yMax - 50);
            Check($"{height}: START label can be clicked", Hit(label) == "StartButton", Hit(label));
            yield return Shot("menu_" + height);
        }
        Check("normal size at 9:16 and taller", At("Logo Area").localScale == Vector3.one, At("Logo Area").localScale);
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "probe");
        yield return Frames(4);

        // --- sign
        mouse = InputSystem.AddDevice<Mouse>();
        var seen = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            var texts = At("Controls/Mode Sign").GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var t in texts)
            {
                t.ForceMeshUpdate();
                Check($"{Name}: text fits", t.GetPreferredValues().x <= t.rectTransform.rect.width && t.font.HasCharacters(t.text.Replace("\n", "")), $"{t.name} {t.GetPreferredValues().x:F0} of {t.rectTransform.rect.width:F0}");
            }
            seen.Add($"{Header} {Name} {g.GetMode()}");
            yield return Shot("sign_" + i);
            yield return Click(Box("Controls/Mode Sign").center);
        }
        Check("every click shows the next mode", string.Join(", ", seen) == "MODE 2/3 KEIN TEMPOLIMIT KeinTempolimit, MODE 3/3 VOLLGAS Vollgas, MODE 1/3 CLASSIC Classic, MODE 2/3 KEIN TEMPOLIMIT KeinTempolimit", string.Join(", ", seen));
        Check("still in the menu, asset not changed", Scene == "MainMenu" && g.GetMode() == GameMode.Vollgas && F<GameMode>(g, "mode") == GameMode.KeinTempolimit, $"{g.GetMode()} {F<GameMode>(g, "mode")}");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(540, 1900) });
        yield return R(.1f);
        yield return R(.2f);
        float unmarked = At("Controls/Mode Sign").GetComponent<CanvasRenderer>().GetAlpha();
        Check("nothing stays marked without the mouse", Selected == "nothing" && unmarked == 0, $"{Selected} {unmarked}");
        InputSystem.RemoveDevice(mouse);

        // --- keyboard
        yield return Press(Key.Enter);
        yield return R(.3f);
        Check("Enter starts the chosen mode", Scene == "GameScene" && g.EndsWithFirstHit() && F<int>(g, "kmh") >= 150, $"{Scene} {g.GetMode()} {F<int>(g, "kmh")} km/h");
        g.EndGame();
        g.StartGame(); // what Retry does
        yield return R(.3f);
        Check("retry keeps the mode", Scene == "GameScene" && g.GetMode() == GameMode.Vollgas, g.GetMode());
        yield return Menu();
        Check("menu keeps the mode", Name == "VOLLGAS" && Header == "MODE 3/3", $"{Header} {Name}");
        yield return Press(Key.Space);
        yield return R(.3f);
        Check("Space starts", Scene == "GameScene", Scene);

        yield return Menu();
        Time.timeScale = 6;
        yield return R(1.5f);
        Time.timeScale = 1;
        yield return R(.2f);
        yield return Press(Key.RightArrow);
        Check("first arrow key marks Start", Scene == "MainMenu" && Selected == "StartButton", Selected);
        yield return R(.2f);
        yield return Shot("marked_start");
        yield return Press(Key.LeftArrow);
        string left = Selected;
        yield return R(.2f);
        yield return Shot("marked_sign");
        float marked = At("Controls/Mode Sign").GetComponent<CanvasRenderer>().GetAlpha();
        yield return Press(Key.Enter);
        yield return R(.3f);
        Check("Left marks the sign, Enter there selects the next mode", left == "Mode Sign" && marked == 1 && Scene == "MainMenu" && Name == "CLASSIC", $"{left} {marked} {Scene} {Name}");
        yield return Press(Key.DownArrow);
        string down = Selected;
        yield return Press(Key.UpArrow);
        string up = Selected;
        yield return Press(Key.RightArrow);
        string right = Selected;
        yield return Press(Key.LeftArrow);
        yield return Press(Key.DownArrow);
        yield return Press(Key.RightArrow);
        Check("arrow keys reach everything", $"{down} {up} {right} {Selected}" == "SettingsButton Mode Sign StartButton StartButton", $"{down} {up} {right} {Selected}");
        yield return Press(Key.LeftArrow);
        yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        var settingsMenu = F<SettingsMenuController>(menu, "settingsMenu").gameObject;
        Check("Enter on the pedal opens the settings", settingsMenu.activeSelf && Scene == "MainMenu", $"{settingsMenu.activeSelf} {Scene}");
        yield return Press(Key.Space);
        yield return Press(Key.Enter);
        EventSystem.current.SetSelectedGameObject(null); // like a click next to the sliders
        yield return Press(Key.Enter);
        yield return R(.2f);
        Check("no start while the settings are open", settingsMenu.activeSelf && Scene == "MainMenu", $"{settingsMenu.activeSelf} {Scene}");
        EventSystem.current.SetSelectedGameObject(settingsMenu.transform.Find("Content/Back Button").gameObject);
        yield return Press(Key.Enter);
        yield return R(.3f);
        Check("closing the settings with Enter does not start", !settingsMenu.activeSelf && Scene == "MainMenu", $"{settingsMenu.activeSelf} {Scene}");
        yield return Press(Key.Enter);
        yield return R(.3f);
        Check("the next Enter starts", Scene == "GameScene" && g.GetMode() == GameMode.Classic, $"{Scene} {g.GetMode()}");

        // --- gamepad
        yield return Menu();
        yield return Press(GamepadButton.DpadLeft);
        Check("gamepad marks Start", Selected == "StartButton", Selected);
        yield return Press(GamepadButton.South);
        yield return R(.3f);
        Check("gamepad starts", Scene == "GameScene", Scene);
        yield return Menu();
        yield return Press(GamepadButton.South);
        yield return R(.3f);
        Check("gamepad starts without marking anything first", Scene == "GameScene", Scene);
        Done();
    }
}
#endif
