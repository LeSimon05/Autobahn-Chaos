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
