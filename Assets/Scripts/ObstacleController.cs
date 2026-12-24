using UnityEngine;

public class ObstacleController : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    void LateUpdate()
    {
        if (!global.IsRunning())
            return;

        transform.Translate(Vector2.down * global.GetSpeed() * Time.deltaTime);
        
        Vector2 cameraBounds = Camera.main.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));
        if (transform.position.y < -cameraBounds.y * 2)
            Destroy(gameObject);
    }
}
