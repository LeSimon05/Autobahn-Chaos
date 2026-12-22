using System.Collections;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    private Camera cameraComponent;
    private Vector2Int screenSize;

    void Start()
    {
        cameraComponent = GetComponent<Camera>();
        SetOrthographicSizeToFitWidth(global.GetMapWidth());
    }

    void Update()
    {
        // e.g. a phone browser that is rotated or shows its address bar
        if (screenSize.x != Screen.width || screenSize.y != Screen.height)
            SetOrthographicSizeToFitWidth(global.GetMapWidth());
    }

    public void Shake(float duration, float strength)
    {
        StartCoroutine(ShakeVertically(duration, strength));
    }

    // only up and down: the road is exactly as wide as the screen, so its edge would show otherwise
    private IEnumerator ShakeVertically(float duration, float strength)
    {
        Vector3 position = transform.position;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float fade = 1f - elapsed / duration;
            transform.position = position + Vector3.up * (Mathf.Cos(elapsed * 90f) * strength * fade);
            yield return null;
        }
        transform.position = position;
    }

    public void SetOrthographicSizeToFitWidth(float width)
    {
        if (cameraComponent == null)
            cameraComponent = GetComponent<Camera>();

        screenSize = new Vector2Int(Screen.width, Screen.height);
        float aspectRatio = Screen.width / (float)Screen.height;
        float orthographicSize = width / (2f * aspectRatio);
        cameraComponent.orthographicSize = orthographicSize;
        
        Debug.Log(aspectRatio);
        Debug.Log($"Map Width: {width}, Aspect Ratio: {aspectRatio:F2}, Orthographic Size: {orthographicSize:F2}");
    }
}
