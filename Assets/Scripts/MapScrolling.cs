using System.Collections.Generic;
using UnityEngine;

public class MapScrolling : MonoBehaviour
{
    [SerializeField]
    private GameObject top;
    [SerializeField]
    private GameObject mid;
    [SerializeField]
    private GameObject bottom;
    [SerializeField]
    private float speed = 5f;

    private List<GameObject> mapParts;

    void Start()
    {
        mapParts = new List<GameObject> {top, mid, bottom};
    }

    void Update()
    {
        foreach (GameObject mapPart in mapParts)
        {
            Transform transform = mapPart.GetComponent<Transform>();
            transform.Translate(Vector3.down * speed * Time.deltaTime);

            if (transform.position.y < -32)
            {
                transform.position = new Vector3(transform.position.x, 32, transform.position.z);
            }
        }
    }
}
