using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(fileName = "GlobalSettings", menuName = "ScriptableObjects/GlobalSettings", order = 1)]
public class GlobalSettings : ScriptableObject
{
    [SerializeField]
    private float speed = 5f;

    private float laneWidth = 3.25f;

    private bool running = true;

    private int playerYPosition = -2;

    public float GetSpeed()
    {
        return speed;
    }

    public float GetLaneWidth()
    {
        return laneWidth;
    }
    public bool IsRunning()
    {
        return running;
    }

    public void startGame()
    {
        running = true;
        SceneManager.LoadScene("GameScene");
    }

    public void endGame()
    {
        Debug.Log("Game Over!");
        running = false;
    }
    
    public int GetPlayerYPosition()
    {
        return playerYPosition;
    }
}
