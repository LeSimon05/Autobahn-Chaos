using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField] private GameObject canvas;
    private UIController canvasUI;

    [SerializeField]
    private int lane;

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
                global.startGame();

            return;
        }

        if(Input.GetKeyDown(KeyCode.LeftArrow))
            move(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow))
            move(1);

        time += Time.deltaTime;
        if (time > 0.25f)
        {
            time = 0;
            fuel -= 1;
            canvasUI.UpdateFuel(fuel);
            print("Fuel: " + fuel);
        }

        if (fuel <= 0)
            global.endGame();
    }

    void move(int direction) {
        if (lane + direction >= -1 && lane + direction <= 2) {
            lane += direction;
            transform.position = new Vector2(lane * global.GetLaneWidth(), transform.position.y);
        }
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
        print("Health: " + health);

        if (health <= 0)
            global.endGame();
    }
}
