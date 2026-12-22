using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "GlobalSettings", menuName = "ScriptableObjects/GlobalSettings", order = 1)]
public class GlobalSettings : ScriptableObject
{
    [SerializeField]
    private float speed = 5f;
    private float mapWidth = 16.875f;
    private float laneWidth = 3.25f;
    [System.NonSerialized] private bool running = true; // otherwise the Editor keeps a game over for the next play session
    private int playerYPosition = -2;
    private AudioController backgroundMusic;
    private float musicVolume = 1f;
    private float carVolume = 1f;

    private void OnEnable()
    {
        if (!CanSaveVolumes())
            return;

        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        carVolume = PlayerPrefs.GetFloat("CarVolume", 1f);
    }

    public float GetSpeed()
    {
        return speed;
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

    public void EndGame()
    {
        Debug.Log("Game Over!");
        running = false;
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

    public void SaveVolumes()
    {
        if (!CanSaveVolumes())
            return;

        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("CarVolume", carVolume);
        PlayerPrefs.Save();
    }

    // The web build must not store anything on the visitor's device (PlayerPrefs uses IndexedDB there)
    private bool CanSaveVolumes()
    {
        return Application.platform != RuntimePlatform.WebGLPlayer;
    }
}
