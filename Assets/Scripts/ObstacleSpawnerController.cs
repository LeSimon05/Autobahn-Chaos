using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawnerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField]
    private List<GameObject> obstacles;
    [SerializeField]
    private GameObject fuelCanPrefab;

    [SerializeField]
    private float spawnTime = 1.0f;
    private int currentObstacleLane;
    private int wavesSinceLastFuelCan;
    private int waveForFuelCan;


    void Start()
    {
        waveForFuelCan = Random.Range(3, 12);
        global.startGame();
        StartCoroutine(ObstacleWave());
    }

    GameObject SelectRandomObstacle()
    {
        int randomIndex = (int) Random.Range(0, obstacles.Count);
        return obstacles[randomIndex];
    }

    void SpawnObstacle(GameObject obstaclePrefab)
    {
        GameObject obstacle = Instantiate(obstaclePrefab) as GameObject;

        int lane = currentObstacleLane;
        while (lane == currentObstacleLane)
             lane = (int) Random.Range(-1, 2);

        Vector2 cameraBounds = Camera.main.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));
        currentObstacleLane = lane;

        obstacle.transform.position = new Vector2(lane * global.GetLaneWidth(), cameraBounds.y);
    }

    void spawnFuelCan() 
    {
        wavesSinceLastFuelCan = 0;
        waveForFuelCan = Random.Range(3, 12);
        SpawnObstacle(fuelCanPrefab);
    }

    private IEnumerator ObstacleWave()
    {
        while(true)
        {
            if (!global.IsRunning())
                break;

            yield return new WaitForSeconds(spawnTime);

            wavesSinceLastFuelCan++;
            SpawnObstacle(SelectRandomObstacle());
            if (wavesSinceLastFuelCan == waveForFuelCan)
                spawnFuelCan();
            else
                SpawnObstacle(SelectRandomObstacle());
        }
    }
}
