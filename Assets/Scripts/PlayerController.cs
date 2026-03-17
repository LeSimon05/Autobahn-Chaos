using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField]
    private int lane;

    private int health = 100;
    
    private Transform transform;

    void Start()
    {
        transform = GetComponent<Transform>();
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.LeftArrow))
            move(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow))
            move(1);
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
        }

        print("Health: " + health);
    }
}
