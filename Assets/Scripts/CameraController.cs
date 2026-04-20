using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    private Camera cameraComponent;

    void Start()
    {
        cameraComponent = GetComponent<Camera>();
        SetOrthographicSizeToFitWidth(global.GetMapWidth());
    }

    public void SetOrthographicSizeToFitWidth(float width)
    {
        if (cameraComponent == null)
            cameraComponent = GetComponent<Camera>();

        float aspectRatio = Screen.width / (float)Screen.height;
        float orthographicSize = width / (2f * aspectRatio);
        cameraComponent.orthographicSize = orthographicSize;
        
        Debug.Log(aspectRatio);
        Debug.Log($"Map Width: {width}, Aspect Ratio: {aspectRatio:F2}, Orthographic Size: {orthographicSize:F2}");
    }
}
