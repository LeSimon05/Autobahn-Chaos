using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField]
    private int lane;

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
}
