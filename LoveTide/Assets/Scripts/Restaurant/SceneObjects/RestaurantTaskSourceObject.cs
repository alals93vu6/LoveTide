using UnityEngine;

public class RestaurantTaskSourceObject : RestaurantInteractableObject, IRestaurantProgressSource
{
    [Header("Task Source")]
    public string objectId;
    public bool createsTaskOnEnable = true;
    public bool recreateTaskAfterCompletion;
    public float basePriority = 50f;
    [Range(0f, 100f)] public float urgency;
    public RestaurantInteractionPoint interactionPoint;
    [Range(0.1f, 30f)] public float interactionDuration = 1.2f;

    protected RestaurantTask activeTask;
    [SerializeField, Range(0f, 1f)] protected float taskProgress01;

    public virtual string ProgressLabel
    {
        get { return GetActionLabel(actionType) + " " + Mathf.RoundToInt(Progress01 * 100f) + "%"; }
    }

    public virtual float Progress01
    {
        get
        {
            if (activeTask != null)
            {
                return Mathf.Clamp01(activeTask.progress01);
            }

            return taskProgress01;
        }
    }

    protected virtual void Awake()
    {
        if (string.IsNullOrEmpty(objectId))
        {
            objectId = name;
        }

        if (interactionPoint == null)
        {
            interactionPoint = GetComponentInChildren<RestaurantInteractionPoint>();
        }
    }

    protected virtual void OnEnable()
    {
        if (createsTaskOnEnable)
        {
            ReportTaskNeed();
        }
    }

    protected virtual void Start()
    {
        if (createsTaskOnEnable && activeTask == null)
        {
            ReportTaskNeed();
        }
    }

    public bool IsTaskCurrent(RestaurantTask task)
    {
        return isActiveAndEnabled && activeTask == task &&
               RestaurantTaskUtility.FromActionType(actionType) == task.taskType;
    }

    public override bool CanInteract(RestaurantCharacterActor actor)
    {
        if (!base.CanInteract(actor)) return false;
        if (activeTask != null && (activeTask.status == RestaurantTaskStatus.Completed ||
            activeTask.status == RestaurantTaskStatus.Cancelled || activeTask.status == RestaurantTaskStatus.Expired)) return false;
        return activeTask == null ||
               (activeTask.status != RestaurantTaskStatus.Reserved && activeTask.status != RestaurantTaskStatus.InProgress) ||
               activeTask.reservedByActorId == actor.ActorId;
    }

    protected virtual void OnDisable()
    {
        CancelActiveTask();
    }

    protected void CancelActiveTask()
    {
        if (activeTask != null && RestaurantGameManager.Instance != null &&
            (activeTask.status == RestaurantTaskStatus.Open || activeTask.status == RestaurantTaskStatus.Reserved ||
             activeTask.status == RestaurantTaskStatus.InProgress))
            RestaurantGameManager.Instance.TaskBoard.CancelTask(activeTask, activeTask.reservedByActorId);
        activeTask = null;
    }

    public RestaurantTask ReportTaskNeed()
    {
        RestaurantGameManager manager = RestaurantGameManager.Instance;
        if (manager == null)
        {
            return null;
        }

        RestaurantTaskType taskType = RestaurantTaskUtility.FromActionType(actionType);
        activeTask = manager.ReportTaskNeed(taskType, objectId, interactionPoint, basePriority, urgency);
        if (activeTask != null)
        {
            activeTask.sourceObject = this;
        }
        return activeTask;
    }

    public virtual void BeginTaskProgress()
    {
        taskProgress01 = 0f;
        if (activeTask != null)
        {
            activeTask.progress01 = 0f;
        }
    }

    public virtual void SetTaskProgress(float progress01)
    {
        taskProgress01 = Mathf.Clamp01(progress01);
        if (activeTask != null)
        {
            activeTask.progress01 = taskProgress01;
        }
    }

    public override void CompleteInteraction(RestaurantCharacterActor actor)
    {
        if (!CanInteract(actor)) return;
        CompleteValidatedInteraction(actor);
    }

    protected void CompleteValidatedInteraction(RestaurantCharacterActor actor)
    {
        base.CompleteInteraction(actor);
        SetTaskProgress(1f);
        if (actionType == RestaurantInteractionActionType.RestockCutlery ||
            actionType == RestaurantInteractionActionType.RestockDrink ||
            actionType == RestaurantInteractionActionType.RestockSalad)
            objectState = RestaurantInteractableState.Full;

        if (activeTask != null && RestaurantGameManager.Instance != null)
        {
            RestaurantGameManager.Instance.CompleteTask(activeTask, actor.ActorId);
        }

        if (recreateTaskAfterCompletion)
        {
            activeTask = null;
            ReportTaskNeed();
        }
    }

    protected static string GetActionLabel(RestaurantInteractionActionType actionType)
    {
        switch (actionType)
        {
            case RestaurantInteractionActionType.Order:
                return "點餐";
            case RestaurantInteractionActionType.SubmitOrder:
                return "送單";
            case RestaurantInteractionActionType.PickupDish:
                return "取餐";
            case RestaurantInteractionActionType.ServeDish:
                return "送餐";
            case RestaurantInteractionActionType.CleanTable:
                return "清潔";
            case RestaurantInteractionActionType.WashDirtyDish:
                return "洗盤";
            case RestaurantInteractionActionType.RestockCutlery:
                return "補餐具";
            case RestaurantInteractionActionType.RestockDrink:
                return "補飲料";
            case RestaurantInteractionActionType.RestockSalad:
                return "補沙拉";
            case RestaurantInteractionActionType.Reception:
                return "接待";
            default:
                return "待命";
        }
    }
}
