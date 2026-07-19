using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RestaurantCharacterActor))]
public class RestaurantStaffAIController : MonoBehaviour
{
    [Header("Profile")]
    public RestaurantStaffProfile profile = new RestaurantStaffProfile();

    [Header("Decision")]
    public float decisionInterval = 0.5f;
    public float stoppingDistance = 0.15f;
    public float distancePenalty = 0.05f;

    [Header("Runtime Debug")]
    [SerializeField] private RestaurantTask currentTask;
    [SerializeField] private bool isExecuting;

    private RestaurantCharacterActor actor;
    private Coroutine decisionRoutine;

    private void Awake()
    {
        actor = GetComponent<RestaurantCharacterActor>();
        actor.moveSpeed *= Mathf.Max(0.1f, profile.moveSpeedMultiplier);
    }

    private void OnEnable()
    {
        decisionRoutine = StartCoroutine(DecisionLoop());
    }

    private void OnDisable()
    {
        if (decisionRoutine != null)
        {
            StopCoroutine(decisionRoutine);
            decisionRoutine = null;
        }

        CancelCurrentTask();
    }

    private IEnumerator DecisionLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(decisionInterval);

        while (enabled)
        {
            if (!isExecuting)
            {
                TryPickTask();
            }

            yield return wait;
        }
    }

    private void TryPickTask()
    {
        RestaurantGameManager manager = RestaurantGameManager.Instance;
        if (manager == null || manager.TaskBoard == null)
        {
            return;
        }

        RestaurantTask bestTask = FindBestTask(manager.TaskBoard.GetOpenTasks());
        if (bestTask == null)
        {
            return;
        }

        if (!manager.TaskBoard.TryReserveTask(bestTask, actor.ActorId))
        {
            return;
        }

        currentTask = bestTask;
        StartCoroutine(ExecuteTask(bestTask));
    }

    private RestaurantTask FindBestTask(List<RestaurantTask> openTasks)
    {
        RestaurantTask bestTask = null;
        float bestScore = float.MinValue;

        for (int i = 0; i < openTasks.Count; i++)
        {
            RestaurantTask task = openTasks[i];
            if (task == null || task.interactionPoint == null)
            {
                continue;
            }

            float score = CalculateTaskScore(task);
            if (score > bestScore)
            {
                bestScore = score;
                bestTask = task;
            }
        }

        return bestTask;
    }

    private float CalculateTaskScore(RestaurantTask task)
    {
        float distance = Vector3.Distance(transform.position, task.interactionPoint.Position);
        float weightedPriority = task.PriorityScore * profile.GetTaskWeight(task.taskType);
        return weightedPriority - (distance * distancePenalty);
    }

    private IEnumerator ExecuteTask(RestaurantTask task)
    {
        isExecuting = true;
        RestaurantGameManager manager = RestaurantGameManager.Instance;

        if (manager == null || !manager.TaskBoard.StartTask(task, actor.ActorId))
        {
            isExecuting = false;
            yield break;
        }

        yield return MoveToTask(task);

        if (task.status != RestaurantTaskStatus.InProgress)
        {
            isExecuting = false;
            yield break;
        }

        actor.StartTask(ToActionType(task.taskType), null);
        float duration = Mathf.Max(0.1f, profile.actionDuration);
        if (task.sourceObject != null)
        {
            task.sourceObject.BeginTaskProgress();
            duration = Mathf.Max(duration, task.sourceObject.interactionDuration);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress01 = Mathf.Clamp01(elapsed / duration);
            manager.TaskBoard.UpdateTaskProgress(task, actor.ActorId, progress01);
            if (task.sourceObject != null)
            {
                task.sourceObject.SetTaskProgress(progress01);
            }

            yield return null;
        }

        if (task.sourceObject != null)
        {
            task.sourceObject.CompleteInteraction(actor);
        }
        else
        {
            manager.CompleteTask(task, actor.ActorId);
        }

        actor.CancelTask();
        currentTask = null;
        isExecuting = false;
    }

    private IEnumerator MoveToTask(RestaurantTask task)
    {
        while (task != null && task.interactionPoint != null)
        {
            Vector3 target = task.interactionPoint.Position;
            Vector3 delta = target - transform.position;
            if (delta.magnitude <= stoppingDistance)
            {
                break;
            }

            Vector2 moveInput = new Vector2(delta.x, delta.y).normalized;
            actor.SetMoveInput(moveInput);
            yield return null;
        }

        actor.SetMoveInput(Vector2.zero);
    }

    private void CancelCurrentTask()
    {
        if (currentTask != null && RestaurantGameManager.Instance != null)
        {
            RestaurantGameManager.Instance.TaskBoard.CancelTask(currentTask, actor.ActorId);
        }

        currentTask = null;
        isExecuting = false;
    }

    private RestaurantInteractionActionType ToActionType(RestaurantTaskType taskType)
    {
        switch (taskType)
        {
            case RestaurantTaskType.TakeOrder:
                return RestaurantInteractionActionType.Order;
            case RestaurantTaskType.SubmitOrder:
                return RestaurantInteractionActionType.SubmitOrder;
            case RestaurantTaskType.PickupFood:
                return RestaurantInteractionActionType.PickupDish;
            case RestaurantTaskType.ServeFood:
                return RestaurantInteractionActionType.ServeDish;
            case RestaurantTaskType.CleanTable:
                return RestaurantInteractionActionType.CleanTable;
            case RestaurantTaskType.WashDirtyDish:
                return RestaurantInteractionActionType.WashDirtyDish;
            case RestaurantTaskType.RestockCutlery:
                return RestaurantInteractionActionType.RestockCutlery;
            case RestaurantTaskType.RestockDrink:
                return RestaurantInteractionActionType.RestockDrink;
            case RestaurantTaskType.RestockSalad:
                return RestaurantInteractionActionType.RestockSalad;
            case RestaurantTaskType.Reception:
                return RestaurantInteractionActionType.Reception;
            default:
                return RestaurantInteractionActionType.None;
        }
    }
}
