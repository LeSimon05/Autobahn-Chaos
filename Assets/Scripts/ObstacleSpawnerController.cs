using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawnerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField] private GameObject canvas;
    private UIController canvasUI;

    [SerializeField]
    private List<GameObject> obstacles;
    [SerializeField]
    private GameObject fuelCanPrefab;

    [SerializeField]
    private float spawnTime = 1.0f;
    private int currentObstacleLane;
    private int wavesSinceLastFuelCan;
    private int waveForFuelCan;

    private Queue<GameObject> obstaclesPerWave;

    void Start()
    {
        obstaclesPerWave = new Queue<GameObject>();
        canvasUI = canvas.GetComponent<UIController>();
        waveForFuelCan = Random.Range(3, 12);
        StartCoroutine(ObstacleWave());
    }

    private void Update()
    {
        if (!global.IsRunning() || obstaclesPerWave.Count == 0)
            return;

        GameObject nextObstacle = obstaclesPerWave.Peek();
        // null: already destroyed below the screen, so it was passed as well
        if (nextObstacle == null || nextObstacle.transform.position.y < global.GetPlayerYPosition())
        {
            obstaclesPerWave.Dequeue();
            canvasUI.IncreaseScore();
        }
    }

    GameObject SelectRandomObstacle()
    {
        int randomIndex = (int) Random.Range(0, obstacles.Count);
        return obstacles[randomIndex];
    }

    GameObject SpawnObstacle(GameObject obstaclePrefab)
    {
        GameObject obstacle = Instantiate(obstaclePrefab) as GameObject;

        int lane = currentObstacleLane;
        while (lane == currentObstacleLane)
             lane = (int) Random.Range(-1, 2);

        Vector2 cameraBounds = Camera.main.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));
        currentObstacleLane = lane;

        // completely above the screen, otherwise its lower half would pop up in view
        float halfHeight = obstacle.GetComponent<SpriteRenderer>().bounds.extents.y;
        obstacle.transform.position = new Vector2(lane * global.GetLaneWidth(), cameraBounds.y + halfHeight);
        return obstacle;
    }

    void SpawnFuelCan() 
    {
        wavesSinceLastFuelCan = 0;
        waveForFuelCan = Random.Range(3, 12);
        SpawnObstacle(fuelCanPrefab);
    }

    private IEnumerator ObstacleWave()
    {
        while(true)
        {
            yield return new WaitForSeconds(spawnTime);

            if (!global.IsRunning())
                continue;

            wavesSinceLastFuelCan++;
            obstaclesPerWave.Enqueue(SpawnObstacle(SelectRandomObstacle()));
            if (wavesSinceLastFuelCan == waveForFuelCan)
                SpawnFuelCan();
            else
                SpawnObstacle(SelectRandomObstacle());
        }
    }
}
