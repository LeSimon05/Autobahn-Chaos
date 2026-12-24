using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Opens the scene of the wanted test part and starts play mode. Called by run.py.
public static class ProbeStart
{
    public static void Run()
    {
        // The tests delete all PlayerPrefs, which would be the real volumes and the best score
        if (!Application.productName.Contains("CloneTest"))
        {
            Console.WriteLine("PROBE BUG not a copy of the project, nothing was started");
            EditorApplication.Exit(5);
            return;
        }

        PlayerPrefs.DeleteAll();
        SessionState.SetInt("probe", 1);
        bool startsInMenu = "ABSM".Contains(Environment.GetEnvironmentVariable("PROBE_PART"));
        Enter(startsInMenu ? "MainMenu" : "GameScene");
    }

    private static void Enter(string scene)
    {
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "probe");
        EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
        EditorApplication.isPlaying = true;
    }

    // BugFixProbe leaves play mode and needs a second play session
    [InitializeOnLoadMethod]
    private static void WaitForSecondSession()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetInt("probe", 0) == 2)
                EditorApplication.delayCall += () => Enter("GameScene");
        };
    }
}
