using UnityEngine;

public class RestaurantInteractionPoint : MonoBehaviour
{
    [Header("Identity")]
    public string pointId;
    public string ownerObjectId;
    public RestaurantTaskType taskType = RestaurantTaskType.None;

    [Header("Occupancy")]
    public bool isOccupied;
    public string occupiedByActorId;

    public Vector3 Position { get { return transform.position; } }

    private void Awake()
    {
        if (string.IsNullOrEmpty(pointId))
        {
            pointId = name;
        }
    }

    public bool TryOccupy(string actorId)
    {
        if (isOccupied && occupiedByActorId != actorId)
        {
            return false;
        }

        isOccupied = true;
        occupiedByActorId = actorId;
        return true;
    }

    public void Release(string actorId)
    {
        if (string.IsNullOrEmpty(occupiedByActorId) || occupiedByActorId == actorId)
        {
            isOccupied = false;
            occupiedByActorId = null;
        }
    }
}
