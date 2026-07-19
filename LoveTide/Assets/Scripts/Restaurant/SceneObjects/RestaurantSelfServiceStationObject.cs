using UnityEngine;

public class RestaurantSelfServiceStationObject : MonoBehaviour, IRestaurantProgressSource
{
    public string stationId;
    public float useDuration = 1.2f;
    [SerializeField, Range(0f, 1f)] private float useProgress01;

    public string ProgressLabel
    {
        get { return "使用 " + Mathf.RoundToInt(useProgress01 * 100f) + "%"; }
    }

    public float Progress01
    {
        get { return useProgress01; }
    }

    private void Awake()
    {
        if (string.IsNullOrEmpty(stationId))
        {
            stationId = name;
        }
    }

    public Vector3 GetUsePosition()
    {
        return transform.position;
    }

    public void BeginUse()
    {
        useProgress01 = 0f;
    }

    public void SetUseProgress(float progress01)
    {
        useProgress01 = Mathf.Clamp01(progress01);
    }

    public void EndUse()
    {
        useProgress01 = 1f;
    }
}
