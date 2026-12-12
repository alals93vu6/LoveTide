using System.Collections.Generic;
using UnityEngine;

public class RestaurantTaskBoard : MonoBehaviour
{
    [Header("Runtime Debug")]
    [SerializeField] private List<RestaurantTask> tasks = new List<RestaurantTask>();

    private RestaurantEventBus eventBus;

    public void Initialize(RestaurantEventBus bus)
    {
        eventBus = bus;
    }

    public IReadOnlyList<RestaurantTask> Tasks { get { return tasks; } }

    public RestaurantTask CreateOrUpdateTask(
        RestaurantTaskType taskType,
        string targetObjectId,
        RestaurantInteractionPoint interactionPoint,
        float basePriority,
        float urgency)
    {
        RestaurantTask task = FindActiveTask(taskType, targetObjectId);

        if (task == null)
        {
            task = new RestaurantTask(taskType, targetObjectId);
            tasks.Add(task);
            Publish(RestaurantEventType.TaskCreated, task);
        }

        task.interactionPoint = interactionPoint;
        task.basePriority = basePriority;
        task.urgency = urgency;
        task.updatedTime = Time.time;

        if (task.status == RestaurantTaskStatus.Cancelled ||
            task.status == RestaurantTaskStatus.Completed ||
            task.status == RestaurantTaskStatus.Expired)
        {
            task.status = RestaurantTaskStatus.Open;
            task.reservedByActorId = null;
            task.progress01 = 0f;
        }

        Publish(RestaurantEventType.TaskUpdated, task);
        return task;
    }

    public bool TryReserveTask(RestaurantTask task, string actorId)
    {
        if (task == null || !task.IsAvailableFor(actorId))
        {
            return false;
        }

        if (task.interactionPoint != null && !task.interactionPoint.TryOccupy(actorId))
        {
            return false;
        }

        task.status = RestaurantTaskStatus.Reserved;
        task.reservedByActorId = actorId;
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskReserved, task);
        return true;
    }

    public bool StartTask(RestaurantTask task, string actorId)
    {
        if (task == null || task.status != RestaurantTaskStatus.Reserved || task.reservedByActorId != actorId)
        {
            return false;
        }

        task.status = RestaurantTaskStatus.InProgress;
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskStarted, task);
        return true;
    }

    public void UpdateTaskProgress(RestaurantTask task, string actorId, float progress01)
    {
        if (task == null || task.reservedByActorId != actorId)
        {
            return;
        }

        task.progress01 = Mathf.Clamp01(progress01);
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskUpdated, task);
    }

    public void CompleteTask(RestaurantTask task, string actorId)
    {
        if (task == null)
        {
            return;
        }

        ReleaseTaskPoint(task, actorId);
        task.status = RestaurantTaskStatus.Completed;
        task.progress01 = 1f;
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskCompleted, task);
    }

    public void CancelTask(RestaurantTask task, string actorId)
    {
        if (task == null)
        {
            return;
        }

        ReleaseTaskPoint(task, actorId);
        task.status = RestaurantTaskStatus.Cancelled;
        task.progress01 = 0f;
        task.reservedByActorId = null;
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskCancelled, task);
    }

    // An interrupted worker gives the existing demand back to the board.
    public void ReleaseTask(RestaurantTask task, string actorId)
    {
        if (task == null || task.reservedByActorId != actorId ||
            (task.status != RestaurantTaskStatus.Reserved && task.status != RestaurantTaskStatus.InProgress))
        {
            return;
        }

        ReleaseTaskPoint(task, actorId);
        task.reservedByActorId = null;
        task.status = RestaurantTaskStatus.Open;
        task.updatedTime = Time.time;
        Publish(RestaurantEventType.TaskUpdated, task);
    }

    public List<RestaurantTask> GetOpenTasks()
    {
        List<RestaurantTask> openTasks = new List<RestaurantTask>();

        for (int i = 0; i < tasks.Count; i++)
        {
            if (tasks[i].status == RestaurantTaskStatus.Open)
            {
                openTasks.Add(tasks[i]);
            }
        }

        return openTasks;
    }

    public RestaurantTask FindActiveTask(RestaurantTaskType taskType, string targetObjectId)
    {
        for (int i = 0; i < tasks.Count; i++)
        {
            RestaurantTask task = tasks[i];
            if (task.taskType != taskType || task.targetObjectId != targetObjectId)
            {
                continue;
            }

            if (task.status == RestaurantTaskStatus.Open ||
                task.status == RestaurantTaskStatus.Reserved ||
                task.status == RestaurantTaskStatus.InProgress)
            {
                return task;
            }
        }

        return null;
    }

    private void ReleaseTaskPoint(RestaurantTask task, string actorId)
    {
        if (task.interactionPoint != null)
        {
            task.interactionPoint.Release(actorId);
        }
    }

    private void Publish(RestaurantEventType eventType, RestaurantTask task)
    {
        if (eventBus == null)
        {
            return;
        }

        eventBus.Publish(new RestaurantEventData
        {
            eventType = eventType,
            sourceId = "RestaurantTaskBoard",
            targetId = task.targetObjectId,
            task = task,
            urgency = task.urgency
        });
    }
}
