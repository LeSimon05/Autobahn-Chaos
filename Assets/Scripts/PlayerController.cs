using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField] private GameObject canvas;
    private UIController canvasUI;

    [SerializeField]
    private int lane;

    private bool drivingOnEmergencyLane = false;
    private int health = 100;
    private int fuel = 100;
    private float time;

    private Transform transform;

    void Start()
    {
        transform = GetComponent<Transform>();
        canvasUI = canvas.GetComponent<UIController>();
        canvasUI.UpdateHealth(health);
        canvasUI.UpdateFuel(fuel);
    }

    void Update()
    {
        if (!global.IsRunning())
        {
            if(Input.GetKeyDown(KeyCode.Space))
                global.StartGame();

            return;
        }

        if(Input.GetKeyDown(KeyCode.LeftArrow))
            Move(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow))
            Move(1);

        float fuelTime;
        if (drivingOnEmergencyLane)
            fuelTime = 0.03125f;
        else
            fuelTime = 0.25f;

        time += Time.deltaTime;
        if (time > fuelTime)
        {
            time = 0;
            fuel -= 1;
            canvasUI.UpdateFuel(fuel);
        }

        if (fuel <= 0)
            global.EndGame();
    }

    void Move(int direction) {
        if (lane + direction >= -1 && lane + direction <= 2) {
            lane += direction;
            transform.position = new Vector2(lane * global.GetLaneWidth(), transform.position.y);
        }
        if (lane == 2) 
            drivingOnEmergencyLane = true;
        else
            drivingOnEmergencyLane = false;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        switch (collision.gameObject.tag)
        {
            case "Tier 1 Obstacle":
                health-=50;
                break;
            case "Tier 2 Obstacle":
                health-=20;
                break;
            case "Tier 3 Obstacle":
                health-=10;
                break;
            case "Fuel Can":
                fuel = 100;
                Destroy(collision.gameObject);
                break;
        }

        canvasUI.UpdateHealth(health);

        if (health <= 0)
            global.EndGame();
    }
}
