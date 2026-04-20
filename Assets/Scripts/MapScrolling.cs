using System.Collections.Generic;
using UnityEngine;

public class MapScrolling : MonoBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    [SerializeField]
    private GameObject top;
    [SerializeField]
    private GameObject mid;
    [SerializeField]
    private GameObject bottom;

    private List<GameObject> mapParts;

    void Start()
    {
        mapParts = new List<GameObject> {top, mid, bottom};
        Application.targetFrameRate = (int) Screen.currentResolution.refreshRateRatio.value; // Passt sich an die Geräte-Refresh-Rate an
    }

    void LateUpdate()
    {
        if (!global.IsRunning())
            return;

        Transform transform = GetComponent<Transform>();
        transform.Translate(Vector2.down * global.GetSpeed() * Time.deltaTime);
        
        if (transform.position.y < -32)
            transform.position = new Vector2(transform.position.x, transform.position.y + 32);
    }
}
