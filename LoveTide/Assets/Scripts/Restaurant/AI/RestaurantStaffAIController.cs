using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RestaurantCharacterActor))]
public class RestaurantStaffAIController : MonoBehaviour
{
    public RestaurantStaffProfile profile = new RestaurantStaffProfile();
    public float decisionInterval = 0.5f;
    public float stoppingDistance = 0.15f;
    public float distancePenalty = 0.05f;
    public float movementTimeout = 10f;
    public float retryDelay = 2f;
    public float wanderRadius = 1.5f;
    public float wanderPause = 1f;
    private Vector3 idleCenter;
    private Vector3 idleTarget;
    private float nextWanderTime;
    private bool wandering;
    private bool reachedDestination;

    private void Start() { idleCenter = transform.position; }

    private Vector2 PlanarDelta(Vector3 target)
    {
        Vector3 delta = target - transform.position;
        return actor.movementPlane == RestaurantMovementPlane.XZ ? new Vector2(delta.x, delta.z) : new Vector2(delta.x, delta.y);
    }

    private void Update()
    {
        if (isExecuting) { wandering = false; return; }
        if (!CanWork(RestaurantGameManager.Instance) || wanderRadius <= 0f)
        {
            actor.SetMoveInput(Vector2.zero);
            return;
        }
        if (!wandering && Time.time >= nextWanderTime)
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            idleTarget = idleCenter + (actor.movementPlane == RestaurantMovementPlane.XZ
                ? new Vector3(offset.x, 0f, offset.y) : new Vector3(offset.x, offset.y, 0f));
            wandering = true;
            nextWanderTime = Time.time + Mathf.Max(1f, movementTimeout);
        }
        if (!wandering) return;
        Vector2 delta = PlanarDelta(idleTarget);
        if (delta.magnitude <= Mathf.Max(0.15f, actor.moveSpeed * Time.fixedDeltaTime) || Time.time >= nextWanderTime)
        {
            wandering = false;
            nextWanderTime = Time.time + Mathf.Max(0.1f, wanderPause);
            actor.SetMoveInput(Vector2.zero);
            activity = "待命";
            return;
        }
        actor.SetMoveInput(delta.normalized);
        actor.SetMovementEnabled(true);
        actor.SetMoveSpeedMultiplier(0.5f * Mathf.Max(0.1f, profile.moveSpeedMultiplier));
        activity = "附近閒晃";
    }

    [SerializeField] private RestaurantTask currentTask;
    [SerializeField] private bool isExecuting;
    [SerializeField] private string activity = "待命";
    public string Activity { get { return activity; } }

    private RestaurantCharacterActor actor;
    private Coroutine workLoop;
    private readonly Dictionary<RestaurantTask, float> retryAfter = new Dictionary<RestaurantTask, float>();

    private void Awake()
    {
        actor = GetComponent<RestaurantCharacterActor>();
    }

    private void OnEnable()
    {
        workLoop = StartCoroutine(WorkLoop());
    }

    private void OnDisable()
    {
        // Stop both the decision loop and its nested movement/action iterator.
        StopAllCoroutines();
        workLoop = null;
        ReleaseCurrentTask();
    }

    private bool CanWork(RestaurantGameManager manager)
    {
        return manager != null && manager.TaskBoard != null &&
               manager.CurrentPhase != RestaurantGamePhase.Settlement;
    }

    private IEnumerator WorkLoop()
    {
        // Runtime factories configure profiles immediately after AddComponent.
        yield return null;
        while (enabled)
        {
            RestaurantGameManager manager = RestaurantGameManager.Instance;
            if (CanWork(manager))
            {
                currentTask = PickTask(manager.TaskBoard);
                if (currentTask != null)
                {
                    isExecuting = true;
                    yield return ExecuteTask(manager, currentTask);
                    ReleaseCurrentTask();
                }
            }
            activity = "待命";
            yield return new WaitForSeconds(Mathf.Max(0.05f, decisionInterval));
        }
    }

    private RestaurantTask PickTask(RestaurantTaskBoard board)
    {
        List<RestaurantTask> candidates = board.GetOpenTasks();
        candidates.RemoveAll(task => !CanChoose(task));
        candidates.Sort((a, b) => Score(b).CompareTo(Score(a)));
        // A busy interaction point must not block all lower-priority work.
        foreach (RestaurantTask task in candidates)
        {
            if (board.TryReserveTask(task, actor.ActorId)) return task;
        }
        return null;
    }

    private bool CanChoose(RestaurantTask task)
    {
        float retryTime;
        return task != null && AssignmentWeight(task) > 0f &&
               task.interactionPoint != null && task.interactionPoint.isActiveAndEnabled &&
               task.sourceObject != null && task.sourceObject.IsTaskCurrent(task) &&
               CanPerform(task) &&
               (!retryAfter.TryGetValue(task, out retryTime) || Time.time >= retryTime);
    }

    private bool CanPerform(RestaurantTask task)
    {
        var table = task.sourceObject as RestaurantTableObject;
        return task.taskType == RestaurantTaskType.ServeFood && table != null
            ? table.CanArrangeDelivery(actor) : task.sourceObject.CanInteract(actor);
    }
    private Vector2 DeltaTo(RestaurantTask task)
    {
        Vector3 delta = task.interactionPoint.Position - transform.position;
        return actor.movementPlane == RestaurantMovementPlane.XZ
            ? new Vector2(delta.x, delta.z) : new Vector2(delta.x, delta.y);
    }

    private float AssignmentWeight(RestaurantTask task)
    {
        var table = task.sourceObject as RestaurantTableObject;
        if (task.taskType == RestaurantTaskType.ServeFood && table != null)
        {
            var ticket = table.deliveryTicket;
            if (ticket == null || ticket.state == RestaurantKitchenOrderState.Cancelled)
                return profile.GetTaskWeight(RestaurantTaskType.SubmitOrder);
            // A courier must be eligible for both legs of the delivery.
            return Mathf.Min(profile.GetTaskWeight(RestaurantTaskType.PickupFood),
                             profile.GetTaskWeight(RestaurantTaskType.ServeFood));
        }
        return profile.GetTaskWeight(task.taskType);
    }

    private float Score(RestaurantTask task)
    {
        return task.PriorityScore * AssignmentWeight(task) - DeltaTo(task).magnitude * distancePenalty;
    }

    private bool StillValid(RestaurantGameManager manager, RestaurantTask task)
    {
        return CanWork(manager) && AssignmentWeight(task) > 0f && task.status == RestaurantTaskStatus.InProgress &&
               task.reservedByActorId == actor.ActorId && task.interactionPoint != null &&
               task.interactionPoint.isActiveAndEnabled && task.sourceObject != null &&
               task.sourceObject.IsTaskCurrent(task) && CanPerform(task);
    }

    private IEnumerator ExecuteTask(RestaurantGameManager manager, RestaurantTask task)
    {
        if (!manager.TaskBoard.StartTask(task, actor.ActorId)) yield break;
        var table = task.sourceObject as RestaurantTableObject;
        if (task.taskType == RestaurantTaskType.ServeFood && table != null)
        {
            yield return PrepareDelivery(manager, task, table);
            if (!StillValid(manager, task) || !table.CanInteract(actor)) yield break;
        }
        yield return MoveTo(manager, task, task.interactionPoint.Position, "前往：" + task.taskType);
        if (!reachedDestination || !StillValid(manager, task)) yield break;
        activity = "執行：" + task.taskType;
        actor.StartTask(task.sourceObject.actionType, null);
        float duration = Mathf.Max(0.1f, Mathf.Max(profile.actionDuration, task.sourceObject.interactionDuration));
        float elapsed = task.progress01 * duration;
        while (elapsed < duration)
        {
            if (!StillValid(manager, task)) yield break;
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            manager.TaskBoard.UpdateTaskProgress(task, actor.ActorId, progress);
            task.sourceObject.SetTaskProgress(progress);
            yield return null;
        }
        if (StillValid(manager, task)) task.sourceObject.CompleteInteraction(actor);
        retryAfter.Remove(task);
    }

    private IEnumerator MoveTo(RestaurantGameManager manager, RestaurantTask task, Vector3 destination, string label)
    {
        reachedDestination = false;
        actor.CancelTask();
        activity = label;
        float lastImprovement = Time.time;
        float bestDistance = float.MaxValue;
        while (StillValid(manager, task))
        {
            Vector2 delta = PlanarDelta(destination);
            float arrival = Mathf.Max(0.05f, Mathf.Min(stoppingDistance, 0.25f));
            if (delta.magnitude <= arrival) { reachedDestination = true; break; }
            if (delta.magnitude < bestDistance - 0.01f) { bestDistance = delta.magnitude; lastImprovement = Time.time; }
            if (Time.time - lastImprovement >= Mathf.Max(0.2f, movementTimeout))
            {
                retryAfter[task] = Time.time + Mathf.Max(0.1f, retryDelay);
                break;
            }
            actor.SetMoveInput(delta.normalized);
            actor.SetMovementEnabled(true);
            // Slow the last physics step, so tight interaction radii cannot cause oscillation.
            float multiplier = Mathf.Max(0.1f, profile.moveSpeedMultiplier) * (actor.HasCarryItem ? actor.carryMoveSpeedMultiplier : 1f);
            if (actor.moveSpeed > 0f) multiplier = Mathf.Min(multiplier, delta.magnitude / (actor.moveSpeed * Time.fixedDeltaTime));
            actor.SetMoveSpeedMultiplier(multiplier);
            yield return null;
        }
        actor.SetMoveInput(Vector2.zero);
    }

    private IEnumerator PrepareDelivery(RestaurantGameManager manager, RestaurantTask task, RestaurantTableObject table)
    {
        var kitchen = table.kitchen;
        if (kitchen.CanServe(table.deliveryTicket, table, actor)) yield break;
        if (table.deliveryTicket == null || table.deliveryTicket.state == RestaurantKitchenOrderState.Cancelled)
        {
            yield return MoveTo(manager, task, task.interactionPoint.Position, "向客人確認送餐需求");
            if (!reachedDestination || !StillValid(manager, task)) yield break;
            yield return MoveTo(manager, task, kitchen.SubmitPosition, "前往後臺送單");
            if (!reachedDestination || !StillValid(manager, task)) yield break;
            table.deliveryTicket = kitchen.Submit(table, actor);
            if (table.deliveryTicket == null) yield break;
        }
        // Release the assignment while queued/cooking. The open demand becomes
        // eligible again when the kitchen marks this ticket Ready.
        if (table.deliveryTicket == null || table.deliveryTicket.state != RestaurantKitchenOrderState.Ready) yield break;
        if (!StillValid(manager, task)) yield break;
        yield return MoveTo(manager, task, kitchen.PickupPosition, "前往取餐口取餐");
        if (!reachedDestination || !StillValid(manager, task)) yield break;
        kitchen.Pickup(table.deliveryTicket, actor);
    }
    private void ReleaseCurrentTask()
    {
        if (actor != null)
        {
            actor.SetMoveInput(Vector2.zero);
            actor.CancelTask();
            var table = currentTask != null ? currentTask.sourceObject as RestaurantTableObject : null;
            if (table != null && table.kitchen != null) table.kitchen.Return(table.deliveryTicket, actor);
            if (currentTask != null && RestaurantGameManager.Instance != null)
                RestaurantGameManager.Instance.TaskBoard.ReleaseTask(currentTask, actor.ActorId);
        }
        currentTask = null;
        isExecuting = false;
        activity = "待命";
    }
}
