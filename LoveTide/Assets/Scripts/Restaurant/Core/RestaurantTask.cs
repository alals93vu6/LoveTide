using UnityEngine;

[System.Serializable]
public class RestaurantTask
{
    public string taskId;
    public RestaurantTaskType taskType;
    public RestaurantTaskStatus status;
    public string targetObjectId;
    public string reservedByActorId;
    public float basePriority = 50f;
    public float urgency;
    public float progress01;
    public float createdTime;
    public float updatedTime;
    public RestaurantInteractionPoint interactionPoint;
    public RestaurantTaskSourceObject sourceObject;

    public float PriorityScore
    {
        get { return basePriority + urgency; }
    }

    public RestaurantTask(RestaurantTaskType taskType, string targetObjectId)
    {
        this.taskType = taskType;
        this.targetObjectId = targetObjectId;
        taskId = taskType + "_" + targetObjectId;
        status = RestaurantTaskStatus.Open;
        progress01 = 0f;
        createdTime = Time.time;
        updatedTime = createdTime;
    }

    public bool IsAvailableFor(string actorId)
    {
        if (status == RestaurantTaskStatus.Open)
        {
            return true;
        }

        return status == RestaurantTaskStatus.Reserved && reservedByActorId == actorId;
    }
}
