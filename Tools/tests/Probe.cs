#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// Shared helpers of the play mode tests. Only for a copy of the project, see run.py.
// Every check prints one line: "PROBE ok" or "PROBE BUG". The test ends with "PROBE done".
public abstract class Probe : MonoBehaviour
{
    protected const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    private static int errors, fails;

    protected static string Part => Environment.GetEnvironmentVariable("PROBE_PART");

    // starts the test if it contains the wanted part
    protected static void Launch<T>(string parts) where T : Probe
    {
        if (string.IsNullOrEmpty(Part) || !parts.Contains(Part))
            return;

        AudioListener.volume = 0;
        Application.logMessageReceived += (message, stack, type) =>
        {
            // connection.state_change: the AI Assistant package, when two Editors run at the same time
            if (type == LogType.Log || type == LogType.Warning || message.Contains("connection.state_change"))
                return;
            // the Editor's own errors, for example of its search index in a fresh copy
            if (stack.Contains("UnityEditor.") && !stack.Contains("Assets/"))
                return;

            errors++;
            Console.WriteLine("PROBE LOGGED " + message.Replace("\n", " ") + " " + stack.Split('\n').FirstOrDefault());
            if (type == LogType.Exception) // the test does not go on after an exception
                EditorApplication.delayCall += () => EditorApplication.Exit(4);
        };
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        GameObject probe = new GameObject(typeof(T).Name);
        DontDestroyOnLoad(probe);
        probe.AddComponent<T>();
    }

    // The mouse and keyboard of the computer would disturb the test
    protected static void RemoveRealDevices()
    {
        foreach (InputDevice device in InputSystem.devices.ToArray())
            InputSystem.RemoveDevice(device);
        InputSystem.onDeviceChange += (device, change) =>
        {
            if (change == InputDeviceChange.Added && device.native)
                Console.WriteLine("PROBE BUG a real input device came back: " + device.name);
        };
    }

    protected static void Check(string name, bool ok, object info = null)
    {
        if (!ok)
            fails++;
        Console.WriteLine($"PROBE {(ok ? "ok  " : "BUG ")} {name}  [{info}]");
    }

    // reads, writes and calls private members
    protected static T F<T>(object o, string name)
    {
        return (T) Field(o, name).GetValue(o);
    }

    protected static void S(object o, string name, object value)
    {
        Field(o, name).SetValue(o, value);
    }

    protected static object Call(object o, string name, params object[] arguments)
    {
        return o.GetType().GetMethod(name, P).Invoke(o, arguments);
    }

    private static FieldInfo Field(object o, string name)
    {
        return o.GetType().GetField(name, P) ?? throw new MissingFieldException(o.GetType().Name, name);
    }

    // waits some frames without the limit of the screen's refresh rate
    protected static IEnumerator Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return null;
        }
    }

    protected static void SaveScreenshot(Texture2D image, string name)
    {
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Environment.GetEnvironmentVariable("PROBE_OUT"), name + ".png"), image.EncodeToPNG());
    }

    protected static void Done()
    {
        PlayerPrefs.DeleteAll();
        Console.WriteLine($"PROBE done bugs={fails} errors={errors}");
        EditorApplication.Exit(0);
    }
}
#endif
