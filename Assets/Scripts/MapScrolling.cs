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
        float speed = scrollConstantly ? global.GetSpeed() : global.GetRoadSpeed();
        if (speed == 0f)
            return;

        Transform transform = GetComponent<Transform>();
        transform.Translate(Vector2.down * speed * Time.deltaTime);
        
        if (transform.position.y < -32)
            transform.position = new Vector2(transform.position.x, transform.position.y + 32);
    }
}
