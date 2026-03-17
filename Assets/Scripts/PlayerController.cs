using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private int lane;

    private Transform transform;
    private Vector2 position;
    private Rigidbody2D rb;

    void Start()
    {
        transform = GetComponent<Transform>();
        position = transform.position;
        rb = GetComponent<Rigidbody2D>();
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
            transform.position = new Vector2(lane * 3.25f, transform.position.y);
        }
    }
}
