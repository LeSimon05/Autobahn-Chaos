using UnityEngine;

public class ObstacleController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    private float speed;

    void Start()
    {
        speed = global.GetSpeed();
    }

    void LateUpdate()
    {
        if (!global.IsRunning())
            return;

        transform.Translate(Vector2.down * speed * Time.deltaTime);
        
        Vector2 cameraBounds = Camera.main.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));
        if (transform.position.y < -cameraBounds.y * 2)
            Destroy(gameObject);
    }
}
