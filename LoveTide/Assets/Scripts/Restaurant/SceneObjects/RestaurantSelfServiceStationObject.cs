using UnityEngine;

public class RestaurantSelfServiceStationObject : MonoBehaviour, IRestaurantProgressSource
{
    public string stationId;
    public float useDuration = 1.2f;
    public Transform saladPoint;
    public Transform drinkPoint;
    private RestaurantSelfServiceChoice currentItem;
    [SerializeField, Range(0f, 1f)] private float useProgress01;

    public string ProgressLabel
    {
        get { return (currentItem == RestaurantSelfServiceChoice.Salad ? "沙拉 " : "飲料 ") + Mathf.RoundToInt(useProgress01 * 100f) + "%"; }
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

    public Vector3 GetUsePosition(RestaurantSelfServiceChoice item)
    {
        Transform point = item == RestaurantSelfServiceChoice.Salad ? saladPoint : drinkPoint;
        return point != null ? point.position : transform.position +
            new Vector3(item == RestaurantSelfServiceChoice.Salad ? -0.4f : 0.4f, -0.6f, 0f);
    }

    public void BeginUse(RestaurantSelfServiceChoice item = RestaurantSelfServiceChoice.Salad)
    {
        currentItem = item;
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
