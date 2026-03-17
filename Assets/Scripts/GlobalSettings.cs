using UnityEngine;

[CreateAssetMenu(fileName = "GlobalSettings", menuName = "ScriptableObjects/GlobalSettings", order = 1)]
public class GlobalSettings : ScriptableObject
{
    [SerializeField]
    private float speed = 5f;

    private float laneWidth = 3.25f;

    public float GetSpeed()
    {
        return speed;
    }

    public float GetLaneWidth()
    {
        return laneWidth;
    }
}
