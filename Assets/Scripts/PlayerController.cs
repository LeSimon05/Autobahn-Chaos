using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField]
    private int lane;

    private Transform transform;
    private Vector2 position;

    void Start()
    {
        transform = GetComponent<Transform>();
        position = transform.position;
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
            position = new Vector2(lane * global.GetLaneWidth(), position.y);
        }
    }
}
