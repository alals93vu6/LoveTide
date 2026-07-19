using UnityEngine;

public class RestaurantEntranceExitObject : MonoBehaviour
{
    public string entranceExitId;

    private void Awake()
    {
        if (string.IsNullOrEmpty(entranceExitId))
        {
            entranceExitId = name;
        }
    }

    public Vector3 GetUsePosition()
    {
        return transform.position;
    }
}
