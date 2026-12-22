using System.Collections.Generic;
using UnityEngine;

public class MapScrolling : MonoBehaviour
{
    [SerializeField] private bool scrollConstantly = false;

    [SerializeField]
    private GlobalSettings global;

    void Start()
    {
        Application.targetFrameRate = Mathf.RoundToInt((float) Screen.currentResolution.refreshRateRatio.value); // Passt sich an die Geräte-Refresh-Rate an
    }

    void LateUpdate()
    {
        if (!global.IsRunning() && !scrollConstantly)
            return;

        Transform transform = GetComponent<Transform>();
        transform.Translate(Vector2.down * global.GetSpeed() * Time.deltaTime);
        
        if (transform.position.y < -32)
            transform.position = new Vector2(transform.position.x, transform.position.y + 32);
    }
}
