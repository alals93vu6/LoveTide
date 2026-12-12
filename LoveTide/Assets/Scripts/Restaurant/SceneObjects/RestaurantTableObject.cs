using System.Collections;
using UnityEngine;

public class RestaurantTableObject : RestaurantTaskSourceObject
{
    [Header("Table State")]
    public RestaurantTableState tableState = RestaurantTableState.Empty;
    public float eatingDuration = 3f;

    [Header("Runtime Debug")]
    [SerializeField] private RestaurantCustomerAgent currentCustomer;
    [SerializeField, Range(0f, 1f)] private float cleanProgress01 = 1f;
    [SerializeField, Range(0f, 1f)] private float eatingProgress01;

    private Coroutine eatingRoutine;
    public RestaurantKitchenObject kitchen;
    [System.NonSerialized] public RestaurantKitchenOrder deliveryTicket;
    public RestaurantOrder CurrentOrder { get { return currentCustomer != null ? currentCustomer.order : null; } }
    public bool HasDeliveryDemand { get { return tableState == RestaurantTableState.WaitingFood && CurrentOrder != null; } }

    public bool CanArrangeDelivery(RestaurantCharacterActor actor)
    {
        if (kitchen == null) kitchen = FindFirstObjectByType<RestaurantKitchenObject>();
        // Cooking is a kitchen responsibility, not an occupied staff assignment.
        if (deliveryTicket != null && (deliveryTicket.state == RestaurantKitchenOrderState.Queued ||
            deliveryTicket.state == RestaurantKitchenOrderState.Cooking)) return false;
        if (deliveryTicket != null && deliveryTicket.state == RestaurantKitchenOrderState.Carried &&
            deliveryTicket.carrier != actor) return false;
        return actor != null && HasDeliveryDemand && kitchen != null && kitchen.isActiveAndEnabled &&
            (!actor.HasCarryItem || kitchen.CanServe(deliveryTicket, this, actor));
    }

    protected override void OnDisable()
    {
        if (kitchen != null) kitchen.Cancel(deliveryTicket);
        base.OnDisable();
    }

    public override string ProgressLabel
    {
        get
        {
            if (tableState == RestaurantTableState.Dirty)
            {
                return "清潔 " + Mathf.RoundToInt(cleanProgress01 * 100f) + "%";
            }

            if (tableState == RestaurantTableState.Eating)
            {
                return "用餐 " + Mathf.RoundToInt(eatingProgress01 * 100f) + "%";
            }

            if (tableState == RestaurantTableState.WaitingOrder ||
                tableState == RestaurantTableState.WaitingFood)
            {
                return GetActionLabel(actionType) + " " + Mathf.RoundToInt(Progress01 * 100f) + "%";
            }

            return GetTableStateLabel(tableState) + " 100%";
        }
    }

    public override float Progress01
    {
        get
        {
            if (tableState == RestaurantTableState.Dirty)
            {
                return cleanProgress01;
            }

            if (tableState == RestaurantTableState.Eating)
            {
                return eatingProgress01;
            }

            return base.Progress01;
        }
    }

    protected override void OnEnable()
    {
        if (tableState == RestaurantTableState.Dirty ||
            tableState == RestaurantTableState.WaitingOrder ||
            tableState == RestaurantTableState.WaitingFood)
        {
            ReportTaskNeed();
        }
    }

    protected override void Start()
    {
        if ((tableState == RestaurantTableState.Dirty ||
             tableState == RestaurantTableState.WaitingOrder ||
             tableState == RestaurantTableState.WaitingFood) &&
            activeTask == null)
        {
            ReportTaskNeed();
        }
    }

    public void ReleaseCustomer(RestaurantCustomerAgent customer)
    {
        if (currentCustomer != customer) return;
        if (kitchen != null) kitchen.Cancel(deliveryTicket);
        deliveryTicket = null;
        CancelActiveTask();
        currentCustomer = null;
        // A waiting customer has not used dishes yet. Normal eating cleanup is handled by EatingRoutine.
        if (tableState != RestaurantTableState.Eating)
        {
            tableState = RestaurantTableState.Empty;
            objectState = RestaurantInteractableState.Clean;
            actionType = RestaurantInteractionActionType.None;
        }
    }

    public bool CanSeatCustomer()
    {
        return tableState == RestaurantTableState.Empty && currentCustomer == null;
    }

    public bool IsDirty()
    {
        return tableState == RestaurantTableState.Dirty;
    }

    public bool SeatCustomer(RestaurantCustomerAgent customer)
    {
        if (!CanSeatCustomer())
        {
            return false;
        }

        currentCustomer = customer;
        tableState = RestaurantTableState.WaitingOrder;
        eatingProgress01 = 0f;
        objectState = RestaurantInteractableState.Ready;
        actionType = RestaurantInteractionActionType.Order;
        basePriority = 85f;
        urgency = 30f;
        ReportTaskNeed();
        return true;
    }

    public void StartWaitingFood()
    {
        if (kitchen == null) kitchen = FindFirstObjectByType<RestaurantKitchenObject>();
        tableState = RestaurantTableState.WaitingFood;
        SetTaskProgress(0f);
        objectState = RestaurantInteractableState.Ready;
        actionType = RestaurantInteractionActionType.ServeDish;
        basePriority = 75f;
        urgency = 25f;
        activeTask = null;
        ReportTaskNeed();
    }

    public override bool CanInteract(RestaurantCharacterActor actor)
    {
        if (tableState == RestaurantTableState.WaitingOrder)
        {
            requiredCarryItem = RestaurantCarryItemType.None;
            actionType = RestaurantInteractionActionType.Order;
            return base.CanInteract(actor);
        }

        if (tableState == RestaurantTableState.WaitingFood)
        {
            requiredCarryItem = RestaurantCarryItemType.None;
            actionType = RestaurantInteractionActionType.ServeDish;
            return kitchen != null && kitchen.CanServe(deliveryTicket, this, actor) && base.CanInteract(actor);
        }

        if (tableState == RestaurantTableState.Dirty)
        {
            requiredCarryItem = RestaurantCarryItemType.None;
            actionType = RestaurantInteractionActionType.CleanTable;
            return base.CanInteract(actor);
        }

        return false;
    }

    public override void CompleteInteraction(RestaurantCharacterActor actor)
    {
        if (!CanInteract(actor)) return;
        if (tableState == RestaurantTableState.WaitingFood && !kitchen.IsNear(actor, interactionPoint != null ? interactionPoint.Position : transform.position)) return;
        if (tableState == RestaurantTableState.WaitingOrder)
        {
            CompleteTakeOrder(actor);
            return;
        }

        if (tableState == RestaurantTableState.WaitingFood)
        {
            CompleteServeFood(actor);
            return;
        }

        if (tableState == RestaurantTableState.Dirty)
        {
            CompleteCleanTable(actor);
        }
    }

    private void CompleteTakeOrder(RestaurantCharacterActor actor)
    {
        base.CompleteInteraction(actor);

        if (currentCustomer != null)
        {
            currentCustomer.OnOrderTakenAtTable(this);
        }
        else
        {
            StartWaitingFood();
        }
    }

    private void CompleteServeFood(RestaurantCharacterActor actor)
    {
        if (!kitchen.ServePlate(deliveryTicket, this, actor))
        {
            if (currentCustomer != null) currentCustomer.OnWrongDish();
            return;
        }

        if (deliveryTicket.RemainingDishCount > 0)
        {
            SetTaskProgress(0f);
            return;
        }

        CompleteValidatedInteraction(actor);
        tableState = RestaurantTableState.Eating;
        objectState = RestaurantInteractableState.Busy;
        actionType = RestaurantInteractionActionType.None;

        if (currentCustomer != null)
        {
            currentCustomer.OnFoodServed();
        }

        if (eatingRoutine != null)
        {
            StopCoroutine(eatingRoutine);
        }
        eatingRoutine = StartCoroutine(EatingRoutine());
    }

    private void CompleteCleanTable(RestaurantCharacterActor actor)
    {
        base.CompleteInteraction(actor);
        cleanProgress01 = 1f;
        tableState = RestaurantTableState.Empty;
        objectState = RestaurantInteractableState.Clean;
        actionType = RestaurantInteractionActionType.None;
        activeTask = null;
    }

    private IEnumerator EatingRoutine()
    {
        eatingProgress01 = 0f;
        float duration = Mathf.Max(0.1f, eatingDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            eatingProgress01 = Mathf.Clamp01(elapsed / duration);

            if (currentCustomer != null)
            {
                currentCustomer.SetEatingProgress(eatingProgress01);
            }

            yield return null;
        }

        if (currentCustomer != null)
        {
            currentCustomer.LeaveRestaurant();
        }

        currentCustomer = null;
        tableState = RestaurantTableState.Dirty;
        cleanProgress01 = 0f;
        eatingProgress01 = 0f;
        objectState = RestaurantInteractableState.Dirty;
        actionType = RestaurantInteractionActionType.CleanTable;
        basePriority = 60f;
        urgency = 15f;
        activeTask = null;
        ReportTaskNeed();
    }

    public override void BeginTaskProgress()
    {
        base.BeginTaskProgress();

        if (tableState == RestaurantTableState.Dirty)
        {
            cleanProgress01 = 0f;
        }
    }

    public override void SetTaskProgress(float progress01)
    {
        base.SetTaskProgress(progress01);

        if (tableState == RestaurantTableState.Dirty)
        {
            cleanProgress01 = Mathf.Clamp01(progress01);
        }
    }

    private static string GetTableStateLabel(RestaurantTableState state)
    {
        switch (state)
        {
            case RestaurantTableState.Empty:
                return "空桌";
            case RestaurantTableState.WaitingOrder:
                return "等待點餐";
            case RestaurantTableState.WaitingFood:
                return "等待送餐";
            case RestaurantTableState.Eating:
                return "用餐中";
            case RestaurantTableState.Dirty:
                return "髒桌";
            default:
                return state.ToString();
        }
    }
}
