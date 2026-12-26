#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

[DefaultExecutionOrder(10000)] // Part A: pedals, window resize, music and engine sound. Part B: steering, fuel, damage, skid marks, spawning, score.
public class BugFixProbe : Probe
{
    Transform watch; float drawn; void LateUpdate()
    {
        if (watch)
            drawn = Mathf.DeltaAngle(0, watch.eulerAngles.x);
    }

    IEnumerator Mouse_(Mouse m, Vector2 p, bool down)
    {
        InputSystem.QueueStateEvent(m, new MouseState { position = p }.WithButton(MouseButton.Left, down));
        yield return null;
        yield return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Launch<BugFixProbe>("AB");
    }

    static WaitForSecondsRealtime R(float s) => new WaitForSecondsRealtime(s);
    PlayerController pc;
    GlobalSettings g;
    Gamepad pad;
    Keyboard kb;
    Touchscreen ts;

    IEnumerator Shot(string n)
    {
        var c = FindFirstObjectByType<MainMenuUIController>().GetComponentInParent<Canvas>().rootCanvas;
        var cam = Camera.main;
        var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var old = c.renderMode;
        cam.targetTexture = rt;
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 5;
        yield return null;
        yield return null;
        cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        SaveScreenshot(t, n);
        RenderTexture.active = null;
        cam.targetTexture = null;
        c.renderMode = old;
        yield return null;
        yield return null;
    }

    int Lane => F<int>(pc, "lane");

    IEnumerator Keys(params Key[] k)
    {
        InputSystem.QueueStateEvent(kb, new KeyboardState(k));
        yield return Frames(4);
    }

    IEnumerator Stick(float x)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(x, 0) });
        yield return Frames(4);
    }

    IEnumerator Swipe(params Vector2[] d)
    {
        var p = new Vector2(500, 900);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = TouchPhase.Began, position = p });
        yield return null;
        foreach (var v in d)
        {
            p += v;
            InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = TouchPhase.Moved, position = p, delta = v });
            yield return null;
        }
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = TouchPhase.Ended, position = p });
        yield return Frames(4);
    }

    IEnumerator ToLane(int l)
    {
        yield return Frames(60);
        while (Lane != l)
            Call(pc, "Move", Math.Sign(l - Lane));
        yield return Frames(70);
    }

    void Find()
    {
        pc = FindFirstObjectByType<PlayerController>();
        g = F<GlobalSettings>(pc, "global");
    }

    IEnumerator Fresh(bool god, bool spawner)
    {
        g.StartGame();
        yield return null;
        yield return null;
        Find();
        S(pc, "godMode", god);
        FindFirstObjectByType<ObstacleSpawnerController>().enabled = true;
        if (!spawner)
            Destroy(FindFirstObjectByType<ObstacleSpawnerController>().gameObject);
        yield return null;
    }

    GameObject Spawn(string n, float x, float y, bool moving)
    {
        var o = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + n + ".prefab"));
        o.GetComponent<ObstacleController>().enabled = moving;
        o.transform.position = new Vector3(x, y, 0);
        Physics2D.SyncTransforms();
        return o;
    }

    IEnumerator Start()
    {
        if (SessionState.GetInt("probe", 0) == 2)
        {
            yield return null;
            Find();
            Check("Editor: new play session starts running after an earlier game over", g.IsRunning(), "running=" + g.IsRunning());
            SessionState.SetInt("probe", 0);
            Done();
            yield break;
        }
        RemoveRealDevices();
        if (Part == "A")
        {
            Time.timeScale = 6;
            var all = FindObjectsByType<ButtonController>(FindObjectsSortMode.None);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 12 && all.Any(b => Mathf.Abs(Mathf.DeltaAngle(0, b.transform.eulerAngles.x)) > .1f))
                yield return null;
            yield return R(.4f);
            Console.WriteLine($"PROBE info intro took {Time.time:F1} s");
        }
        Time.timeScale = 1;
        yield return R(.1f);
        var ui = FindFirstObjectByType<MainMenuUIController>();
        g = F<GlobalSettings>(ui, "global");
        var music = F<AudioController>(ui, "backgroundMusic");
        var ms = music.GetComponent<AudioSource>();
        Console.WriteLine($"PROBE info screen {Screen.width}x{Screen.height} refresh {Screen.currentResolution.refreshRateRatio.value} cap {Application.targetFrameRate} audio {AudioSettings.outputSampleRate}");
        if (Part == "A")
        {
            // --- menu
            var pedal = FindObjectsByType<ButtonController>(FindObjectsSortMode.None)[0];
            Console.WriteLine($"PROBE info pedal {pedal.name} at rest {pedal.transform.eulerAngles} state {pedal.GetComponent<Animator>().GetCurrentAnimatorClipInfo(0).Select(x => x.clip.name).FirstOrDefault()} {pedal.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime:F1}");
            pedal.AnimateClick();
            yield return R(.8f);
            Console.WriteLine("PROBE info pedal pressed " + pedal.transform.eulerAngles);
            Check("pedal animation ends after press", F<float>(pedal, "rotationX") == -45f);
            pedal.AnimateRelease();
            yield return R(.8f);
            Check("pedal animation ends after release", F<float>(pedal, "rotationX") == 0f && Mathf.Abs(Mathf.DeltaAngle(0, pedal.transform.eulerAngles.x)) < .01f, pedal.transform.eulerAngles.x);
            {
                var set = FindFirstObjectByType<SettingsMenuController>(FindObjectsInactive.Include);
                var b = FindObjectsByType<ButtonController>(FindObjectsSortMode.None).First(x => x.CompareTag("Settings Button"));
                watch = b.transform;
                var m = InputSystem.AddDevice<Mouse>();
                var w = new Vector3[4];
                ((RectTransform) b.transform).GetWorldCorners(w);
                var mid = (Vector2) (w[0] + w[2]) / 2;
                var high = new Vector2(mid.x, w[2].y - 8);
                yield return Mouse_(m, mid, false);
                yield return Mouse_(m, mid, true);
                yield return R(.5f);
                Check("pedal is drawn tilted while pressed", Mathf.Abs(drawn + 45) < 1, $"drawn {drawn:F1}, want -45");
                yield return Mouse_(m, mid, false);
                yield return R(.6f);
                Check("pedal comes back when released", Mathf.Abs(drawn) < .2f && set.gameObject.activeSelf, $"drawn {drawn:F1} settings open {set.gameObject.activeSelf}");
                set.Close();
                yield return R(.2f);
                foreach (var hold in new[] { .02f, .1f, .5f })
                {
                    yield return Mouse_(m, high, false);
                    yield return Mouse_(m, high, true);
                    yield return R(hold);
                    yield return Mouse_(m, high, false);
                    yield return null;
                    Check($"click on the upper edge of the pedal works, held {hold} s", set.gameObject.activeSelf, $"drawn {drawn:F1}");
                    set.Close();
                    yield return R(.6f);
                }
                yield return Mouse_(m, mid, true);
                yield return R(.3f);
                yield return Mouse_(m, new Vector2(mid.x, 1700), true);
                yield return R(.5f);
                float off = drawn;
                yield return Mouse_(m, new Vector2(mid.x, 1700), false);
                yield return null;
                Check("dragging off the pedal cancels", Mathf.Abs(off) < .2f && !set.gameObject.activeSelf, $"drawn {off:F1} open {set.gameObject.activeSelf}");
                InputSystem.RemoveDevice(m);
                watch = null;
                b.AnimateClick();
                yield return R(.5f);
                yield return Shot("pressed");
                b.AnimateRelease();
                yield return R(.5f);
            }
            PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "probe");
            yield return R(.3f);
            {
                var c = F<RectTransform>(ui, "controls");
                float want = -((RectTransform) ui.transform).rect.height / 2 + 540;
                Check("menu follows a window resize", Mathf.Abs(c.anchoredPosition.y - want) < 1 && Mathf.Abs(Camera.main.orthographicSize - 18.75f) < .01f, $"screen {Screen.width}x{Screen.height} pedals y={c.anchoredPosition.y} want {want}, camera {Camera.main.orthographicSize} want 18.75");
            }
            PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "probe");
            yield return R(.2f);
            // --- music
            g.StartGame();
            yield return R(.4f);
            music.Play();
            yield return R(1.4f);
            Check("music loop during the start fade ends at ingame volume", Mathf.Abs(ms.volume - .1f) < .001f, ms.volume);
            Find();
            S(pc, "godMode", true);
            ms.time = ms.clip.length - .6f;
            yield return R(2.2f);
            Check("music restarts when the track ended early (background tab)", ms.isPlaying && Mathf.Abs(ms.volume - .1f) < .001f, $"playing={ms.isPlaying} time={ms.time:F1} vol={ms.volume}");
            ms.time = 30;
            if (!ms.isPlaying)
                ms.Play();
            yield return R(.3f);
            var car = FindFirstObjectByType<CarSoundController>();
            var cs = car.GetComponents<AudioSource>();
            var cfg = AudioSettings.GetConfiguration();
            cfg.dspBufferSize = cfg.dspBufferSize == 512 ? 1024 : 512;
            AudioSettings.Reset(cfg);
            yield return R(1.5f);
            Check("music goes on where it was after a device change", ms.time > 30 && ms.time < 34, $"{ms.time:F1}");
            Check("music survives an audio device change", ms.isPlaying && Mathf.Abs(ms.volume - .1f) < .001f, $"playing={ms.isPlaying} time={ms.time:F1} vol={ms.volume:F2}");
            Check("engine survives an audio device change", cs.Any(s => s.isPlaying && s.volume > .5f), string.Join(" ", cs.Select(s => s.isPlaying + "/" + s.volume)));
            // --- engine sound
            yield return Fresh(true, false);
            car = FindFirstObjectByType<CarSoundController>();
            cs = car.GetComponents<AudioSource>();
            yield return R(.8f);
            Check("engine runs while driving", cs.Any(s => s.isPlaying && s.volume == 1));
            float pitch = cs[0].pitch;
            g.EndGame();
            yield return R(1f);
            Check("engine is silent after game over", cs.All(s => !s.isPlaying || s.volume == 0), string.Join(" ", cs.Select(s => $"{s.isPlaying}/{s.volume}")) + $" pitch {pitch:F2}->{cs[0].pitch:F2}");
            Call(car, "RevTo", 2f, 1f);
            Call(car, "RevTo", 2f, 1f);
            Check("engine rev change after game over does not freeze", true);
            // --- engine sound of the fast modes: one steady loop, any fade between two copies would be audible
            foreach (var (mode, carVolume) in new[] { (GameMode.KeinTempolimit, 1f), (GameMode.Vollgas, .4f), (GameMode.Vollgas, 1f) })
            {
                S(g, "mode", mode);
                g.SetCarVolume(carVolume);
                yield return Fresh(true, false);
                car = FindFirstObjectByType<CarSoundController>();
                cs = car.GetComponents<AudioSource>();
                float first = cs[0].volume, jump = 0, volumeBefore = first, fadeTime = 0;
                while (cs[0].volume < carVolume && fadeTime < 3)
                {
                    yield return null;
                    fadeTime += Time.deltaTime;
                    jump = Mathf.Max(jump, cs[0].volume - volumeBefore);
                    volumeBefore = cs[0].volume;
                }
                Check($"engine of {mode} fades in to {carVolume}", first <= .16f * carVolume && jump <= .051f * carVolume && fadeTime > .8f && fadeTime < 1.6f && cs[0].isPlaying && cs[0].clip.name == "Engine Loop", $"starts at {first:F3}, largest jump {jump:F3}, {fadeTime:F2} s");
            }
            yield return Fresh(true, false);
            cs = FindFirstObjectByType<CarSoundController>().GetComponents<AudioSource>();
            yield return R(.3f);
            float atCrash = cs[0].volume;
            g.EndGame();
            yield return R(.6f);
            Check("a crash during the fade in silences the engine", atCrash > 0 && atCrash < 1 && !cs[0].isPlaying && cs[0].volume == 0, $"{atCrash:F2} to {cs[0].volume}");
            yield return Fresh(true, false);
            S(g, "kmh", 250);
            car = FindFirstObjectByType<CarSoundController>();
            cs = car.GetComponents<AudioSource>();
            yield return R(4f);
            int loops = 0, before = cs[0].timeSamples, earliest = before;
            bool steady = true;
            for (float t = 0; t < 4; t += Time.deltaTime)
            {
                yield return null;
                steady &= cs[0].isPlaying && cs[0].volume == 1 && cs[1].volume == 0;
                if (cs[0].timeSamples < before)
                    loops++;
                before = cs[0].timeSamples;
                earliest = Mathf.Min(earliest, before);
            }
            Check("Vollgas plays its own loop without fades", steady && cs[0].clip.name == "Engine Loop" && loops >= 5 && loops <= 8, $"{cs[0].clip.name}, {loops} loops");
            Check("Vollgas loop skips its first cycle, the web build can damage it", earliest / (float) cs[0].clip.frequency > .055f, $"sample {earliest} at {cs[0].clip.frequency} Hz");
            // the quiet tones and the noise need a constant level too, otherwise a second engine seems to lift the foot
            float low = Swing(cs[0].clip, 52, 8), second = Swing(cs[0].clip, 71, 6), noise = Swing(cs[0].clip, 890, 3);
            Check("no part of the Vollgas loop gets louder and quieter", low < 1.5f && second < 1.5f && noise < 3.4f, $"{low:F1}, {second:F1} and {noise:F1} dB");
            g.EndGame();
            yield return R(1f);
            Check("engine of Vollgas is silent after game over", cs.All(s => !s.isPlaying || s.volume == 0));
            S(g, "mode", GameMode.Classic);
            // --- sound of a hit that leaves some health
            bool heard = false;
            AudioSource hits = null;
            IEnumerator Touch(string prefab) // GetOutputData only returns zeros in batch mode, so this looks at isPlaying
            {
                hits = F<AudioSource>(pc, "hitSource");
                heard = hits.isPlaying;
                Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
                for (float t = 0; t < .35f; t += Time.unscaledDeltaTime)
                {
                    yield return null;
                    heard |= hits.isPlaying;
                }
            }
            var clips = new Dictionary<string, string> { { "obstacle 1", "potholeHit" }, { "obstacle 2", "coneHit" }, { "obstacle 3", "branchHit" } };
            foreach (var mode in new[] { GameMode.Classic, GameMode.KeinTempolimit })
            {
                S(g, "mode", mode);
                foreach (var (prefab, own) in clips)
                {
                    yield return Fresh(false, false);
                    bool preloaded = F<AudioClip>(pc, own).loadState == AudioDataLoadState.Loaded;
                    foreach (string other in clips.Values.Where(name => name != own))
                        S(pc, other, null); // so only the right clip can be heard
                    yield return Touch(prefab);
                    Check($"{mode}: {prefab} plays {own}", g.IsRunning() && preloaded && heard, $"played {heard}, loaded {preloaded}");
                }
            }
            S(g, "mode", GameMode.Classic);
            var levels = new List<float>();
            foreach (float carVolume in new[] { 1f, .4f, 0f })
            {
                g.SetCarVolume(carVolume);
                yield return Fresh(false, false);
                yield return Touch("obstacle 1");
                levels.Add(heard ? hits.volume : -1);
            }
            g.SetCarVolume(1);
            Check("hits follow the car volume", levels.SequenceEqual(new[] { 1f, .4f, 0f }), string.Join(" ", levels.Select(level => level.ToString("F2"))));
            yield return Fresh(false, false);
            Check("the refueling sound is loaded before the first fuel can", F<AudioClip>(pc, "refuelSound").loadState == AudioDataLoadState.Loaded);
            foreach (string hit in clips.Values)
                S(pc, hit, null); // so only the refueling can be heard
            g.SetCarVolume(.4f);
            yield return Touch("fuel can");
            Check("a fuel can plays the refueling sound with the car volume", heard && hits.volume == .4f, $"{heard} {hits.volume}");
            g.SetCarVolume(1);
            yield return Fresh(false, false);
            S(pc, "refuelSound", null);
            yield return Touch("fuel can");
            Check("a fuel can makes no hit sound", !heard, heard);
            S(pc, "health", 10);
            yield return Touch("obstacle 2");
            Check("the last hit only has the sound of the crash", !g.IsRunning() && !heard && F<AudioSource>(FindFirstObjectByType<DeathScreenController>(), "crashSound").isPlaying, heard);
            S(g, "mode", GameMode.Vollgas);
            yield return Fresh(false, false);
            yield return Touch("obstacle 2");
            Check("Vollgas only has the sound of the crash", !g.IsRunning() && !heard && F<AudioSource>(FindFirstObjectByType<DeathScreenController>(), "crashSound").isPlaying, heard);
            S(g, "mode", GameMode.Classic);
        }
        if (Part == "B")
        {
            // --- steering, fixed 60 fps
            Time.captureFramerate = 60;
            yield return Fresh(true, false);
            pad = InputSystem.AddDevice<Gamepad>();
            kb = InputSystem.AddDevice<Keyboard>();
            ts = InputSystem.AddDevice<Touchscreen>();
            yield return Frames(5);
            yield return Keys(Key.D);
            int a = Lane;
            yield return Frames(30);
            int b = Lane;
            yield return Keys();
            yield return Keys(Key.A);
            int c1 = Lane;
            yield return Keys();
            Check("keyboard: one lane per press", a == 1 && b == 1 && c1 == 0, $"{a} {b} {c1}");
            yield return Keys(Key.LeftArrow);
            a = Lane;
            yield return Keys(Key.LeftArrow, Key.RightArrow);
            yield return Keys(Key.RightArrow);
            b = Lane;
            yield return Keys();
            Check("keyboard: rolling from left to right", a == -1 && b == 0, $"{a} {b}");
            yield return ToLane(0);
            yield return Keys(Key.W);
            yield return Keys(Key.W, Key.D);
            a = Lane;
            yield return Keys();
            Check("keyboard: steering while W or Up is held", a == 1, a);
            yield return ToLane(0);
            yield return Stick(1);
            a = Lane;
            yield return Stick(0);
            yield return Stick(-1);
            b = Lane;
            yield return Stick(0);
            yield return Stick(-1);
            c1 = Lane;
            yield return Stick(0);
            Check("gamepad steers more than once", a == 1 && b == 0 && c1 == -1, $"{a} {b} {c1}");
            yield return ToLane(0);
            yield return Stick(.3f);
            a = Lane;
            yield return Stick(0);
            Check("gamepad ignores a light touch of the stick", a == 0, a);
            yield return ToLane(0);
            yield return Swipe(new Vector2(2, 0));
            a = Lane;
            Check("touch: tap with 2 px of jitter does not steer", a == 0, a);
            yield return ToLane(0);
            yield return Swipe(new Vector2(-1, 0), new Vector2(30, 2), new Vector2(60, 3), new Vector2(60, 0));
            a = Lane;
            Check("touch: swipe right with 1 px jitter to the left goes right", a == 1, a);
            yield return ToLane(0);
            yield return Swipe(new Vector2(3, 60), new Vector2(3, 80), new Vector2(2, 60));
            a = Lane;
            Check("touch: vertical swipe does not steer", a == 0, a);
            yield return ToLane(0);
            yield return Swipe(new Vector2(60, 0), new Vector2(80, 0), new Vector2(80, 0), new Vector2(80, 0));
            a = Lane;
            yield return Swipe(new Vector2(-60, 0), new Vector2(-80, 0));
            b = Lane;
            yield return Swipe(new Vector2(-90, 0));
            c1 = Lane;
            Check("touch: one lane per swipe, fast flick works", a == 1 && b == 0 && c1 == -1, $"{a} {b} {c1}");
            yield return ToLane(0);
            {
                var q = new Vector2(500, 900);
                void E(TouchPhase ph, float dx)
                {
                    q.x += dx;
                    InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = ph, position = q, delta = new Vector2(dx, 0) });
                }
                E(TouchPhase.Began, 0);
                yield return null;
                E(TouchPhase.Moved, 90);
                yield return null;
                E(TouchPhase.Ended, 0);
                yield return null;
                E(TouchPhase.Began, 0);
                yield return null;
                E(TouchPhase.Moved, -90);
                yield return null;
                E(TouchPhase.Ended, 0);
                yield return Frames(4);
                Check("touch: second swipe in the very next frame counts", Lane == 0, Lane);
            }
            // --- lane slide leaves no offset
            yield return ToLane(0);
            var tr = ((Component) pc).transform;
            var lp = tr.localPosition;
            var rnd = new System.Random(3);
            for (int i = 0; i < 40; i++)
            {
                Call(pc, "Move", rnd.Next(2) * 2 - 1);
                yield return Frames(rnd.Next(2, 25));
            }
            yield return Frames(80);
            Check("car sits exactly in its lane after 40 quick changes", Vector3.Distance(lp, tr.localPosition) < .01f && Mathf.Abs(Mathf.DeltaAngle(0, tr.eulerAngles.z)) < .1f, $"offset {Vector3.Distance(lp, tr.localPosition):F4} angle {Mathf.DeltaAngle(0, tr.eulerAngles.z):F2}");
            // --- fuel
            yield return Fresh(false, false);
            int f0 = F<int>(pc, "fuel");
            yield return Frames(300);
            int f1 = F<int>(pc, "fuel");
            Check("fuel lasts 25 s (20 units in 5 s)", Mathf.Abs(f0 - f1 - 20) <= 1, f0 - f1);
            Call(pc, "Move", 1);
            Call(pc, "Move", 1);
            f0 = F<int>(pc, "fuel");
            yield return Frames(120);
            f1 = F<int>(pc, "fuel");
            Check("emergency lane burns 8x (64 units in 2 s)", Mathf.Abs(f0 - f1 - 64) <= 1, f0 - f1);
            // --- damage
            yield return Fresh(false, false);
            var col = pc.GetComponent<PolygonCollider2D>();
            float top = col.bounds.max.y;
            var ob = Spawn("obstacle 3", 0, top + 1.6f, true);
            int guard = 0;
            while (F<int>(pc, "health") == 100 && guard++ < 60)
                yield return null;
            Call(pc, "Move", 1);
            yield return Frames(11);
            Call(pc, "Move", -1);
            yield return Frames(40);
            Check("dodging and returning: same obstacle hits once", F<int>(pc, "health") == 80, "health " + F<int>(pc, "health"));
            yield return Fresh(false, false);
            g.EndGame();
            int h0 = F<int>(pc, "health");
            Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false);
            yield return Frames(10);
            Check("no damage after game over", F<int>(pc, "health") == h0, "health " + F<int>(pc, "health"));
            yield return Fresh(false, false);
            S(pc, "fuel", 40);
            Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
            yield return Frames(4);
            Check("fuel can still refills", F<int>(pc, "fuel") >= 99, F<int>(pc, "fuel"));
            {
                S(pc, "fuel", 40);
                S(pc, "burnedFuel", 0f);
                var u = F<UIController>(pc, "canvasUI");
                u.UpdateFuel(40);
                var shown = u.GetType().GetFields(P).Where(f => f.Name.ToLower().Contains("fuel") && f.FieldType != typeof(GameObject)).ToArray();
                string B() => string.Join(" ", shown.Select(f => f.Name + "=" + f.GetValue(u)));
                string b0 = B();
                Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
                int n = 0;
                while (F<int>(pc, "fuel") == 40 && n++ < 10)
                    yield return null;
                Check("fuel gauge follows the pickup at once", B() != b0 && F<int>(pc, "fuel") == 100, b0 + " -> " + B());
            }
            for (int i = 0; i < 2; i++)
            {
                Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false);
                yield return Frames(4);
            }
            Check("two potholes end the game", !g.IsRunning() && F<int>(pc, "health") <= 0, F<int>(pc, "health"));
            // --- animation of a hit
            Animator body = null;
            string played = "";
            float strongest = 0, carMoved = 0;
            string Pose() => $"{body.transform.localPosition:F4} {Mathf.DeltaAngle(0, body.transform.localEulerAngles.z):F3} {body.transform.localScale:F4}";
            IEnumerator Watch(int frames) // which clip plays, how far it turns the picture and whether it moves the collider
            {
                body = F<Animator>(pc, "bodyAnimator");
                var place = pc.transform.position;
                played = "";
                strongest = carMoved = 0;
                for (int i = 0; i < frames; i++)
                {
                    yield return null;
                    foreach (var info in body.GetCurrentAnimatorClipInfo(0))
                        played = info.clip.name;
                    strongest = Mathf.Max(strongest, Mathf.Abs(Mathf.DeltaAngle(0, body.transform.localEulerAngles.z)));
                    carMoved = Mathf.Max(carMoved, Vector3.Distance(place, pc.transform.position) + Mathf.Abs(Mathf.DeltaAngle(0, pc.transform.eulerAngles.z)));
                }
            }
            foreach (var (prefab, clip) in new[] { ("obstacle 1", "Car Hit Pothole"), ("obstacle 2", "Car Hit Cone"), ("obstacle 3", "Car Hit Branch") })
            {
                yield return Fresh(false, false);
                yield return Watch(5);
                string rest = Pose();
                Check($"{prefab}: no animation before the hit", played == "", played);
                Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
                yield return Watch(40);
                Check($"{prefab} plays {clip}", played == clip && strongest > 1, $"{played}, {strongest:F1} degrees");
                Check($"{prefab}: the collider does not move and the picture returns", carMoved < .001f && Pose() == rest, $"collider {carMoved:F4}, {rest} -> {Pose()}");
            }
            yield return Fresh(false, false);
            Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
            yield return Watch(20);
            Check("a fuel can does not shake the car", played == "" && strongest == 0, $"{played} {strongest}");
            // --- flames out of the exhaust after refueling
            foreach (var mode in new[] { GameMode.Classic, GameMode.KeinTempolimit, GameMode.Vollgas })
            {
                S(g, "mode", mode);
                yield return Fresh(false, false);
                var flames = F<Animator>(pc, "bodyAnimator").GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.EndsWith("Flame")).ToArray();
                var shown = new List<string>();
                IEnumerator Burn(int frames)
                {
                    shown.Clear();
                    for (int i = 0; i < frames; i++)
                    {
                        yield return null;
                        shown.Add(string.Join("|", flames.Select(r => r.sprite == null ? "" : r.sprite.name)));
                    }
                }
                string Order() => string.Concat(shown.Where((s, i) => i == 0 || s != shown[i - 1]).Select(s => s == "|" ? "-" : s.Split('|')[0] == s.Split('|')[1] ? s[^1..] : "?"));
                yield return Burn(5);
                Check($"{mode}: no flames without a fuel can", flames.Length == 2 && Order() == "-", $"{flames.Length} {Order()}");
                Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
                yield return Burn(45);
                int burning = shown.Count(s => s != "|");
                Check($"{mode}: a fuel can lights both flames for a moment", Order() == "-01234567-" && burning >= 22 && burning <= 27, $"{Order()}, {burning} frames");
                Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
                yield return Burn(12);
                Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
                yield return Burn(45);
                Check($"{mode}: the next fuel can starts the flames again", Order().EndsWith("01234567-") && Order().Count(c => c == '0') == 1, Order());
                Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
                yield return Burn(8);
                Spawn("obstacle 2", pc.transform.position.x, pc.transform.position.y, false);
                yield return Burn(45);
                Check($"{mode}: a hit does not stop the flames, and they go out", Order().EndsWith("67-") && !Order().Contains("0") && g.IsRunning() != g.EndsWithFirstHit(), Order());
            }
            S(g, "mode", GameMode.Classic);
            yield return Fresh(false, false);
            var smoke = pc.GetComponentsInChildren<ParticleSystemRenderer>();
            var picture = F<Animator>(pc, "bodyAnimator");
            Check("the flames are behind the car and in front of the smoke", smoke.Length == 2 && picture.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.EndsWith("Flame")).All(r => r.sortingLayerID == smoke[0].sortingLayerID && r.sortingOrder > smoke[0].sortingOrder && r.sortingOrder < picture.GetComponent<SpriteRenderer>().sortingOrder));
            // --- the fuel bar burns on the emergency lane
            foreach (var mode in new[] { GameMode.Classic, GameMode.KeinTempolimit, GameMode.Vollgas })
            {
                S(g, "mode", mode);
                Image bar = null, needle = null, flame = null;
                IEnumerator Begin()
                {
                    yield return Fresh(false, false);
                    bar = F<Image>(FindFirstObjectByType<UIController>(), "fuelBar");
                    needle = bar.transform.Find("Needle").GetComponent<Image>();
                    flame = bar.transform.Find("Flame").GetComponent<Image>();
                    Call(pc, "Move", 1);
                    yield return Frames(30);
                }
                string Look() => $"{ColorUtility.ToHtmlStringRGB(bar.color)} {(needle.color.a == 1 ? "line" : needle.color.a > 0 ? "fade" : "")}{(flame.color.a == 1 ? "flame" : flame.color.a > 0 ? "fade" : "")}";
                const string normal = "D0102A line", burning = "FF7814 flame";
                yield return Begin();
                Check($"{mode}: the fuel bar is red next to the emergency lane", Lane == 1 && Look() == normal, Look());
                // every fade: how many frames it took and the largest step of a frame
                int fadeFrames = 0;
                float jump = 0;
                IEnumerator Fade(int frames)
                {
                    fadeFrames = 0;
                    jump = 0;
                    float before = flame.color.a;
                    for (int i = 0; i < frames; i++)
                    {
                        yield return null;
                        float now = flame.color.a;
                        if (now != before)
                            fadeFrames++;
                        jump = Mathf.Max(jump, Mathf.Abs(now - before), Mathf.Abs(now + needle.color.a - 1));
                        before = now;
                    }
                }
                Call(pc, "Move", 1);
                yield return Fade(3);
                bool atOnce = Look().EndsWith("fadefade");
                yield return Frames(12);
                Check($"{mode}: it starts to burn as soon as the car changes to the emergency lane", Lane == 2 && atOnce && Look() == burning, Look());
                var frames = new List<string>();
                bool steady = true;
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    frames.Add(flame.sprite.name[^1..]);
                    steady &= Look() == burning;
                }
                string order = string.Concat(frames.Where((s, i) => i == 0 || s != frames[i - 1]));
                Check($"{mode}: the flames loop", steady && "012301230123".Contains(order) && order.Length >= 8, order);
                var barEdge = new Vector3[4];
                var flameEdge = new Vector3[4];
                bar.rectTransform.GetWorldCorners(barEdge);
                flame.rectTransform.GetWorldCorners(flameEdge);
                float level = Mathf.InverseLerp(flameEdge[0].y, flameEdge[1].y, barEdge[1].y);
                Check($"{mode}: the flames sit on the level and are cut off at the window", Mathf.Abs(level - .25f) < .001f && flame.GetComponentInParent<RectMask2D>() != null && flameEdge[0].x < barEdge[0].x && flameEdge[2].x > barEdge[2].x, $"{level:F3}");
                Call(pc, "Move", 1); // there is no lane further right
                yield return Frames(2);
                Check($"{mode}: steering against the edge keeps it burning", Look() == burning, Look());
                Call(pc, "Move", -1);
                yield return Fade(20);
                Check($"{mode}: it fades to red after leaving", Look() == normal && fadeFrames >= 11 && fadeFrames <= 14 && jump < .1f, $"{Look()}, {fadeFrames} frames, steps up to {jump:F2}");
                Call(pc, "Move", 1);
                yield return Fade(6);
                float half = flame.color.a, first = jump;
                Call(pc, "Move", -1);
                yield return Fade(20);
                Check($"{mode}: a short visit fades back without a jump", half > .2f && half < .7f && first < .1f && jump < .1f && Look() == normal, $"{half:F2}, steps up to {Mathf.Max(first, jump):F2}, {Look()}");
                Call(pc, "Move", 1);
                yield return Frames(15);
                string back = Look();
                S(pc, "health", 10);
                HitNow("obstacle 2");
                yield return Frames(18);
                Check($"{mode}: a crash ends the fire", back == burning && !g.IsRunning() && Look() == normal, $"{back}, {Look()}");
                yield return Begin();
                Call(pc, "Move", 1);
                S(pc, "fuel", 5);
                yield return Frames(30);
                Check($"{mode}: an empty tank ends the fire", !g.IsRunning() && Look() == normal, Look());
            }
            S(g, "mode", GameMode.Classic);
            yield return Fresh(false, false);
            Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false);
            yield return Watch(4);
            Call(pc, "Move", 1);
            yield return Frames(70);
            Check("steering works during the animation", Lane == 1 && Mathf.Abs(pc.transform.position.x - g.GetLaneWidth()) < .01f && Mathf.Abs(Mathf.DeltaAngle(0, pc.transform.eulerAngles.z)) < .1f, $"lane {Lane}, x {pc.transform.position.x:F3}");
            Spawn("obstacle 3", pc.transform.position.x, pc.transform.position.y, false);
            yield return Watch(5);
            Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false); // while the last animation still runs
            yield return Watch(40);
            string wreck = Pose();
            yield return Frames(60);
            Check("the last hit plays Car Wreck Left and the car stays like that", !g.IsRunning() && played == "Car Wreck Left" && strongest > 10 && carMoved < .001f && Pose() == wreck && Mathf.Abs(Mathf.DeltaAngle(0, body.transform.localEulerAngles.z)) > 5, $"{played}, {wreck} -> {Pose()}");
            S(g, "mode", GameMode.Vollgas);
            yield return Fresh(false, false);
            Spawn("obstacle 2", pc.transform.position.x, pc.transform.position.y, false);
            yield return Watch(40);
            Check("the first hit in Vollgas plays Car Wreck Left", !g.IsRunning() && played == "Car Wreck Left", played);
            yield return Fresh(false, false);
            Call(pc, "Move", 1);
            yield return Frames(8);
            Spawn("obstacle 2", pc.transform.position.x, pc.transform.position.y, false);
            yield return Watch(40);
            float turned = Mathf.DeltaAngle(0, body.transform.eulerAngles.z);
            Check("a crash while steering to the right turns the car further to the right", played == "Car Wreck Right" && turned < -14, $"{played}, {turned:F1} degrees");
            S(g, "mode", GameMode.Classic);
            // --- engine during a hit: the tires have no grip as long as the animation plays
            CarSoundController engine = null;
            AudioSource sound1 = null, sound2 = null;
            float lowest = 0, highest = 0, without = 0;
            IEnumerator Drive(bool brake) // Classic, only this mode brakes
            {
                S(g, "mode", GameMode.Classic);
                yield return Fresh(false, false);
                engine = FindFirstObjectByType<CarSoundController>();
                sound1 = engine.GetComponents<AudioSource>()[0];
                sound2 = engine.GetComponents<AudioSource>()[1];
                S(engine, "revs", brake ? 2.4f : 2.1f);
                S(engine, "currentGear", 5);
                S(engine, "nextGearToDownshiftAt", 7);
                S(engine, "howManyTimesToDownshift", 2);
                S(engine, "downShifting", brake);
                Call(engine, "CheckState");
                yield return null;
            }
            IEnumerator Listen(float seconds) // range of the pitch, and how long it differs from the revs with grip
            {
                lowest = 9;
                highest = without = 0;
                float revsBefore = F<float>(engine, "revs"); // the pitch follows the revs at the end of the frame
                for (float t = 0; t < seconds; t += Time.deltaTime)
                {
                    yield return null;
                    lowest = Mathf.Min(lowest, sound1.pitch);
                    highest = Mathf.Max(highest, sound1.pitch);
                    float revs = F<float>(engine, "revs");
                    if (Mathf.Min(Mathf.Abs(sound1.pitch - revs), Mathf.Abs(sound1.pitch - revsBefore)) > .001f || sound1.pitch != sound2.pitch)
                        without += Time.deltaTime;
                    revsBefore = revs;
                }
            }
            string Heard() => $"pitch {lowest:F2} to {highest:F2}, {without:F2} s without grip";
            foreach (var (prefab, seconds) in new[] { ("obstacle 1", .42f), ("obstacle 2", .23f), ("obstacle 3", .33f) })
            {
                yield return Drive(false);
                Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
                yield return Listen(1);
                Check($"{prefab} on the gas: the engine revs to the redline and back", highest > 2.99f && lowest > 2 && Mathf.Abs(without - seconds - .2f) < .08f, Heard());
                yield return Drive(true);
                Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
                yield return Listen(1);
                Check($"{prefab} on the brake: the revs fall further than usual and come back", lowest < 1.01f && highest < 2.5f && Mathf.Abs(without - seconds - .2f) < .08f, Heard());
            }
            // the end of a gear has the highest revs, so the redline is closest there
            foreach (var (prefab, seconds, kmh) in new[] { ("obstacle 1", .42f, 130), ("obstacle 2", .23f, 149), ("obstacle 3", .33f, 230) })
            {
                S(g, "mode", GameMode.KeinTempolimit);
                yield return Fresh(false, false);
                engine = FindFirstObjectByType<CarSoundController>();
                sound1 = engine.GetComponents<AudioSource>()[0];
                sound2 = engine.GetComponents<AudioSource>()[1];
                S(g, "kmh", kmh);
                S(engine, "smoothKmh", (float) kmh);
                yield return Frames(30);
                float normal = sound1.pitch;
                Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
                yield return Listen(1);
                Check($"{prefab} in Kein Tempolimit at {kmh} km/h: the engine revs to the redline and back", highest > 2.99f && lowest > normal - .001f && Mathf.Abs(sound1.pitch - normal) < .001f && Mathf.Abs(without - seconds - .2f) < .08f, $"{normal:F2}, {Heard()}");
            }
            yield return Drive(false);
            Spawn("fuel can", pc.transform.position.x, pc.transform.position.y, false);
            yield return Listen(.5f);
            Check("a fuel can does not change the revs", without == 0, Heard());
            // the old copy of the sound must be silent before its clip starts again, otherwise it clicks
            Time.captureFramerate = 0; // the position in the clip follows the real time
            yield return R(.4f);
            var fading = F<AudioSource>(engine, "activeAudioSource");
            fading.time = fading.clip.length - .78f;
            Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false);
            float remaining = 1, atRestart = -1;
            for (float t = 0; t < 1 && atRestart < 0; t += Time.deltaTime)
            {
                float place = fading.time;
                yield return null;
                if (fading.time < place)
                    atRestart = remaining;
                remaining = fading.volume;
            }
            Time.captureFramerate = 60;
            Check("revs at the redline do not cut off the crossfade", fading != F<AudioSource>(engine, "activeAudioSource") && atRestart >= 0 && atRestart < .1f, $"volume {atRestart:F2} at the restart of the clip");
            yield return Drive(false);
            Spawn("obstacle 1", pc.transform.position.x, pc.transform.position.y, false);
            yield return R(.15f);
            g.EndGame();
            yield return R(.6f);
            Check("the end of the run during a hit silences the engine", !sound1.isPlaying && !sound2.isPlaying, $"{sound1.volume} {sound2.volume}");
            // --- skid marks
            SkidMarks skid = null;
            List<Vector3> marks = null; // four corners per row, left and right wheel take turns
            Transform road = null;
            IEnumerator Ready(GameMode mode, bool brake)
            {
                if (mode == GameMode.Classic)
                    yield return Drive(brake);
                else
                {
                    S(g, "mode", mode);
                    yield return Fresh(false, false);
                }
                skid = FindFirstObjectByType<SkidMarks>();
                marks = F<List<Vector3>>(skid, "vertices");
                road = FindFirstObjectByType<MapScrolling>().transform;
                yield return Frames(30);
            }
            void HitNow(string prefab) => Spawn(prefab, pc.transform.position.x, pc.transform.position.y, false);
            float[] Way() => marks.Where((_, i) => i % 8 == 0).Select(corner => corner.x).ToArray(); // of the left wheel, the oldest row first
            float Span(float[] way) => way.Length == 0 ? 0 : way.Max() - way.Min();
            int Turns(float[] way) // how often it changes between left and right
            {
                int turns = 0, side = 0;
                float middle = (way.Max() + way.Min()) / 2;
                foreach (float x in way)
                {
                    int now = x > middle + .1f ? 1 : x < middle - .1f ? -1 : side;
                    if (side != 0 && now != side)
                        turns++;
                    side = now;
                }
                return turns;
            }
            float OffGrid() // distance to the pixels of the road, in pixels
            {
                float rows = (marks[0].y + skid.transform.position.y - road.position.y) / .04f;
                return Mathf.Abs(rows - Mathf.Round(rows));
            }
            float startedAt = 0; // of the marks on the road, compared with the rear axle in the frame of the collision
            int early = 0;
            IEnumerator Collide(string prefab)
            {
                int health = F<int>(pc, "health");
                HitNow(prefab);
                while (F<int>(pc, "health") == health)
                    yield return null;
                yield return null;
                early = marks.Count;
                float axle = pc.transform.parent.position.y - 1.3f - skid.transform.position.y;
                yield return Frames(3);
                startedAt = marks.Count == 0 ? 99 : marks[0].y - axle;
            }
            var lengths = new List<float>();
            foreach (string prefab in new[] { "obstacle 2", "obstacle 3", "obstacle 1" })
                foreach (bool brake in new[] { false, true })
                {
                    yield return Ready(GameMode.Classic, brake);
                    yield return Collide(prefab);
                    Check($"{prefab} on the {(brake ? "brake" : "gas")}: the skid marks start at the collision", early == 0 && Mathf.Abs(startedAt) < .05f, $"{early} before, {startedAt:F3} units off");
                    yield return Frames(60);
                    var way = Way();
                    if (!brake)
                        lengths.Add(way.Length * .04f);
                    Check($"{prefab} on the {(brake ? "brake: straight" : "gas: slalom")} skid marks", way.Length > 80 && (brake ? Span(way) < .001f : Mathf.Abs(Span(way) - .4f) < .05f && Turns(way) >= 2), $"{way.Length} rows, {Span(way):F2} wide, {(way.Length == 0 ? 0 : Turns(way))} turns");
                }
            Check("the skid marks get longer with the animation: cone, branch, pothole", lengths[0] < lengths[1] && lengths[1] < lengths[2], string.Join(" ", lengths.Select(l => l.ToString("F1"))));
            foreach (var (mode, brake) in new[] { (GameMode.Classic, true), (GameMode.Classic, false), (GameMode.KeinTempolimit, false) })
                foreach (int direction in new[] { -1, 1 })
                    foreach (int frames in new[] { 3, 10 }) // the lane change takes 12
                    {
                        yield return Ready(mode, brake);
                        Call(pc, "Move", direction);
                        yield return Frames(frames);
                        HitNow("obstacle 2");
                        yield return Frames(50);
                        var way = Way();
                        float bend = way.Length == 0 ? 0 : (way.Skip(way.Length / 2).Average() - way.Take(10).Average()) * direction;
                        Check($"{mode}, hit in frame {frames} of a lane change to the {(direction < 0 ? "left" : "right")}, {(brake ? "brake" : "gas")}: the marks come from the old lane", bend > .5f && bend < g.GetLaneWidth() + .6f, $"{bend:F2} units");
                    }
            yield return Ready(GameMode.KeinTempolimit, false);
            HitNow("fuel can");
            yield return Frames(20);
            Check("a fuel can leaves no skid marks", marks.Count == 0, marks.Count);
            HitNow("obstacle 2");
            yield return Frames(40);
            int firstMarks = marks.Count;
            Vector3 mark = marks[0] + skid.transform.position;
            float roadBefore = road.position.y, offGrid = OffGrid();
            yield return Frames(20);
            float moved = mark.y - marks[0].y - skid.transform.position.y;
            Check("the skid marks lie on the road and in its pixels", offGrid < .02f && OffGrid() < .02f && moved > 4 && Mathf.Abs(Mathf.DeltaAngle(moved / 32 * 360, (roadBefore - road.position.y) / 32 * 360)) < .02f && marks.Count == firstMarks, $"{moved:F3} units, road {roadBefore - road.position.y:F3}, {offGrid:F3} {OffGrid():F3} pixels off");
            HitNow("obstacle 2");
            yield return Frames(40);
            Check("marks that are still visible stay after the next hit", marks.Count > firstMarks * 3 / 2, $"{firstMarks} -> {marks.Count}");
            yield return Frames(180);
            HitNow("obstacle 2");
            yield return Frames(40);
            Check("marks that are off the screen are removed", Mathf.Abs(marks.Count - firstMarks) < 80 && OffGrid() < .02f, $"{firstMarks} -> {marks.Count}, {OffGrid():F3} pixels off");
            yield return Ready(GameMode.KeinTempolimit, false);
            HitNow("obstacle 1");
            yield return Frames(8);
            S(pc, "fuel", 0);
            yield return Frames(3);
            int atEnd = marks.Count;
            yield return Frames(60);
            Check("without fuel the skid marks end with the car", !g.IsRunning() && atEnd > 0 && marks.Count == atEnd, $"{atEnd} -> {marks.Count}");
            foreach (var (mode, brake, steer) in new[] { (GameMode.Vollgas, false, 0), (GameMode.Vollgas, false, 1), (GameMode.Classic, true, 0) })
            {
                yield return Ready(mode, brake);
                S(pc, "health", 10);
                if (steer != 0)
                {
                    Call(pc, "Move", steer);
                    yield return Frames(6);
                }
                var other = Spawn("obstacle 3", 5, 9, true);
                int kmh = g.GetKmh();
                var car = pc.transform.parent;
                float carX = car.position.x, target = steer * g.GetLaneWidth();
                yield return Collide("obstacle 1");
                float roadY = road.position.y, otherY = other.transform.position.y, expected = g.GetSpeed() * GlobalSettings.skidDuration / 2;
                yield return Frames(45);
                var way = Way();
                float skidY = skid.transform.position.y, end = marks.Count == 0 ? 0 : marks[^2].y + skidY, left = roadY - road.position.y, stoppedAt = car.position.x;
                int count = marks.Count;
                Check($"{mode}, {(brake ? "brake" : "gas")}{(steer != 0 ? ", lane change" : "")}: the wreck skids on from the collision", !g.IsRunning() && early == 0 && Mathf.Abs(startedAt) < .05f && left > expected * .5f && left < expected && Mathf.Abs(left - (otherY - other.transform.position.y)) < .001f && Mathf.Abs(way.Length * .04f - expected) < .4f, $"{way.Length * .04f:F2} of {expected:F2} units, {startedAt:F3} off");
                Check($"{mode}, {(brake ? "brake" : "gas")}{(steer != 0 ? ", lane change" : "")}: it only drifts towards the new lane", steer == 0 ? stoppedAt == carX : stoppedAt > carX + .5f && stoppedAt <= target + .001f, $"{carX:F2} -> {stoppedAt:F2} of {target:F2}");
                yield return Frames(40);
                string shape = brake ? "straight" : steer != 0 ? "bent" : "slalom";
                float bend = way.Length == 0 ? 0 : way.Last() - way.First();
                bool fits = brake ? Span(way) < .001f : steer != 0 ? bend > .5f : Turns(way) >= 2 && Span(way) < .45f;
                Check($"{mode}: the last hit leaves {shape} marks behind the car and they stay", fits && Mathf.Abs(end - (car.position.y - 1.3f)) < .1f && marks.Count == count && skid.transform.position.y == skidY && car.position.x == stoppedAt && g.GetKmh() == kmh, $"{way.Length} rows up to {end:F2}, {Span(way):F2} wide");
            }
            yield return Ready(GameMode.Vollgas, false);
            Check("the next run starts without skid marks", marks.Count == 0 && skid.GetComponent<MeshFilter>().sharedMesh.bounds.size == Vector3.zero, marks.Count);
            Check("the shader of the skid marks is loaded before the first hit", skid.GetComponent<MeshFilter>().sharedMesh.vertexCount == 3 && skid.GetComponent<MeshRenderer>().isVisible);
            S(g, "mode", GameMode.Classic);
            // --- spawning and score
            PlayModeWindow.SetCustomRenderingResolution(540, 960, "probe");
            yield return Frames(3);
            yield return Fresh(true, true);
            var seen = new HashSet<ObstacleController>();
            float worst = 0;
            int waves = 0;
            for (int i = 0; i < 480; i++)
            {
                foreach (var o in FindObjectsByType<ObstacleController>(FindObjectsSortMode.None))
                    if (seen.Add(o))
                    {
                        waves++;
                        worst = Mathf.Max(worst, Camera.main.orthographicSize - o.GetComponent<SpriteRenderer>().bounds.min.y);
                    }
                yield return null;
            }
            Check("obstacles enter from outside the screen", worst < .3f, $"visible on first frame: {worst:F2} units, {seen.Count} objects");
            var score = FindFirstObjectByType<ScoreUIController>();
            var dg = score.GetComponentsInChildren<Image>();
            Check("score digits scale with the screen", dg.Length > 0 && dg.All(d => Mathf.Abs(d.transform.localScale.x - 1) < .001f), $"screen {Screen.width}x{Screen.height} digit scale {(dg.Length > 0 ? dg[0].transform.localScale.x : 0):F2}");
            {
                var u = FindFirstObjectByType<UIController>();
                int pts = int.Parse(F<TMPro.TextMeshProUGUI>(u, "scoreText").text);
                Check("score counts one per passed wave", pts >= 5 && pts <= 7, $"{pts} points in 8 s");
            }
            PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "probe");
            yield return Frames(6);
            {
                var u = FindFirstObjectByType<UIController>();
                var c = F<GameObject>(u, "cluster").GetComponent<RectTransform>();
                float want = -((RectTransform) u.transform).rect.height / 2 + 270;
                Check("game follows a window resize", Mathf.Abs(c.anchoredPosition.y - want) < 1 && Mathf.Abs(Camera.main.orthographicSize - 18.75f) < .01f, $"screen {Screen.width}x{Screen.height} cluster y={c.anchoredPosition.y} want {want}, camera {Camera.main.orthographicSize} want 18.75");
            }
            Time.captureFramerate = 0;
            foreach (var d in new InputDevice[] { pad, kb, ts })
                InputSystem.RemoveDevice(d);
        }
        g.EndGame();
        yield return R(.2f); // ProbeStart starts a second play session, see the beginning of this method
        SessionState.SetInt("probe", 2);
        EditorApplication.isPlaying = false;
    }

    // How much the level around one frequency changes while the clip loops, in dB
    static float Swing(AudioClip clip, float hz, float q)
    {
        var data = new float[clip.samples * clip.channels];
        clip.GetData(data, 0);
        int start = (int) (.0569f * clip.frequency), length = clip.samples - start, window = (int) (.0563f * clip.frequency);
        double angle = 2 * System.Math.PI * hz / clip.frequency, alpha = System.Math.Sin(angle) / (2 * q);
        double b = alpha / (1 + alpha), a1 = -2 * System.Math.Cos(angle) / (1 + alpha), a2 = (1 - alpha) / (1 + alpha);
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0, sum = 0, lowest = double.MaxValue, highest = 0;
        var power = new double[3 * length]; // the filter settles during the first round
        for (int i = 0; i < power.Length; i++)
        {
            double x = 0;
            for (int c = 0; c < clip.channels; c++)
                x += data[(start + i % length) * clip.channels + c];
            double y = b * (x - x2) - a1 * y1 - a2 * y2;
            (x2, x1, y2, y1) = (x1, x, y1, y);
            power[i] = y * y;
            sum += power[i] - (i < window ? 0 : power[i - window]);
            if (i < 2 * length)
                continue;
            lowest = System.Math.Min(lowest, sum);
            highest = System.Math.Max(highest, sum);
        }
        return (float) (10 * System.Math.Log10(highest / lowest));
    }
}
#endif
