using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "GlobalSettings", menuName = "ScriptableObjects/GlobalSettings", order = 1)]
public class GlobalSettings : ScriptableObject
{
    [SerializeField]
    private float speed = 5f;
    private float mapWidth = 16.875f;
    private float laneWidth = 3.25f;
    private bool running = true;
    private int playerYPosition = -2;
    private AudioController backgroundMusic;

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
}
