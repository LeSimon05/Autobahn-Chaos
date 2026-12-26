using UnityEngine;
using UnityEngine.SceneManagement;

// Keep the order: the saved setting and the keys of the best scores depend on it
public enum GameMode
{
    Classic,
    [InspectorName("Kein Tempolimit")] KeinTempolimit,
    Vollgas
}

[CreateAssetMenu(fileName = "GlobalSettings", menuName = "ScriptableObjects/GlobalSettings", order = 1)]
public class GlobalSettings : ScriptableObject
{
    [SerializeField]
    private float speed = 5f;
    [SerializeField, Tooltip("Selected until the player taps the sign in the menu.\nClassic: constant speed\nKein Tempolimit: every passed wave makes the car 1 km/h faster\nVollgas: the same with a faster start, but the first hit ends the run")]
    private GameMode mode = GameMode.Classic;
    [System.NonSerialized] private GameMode? chosenMode; // separate, otherwise the Editor would keep the choice in the asset
    private const int normalKmh = 130; // what the normal speed stands for
    private const int vollgasStartKmh = 150;
    private const int singleLaneChangeKmh = 150; // from here on two lane changes between two waves would be too much
    [System.NonSerialized] private int kmh = normalKmh;
    private float mapWidth = 16.875f;
    private float laneWidth = 3.25f;
    [System.NonSerialized] private bool running = true; // otherwise the Editor keeps a game over for the next play session
    public const float skidDuration = 0.5f; // how long the car still moves after the last hit
    [System.NonSerialized] private float skidEnd;
    private int playerYPosition = -2;
    private AudioController backgroundMusic;
    private float musicVolume = 1f;
    private float carVolume = 1f;
    private static readonly string[] bestScoreKeys = { "BestScore", "BestKmh", "BestKmhVollgas" }; // one per mode
    private int[] bestScores = { 0, normalKmh, vollgasStartKmh };

    private void OnEnable()
    {
        if (!CanSave())
            return;

        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        carVolume = PlayerPrefs.GetFloat("CarVolume", 1f);
        for (int i = 0; i < bestScoreKeys.Length; i++)
            bestScores[i] = PlayerPrefs.GetInt(bestScoreKeys[i], GetStartScore((GameMode) i));
    }

    public float GetSpeed()
    {
        return speed * GetSpeedFactor();
    }

    // 1 at normal speed. Whatever depends on the driven distance instead of the time is multiplied by it.
    public float GetSpeedFactor()
    {
        return kmh / (float) normalKmh;
    }

    // Everything that lies on the road moves with this speed. It falls to 0 after the last hit.
    public float GetRoadSpeed()
    {
        return running ? GetSpeed() : GetSpeed() * Mathf.Clamp01((skidEnd - Time.time) / skidDuration);
    }

    public int GetKmh()
    {
        return kmh;
    }

    public GameMode GetMode()
    {
        return chosenMode ?? mode;
    }

    public void SelectNextMode()
    {
        chosenMode = (GameMode) (((int) GetMode() + 1) % bestScoreKeys.Length);
    }

    // for a new run, also if GameScene is started directly
    public void ResetSpeed()
    {
        kmh = GetStartKmh(GetMode());
    }

    public void CountPassedWave()
    {
        if (HasNoSpeedLimit())
            kmh++;
    }

    public bool HasNoSpeedLimit()
    {
        return GetMode() != GameMode.Classic;
    }

    public bool EndsWithFirstHit()
    {
        return GetMode() == GameMode.Vollgas;
    }

    public bool AllowsDoubleLaneChange()
    {
        return kmh < singleLaneChangeKmh;
    }

    // without a speed limit the score is the speed in km/h
    public int GetStartScore()
    {
        return GetStartScore(GetMode());
    }

    private static int GetStartScore(GameMode mode)
    {
        return mode == GameMode.Classic ? 0 : GetStartKmh(mode);
    }

    private static int GetStartKmh(GameMode mode)
    {
        return mode == GameMode.Vollgas ? vollgasStartKmh : normalKmh;
    }

    public float GetMapWidth()
    {
        return mapWidth;
    }

    public float GetLaneWidth()
    {
        return laneWidth;
    }
    public bool IsRunning()
    {
        return running;
    }

    public void StartGame()
    {
        running = true;
        SceneManager.LoadScene("GameScene");
    }

    public void OpenMenu()
    {
        kmh = normalKmh; // the road in the menu uses the speed as well
        SceneManager.LoadScene("MainMenu");
    }

    // a crashed car skids a bit further, without fuel it stops at once
    public void EndGame(bool crashed = false)
    {
        Debug.Log("Game Over!");
        running = false;
        skidEnd = crashed ? Time.time + skidDuration : 0f;
    }
    
    public int GetPlayerYPosition()
    {
        return playerYPosition;
    }

    public void SetBackgroundMusic(AudioController music)
    {
        backgroundMusic = music;
    }

    public AudioController GetBackgroundMusic()
    {
        return backgroundMusic;
    }

    public float GetMusicVolume()
    {
        return musicVolume;
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
    }

    public float GetCarVolume()
    {
        return carVolume;
    }

    public void SetCarVolume(float volume)
    {
        carVolume = volume;
    }

    public int GetBestScore()
    {
        return bestScores[(int) GetMode()];
    }

    // returns whether the score is a new best score
    public bool SubmitScore(int score)
    {
        if (score <= GetBestScore())
            return false;

        bestScores[(int) GetMode()] = score;
        if (CanSave())
        {
            PlayerPrefs.SetInt(bestScoreKeys[(int) GetMode()], score);
            PlayerPrefs.Save();
        }
        return true;
    }

    public void SaveVolumes()
    {
        if (!CanSave())
            return;

        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("CarVolume", carVolume);
        PlayerPrefs.Save();
    }

    // The web build must not store anything on the visitor's device (PlayerPrefs uses IndexedDB there)
    private bool CanSave()
    {
        return Application.platform != RuntimePlatform.WebGLPlayer;
    }
}
