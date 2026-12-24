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
    private float spawnTime = 1.0f; // at normal speed
    private int currentObstacleLane;
    private int wavesSinceLastFuelCan;
    private int waveForFuelCan;
    private List<int> openLanes = new List<int>(); // without an obstacle in the last wave, empty before the first one

    private Queue<GameObject> obstaclesPerWave;

    void Start()
    {
        global.ResetSpeed();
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
            global.CountPassedWave();
        }
    }

    GameObject SelectRandomObstacle()
    {
        int randomIndex = (int) Random.Range(0, obstacles.Count);
        return obstacles[randomIndex];
    }

    int SelectRandomLane(int except)
    {
        int lane = except;
        while (lane == except)
             lane = (int) Random.Range(-1, 2);
        return lane;
    }

    // whether every open lane of the last wave is at most one lane change away from an open lane of the next one
    bool NeedsNoDoubleLaneChange(List<int> nextOpenLanes)
    {
        return openLanes.TrueForAll(from => nextOpenLanes.Exists(to => Mathf.Abs(to - from) <= 1));
    }

    GameObject SpawnObstacle(GameObject obstaclePrefab, int lane)
    {
        GameObject obstacle = Instantiate(obstaclePrefab) as GameObject;
        Vector2 cameraBounds = Camera.main.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));

        // completely above the screen, otherwise its lower half would pop up in view
        float halfHeight = obstacle.GetComponent<SpriteRenderer>().bounds.extents.y;
        obstacle.transform.position = new Vector2(lane * global.GetLaneWidth(), cameraBounds.y + halfHeight);
        return obstacle;
    }

    void SpawnFuelCan(int lane)
    {
        wavesSinceLastFuelCan = 0;
        waveForFuelCan = Random.Range(3, 12);
        SpawnObstacle(fuelCanPrefab, lane);
    }

    void SpawnWave()
    {
        wavesSinceLastFuelCan++;
        bool hasFuelCan = wavesSinceLastFuelCan == waveForFuelCan;

        int firstLane, secondLane;
        List<int> nextOpenLanes;
        do
        {
            firstLane = SelectRandomLane(currentObstacleLane);
            secondLane = SelectRandomLane(firstLane);
            nextOpenLanes = new List<int> { -1, 0, 1 };
            nextOpenLanes.Remove(firstLane);
            if (!hasFuelCan)
                nextOpenLanes.Remove(secondLane);
        }
        while (!global.AllowsDoubleLaneChange() && !NeedsNoDoubleLaneChange(nextOpenLanes));

        currentObstacleLane = secondLane;
        openLanes = nextOpenLanes;

        obstaclesPerWave.Enqueue(SpawnObstacle(SelectRandomObstacle(), firstLane));
        if (hasFuelCan)
            SpawnFuelCan(secondLane);
        else
            SpawnObstacle(SelectRandomObstacle(), secondLane);
    }

    private IEnumerator ObstacleWave()
    {
        float timeUntilWave = spawnTime;
        while(true)
        {
            yield return null;

            // runs faster at a higher speed, so the distance between the waves stays the same
            timeUntilWave -= Time.deltaTime * global.GetSpeedFactor();
            if (timeUntilWave > 0f || !global.IsRunning())
                continue;

            timeUntilWave += spawnTime;
            SpawnWave();
        }
    }
}
