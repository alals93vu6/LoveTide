using System.Collections;
using UnityEngine;

[System.Flags]
public enum RestaurantSelfServiceChoice { None = 0, Salad = 1, Drink = 2 }

public class RestaurantCustomerAgent : MonoBehaviour, IRestaurantProgressSource
{
    [Header("Routing")]
    public string customerId;
    public RestaurantCounterObject counter;
    public RestaurantTableObject preferredTable;
    public RestaurantSelfServiceStationObject selfServiceStation;
    public RestaurantEntranceExitObject entranceExit;

    [Header("Order")]
    public RestaurantOrder order;
    public bool wasServed;
    public bool IsSatisfied { get; private set; }
    public bool IsUpset { get; private set; }
    private int wrongDishCount;
    [Range(0f, 1f)] public float saladChance = 0.5f;
    [Range(0f, 1f)] public float drinkChance = 0.5f;
    public float tableCheckInterval = 0.5f;
    public float patienceDuration = 20f;
    [Range(0f, 1f)] public float patienceDecayMultiplier = 0.1f;
    [SerializeField] private RestaurantSelfServiceChoice selectedSelfService;
    [SerializeField] private RestaurantSelfServiceChoice collectedSelfService;
    private RestaurantSelfServiceChoice currentSelfServiceItem;
    public RestaurantSelfServiceChoice SelectedSelfService { get { return selectedSelfService; } }
    public RestaurantSelfServiceChoice CollectedSelfService { get { return collectedSelfService; } }
    public float moveSpeed = 2f;
    public float moveStoppingDistance = 0.04f;

    [Header("Runtime Debug")]
    public RestaurantCustomerState state = RestaurantCustomerState.Spawned;
    [SerializeField, Range(0f, 1f)] private float patience01 = 1f;
    [SerializeField, Range(0f, 1f)] private float eatingProgress01;
    [SerializeField, Range(0f, 1f)] private float selfServiceProgress01;
    [SerializeField] private bool hasRecordedResult;
    [SerializeField] private bool isLeaving;

    public string ProgressLabel
    {
        get
        {
            if (state == RestaurantCustomerState.Eating)
            {
                return "用餐 " + Mathf.RoundToInt(eatingProgress01 * 100f) + "%";
            }

            if (state == RestaurantCustomerState.SelfService)
            {
                return (currentSelfServiceItem == RestaurantSelfServiceChoice.Salad ? "取沙拉 " : "取飲料 ") + Mathf.RoundToInt(selfServiceProgress01 * 100f) + "%";
            }

            if (IsWaitingState())
            {
                return "耐心 " + Mathf.RoundToInt(patience01 * 100f) + "%";
            }

            return GetStateLabel(state) + " " + Mathf.RoundToInt(Progress01 * 100f) + "%";
        }
    }

    public float Progress01
    {
        get
        {
            if (state == RestaurantCustomerState.Eating)
            {
                return eatingProgress01;
            }

            if (state == RestaurantCustomerState.SelfService)
            {
                return selfServiceProgress01;
            }

            if (IsWaitingState())
            {
                return patience01;
            }

            return state == RestaurantCustomerState.Leaving ? 0f : 1f;
        }
    }

    private void Awake()
    {
        if (string.IsNullOrEmpty(customerId))
        {
            customerId = name;
        }
    }

    private void Start()
    {
        EnterRestaurant();
    }

    private void Update()
    {
        UpdatePatience();
    }

    public void EnterRestaurant()
    {
        StartCoroutine(EnterRestaurantRoutine());
    }

    private IEnumerator EnterRestaurantRoutine()
    {
        SetState(RestaurantCustomerState.FindingSeat);

        if (preferredTable == null)
        {
            LeaveRestaurant();
            yield break;
        }

        if (entranceExit != null)
        {
            transform.position = entranceExit.GetUsePosition();
        }

        if (preferredTable.IsDirty())
        {
            SetState(RestaurantCustomerState.WaitingTableClean);
            StartCoroutine(WaitForCleanTableRoutine());
            yield break;
        }

        TrySeatAtPreferredTable();
    }

    public void QueueAtCounter()
    {
        if (counter == null)
        {
            return;
        }

        EnsureOrder();
        SetState(RestaurantCustomerState.WaitingOrder);
        counter.EnqueueCustomer(this);
    }

    public void OnOrderTaken(RestaurantTableObject table)
    {
        if (table != null && table.SeatCustomer(this))
        {
            preferredTable = table;
            SetState(RestaurantCustomerState.WaitingFood);
            StartCoroutine(MoveToPosition(table.transform.position + new Vector3(0f, -0.7f, 0f)));
            return;
        }

        SetState(RestaurantCustomerState.Leaving);
    }

    public void OnOrderTakenAtTable(RestaurantTableObject table)
    {
        EnsureOrder();

        selectedSelfService = RestaurantSelfServiceChoice.None;
        collectedSelfService = RestaurantSelfServiceChoice.None;
        if (Random.value < saladChance) selectedSelfService |= RestaurantSelfServiceChoice.Salad;
        if (Random.value < drinkChance) selectedSelfService |= RestaurantSelfServiceChoice.Drink;
        if (selectedSelfService != RestaurantSelfServiceChoice.None && selfServiceStation != null)
        {
            StartCoroutine(SelfServiceRoutine(table));
            return;
        }

        SetState(RestaurantCustomerState.WaitingFood);
        table.StartWaitingFood();
    }

    public void OnWrongDish()
    {
        wrongDishCount++;
        IsUpset = true;
    }

    public void OnFoodServed()
    {
        wasServed = true;
        IsSatisfied = true;
        IsUpset = false;
        SetState(RestaurantCustomerState.Eating);
        eatingProgress01 = 0f;
    }

    public void LeaveRestaurant()
    {
        if (isLeaving)
        {
            return;
        }

        isLeaving = true;
        StopAllCoroutines();
        if (preferredTable != null) preferredTable.ReleaseCustomer(this);

        if (!hasRecordedResult && RestaurantGameManager.Instance != null)
        {
            if (wasServed)
            {
                RestaurantGameManager.Instance.RecordCustomerServed(this);
            }
            else
            {
                RestaurantGameManager.Instance.RecordCustomerLeft();
            }

            hasRecordedResult = true;
        }

        SetState(RestaurantCustomerState.Leaving);
        StartCoroutine(LeaveRestaurantRoutine());
    }

    public void SetEatingProgress(float progress01)
    {
        eatingProgress01 = Mathf.Clamp01(progress01);
    }

    public RestaurantCustomerScore BuildScore()
    {
        RestaurantCustomerScore score = new RestaurantCustomerScore();
        score.customerId = customerId;
        score.serviceScore = 10;
        score.foodScore = order != null ? order.FoodScore : 0;
        score.bonusScore = wasServed ? 3 : 0;
        score.penaltyScore = (wasServed ? 0 : 10) + 2 * wrongDishCount;
        return score;
    }

    private IEnumerator WaitForCleanTableRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(Mathf.Max(0.1f, tableCheckInterval));
        while (preferredTable != null && !preferredTable.CanSeatCustomer())
        {
            yield return wait;
        }

        TrySeatAtPreferredTable();
    }

    private void TrySeatAtPreferredTable()
    {
        if (preferredTable != null && preferredTable.CanSeatCustomer())
        {
            StartCoroutine(MoveToTableAndSeatRoutine(preferredTable));
            return;
        }

        LeaveRestaurant();
    }

    private IEnumerator MoveToTableAndSeatRoutine(RestaurantTableObject table)
    {
        if (table == null)
        {
            LeaveRestaurant();
            yield break;
        }

        yield return MoveToPosition(table.transform.position + new Vector3(0f, -0.7f, 0f));

        if (table.SeatCustomer(this))
        {
            preferredTable = table;
            SetState(RestaurantCustomerState.WaitingOrder);
            yield break;
        }

        LeaveRestaurant();
    }

    private IEnumerator SelfServiceRoutine(RestaurantTableObject table)
    {
        SetState(RestaurantCustomerState.SelfService);
        Vector3 tablePosition = transform.position;
        if ((selectedSelfService & RestaurantSelfServiceChoice.Salad) != 0)
            yield return TakeSelfServiceItem(RestaurantSelfServiceChoice.Salad);
        if ((selectedSelfService & RestaurantSelfServiceChoice.Drink) != 0)
            yield return TakeSelfServiceItem(RestaurantSelfServiceChoice.Drink);
        yield return MoveToPosition(tablePosition);
        if (table == null || isLeaving) yield break;
        SetState(RestaurantCustomerState.WaitingFood);
        table.StartWaitingFood();
    }

    private IEnumerator TakeSelfServiceItem(RestaurantSelfServiceChoice item)
    {
        if (selfServiceStation == null) yield break;
        currentSelfServiceItem = item;
        selfServiceProgress01 = 0f;
        yield return MoveToPosition(selfServiceStation.GetUsePosition(item));
        if (selfServiceStation == null) yield break;
        selfServiceStation.BeginUse(item);
        float duration = Mathf.Max(0.1f, selfServiceStation.useDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (selfServiceStation == null) yield break;
            elapsed += Time.deltaTime;
            selfServiceProgress01 = Mathf.Clamp01(elapsed / duration);
            selfServiceStation.SetUseProgress(selfServiceProgress01);
            yield return null;
        }
        selfServiceStation.EndUse();
        collectedSelfService |= item;
    }
    private IEnumerator LeaveRestaurantRoutine()
    {
        if (entranceExit != null)
        {
            yield return MoveToPosition(entranceExit.GetUsePosition());
        }

        gameObject.SetActive(false);
    }

    private IEnumerator MoveToPosition(Vector3 target)
    {
        while (Vector3.Distance(transform.position, target) > moveStoppingDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                Mathf.Max(0.1f, moveSpeed) * Time.deltaTime);
            yield return null;
        }

        transform.position = target;
    }

    private void SetState(RestaurantCustomerState nextState)
    {
        if (state == nextState)
        {
            return;
        }

        state = nextState;

        if (IsWaitingState())
        {
            patience01 = 1f;
        }
    }

    private void UpdatePatience()
    {
        if (!IsWaitingState() || patienceDuration <= 0f)
        {
            return;
        }

        patience01 = Mathf.Clamp01(patience01 - (Time.deltaTime * Mathf.Max(0f, patienceDecayMultiplier) / patienceDuration));
        if (patience01 <= 0f && state != RestaurantCustomerState.Leaving)
        {
            IsUpset = true;
            LeaveRestaurant();
        }
    }

    private bool IsWaitingState()
    {
        return state == RestaurantCustomerState.WaitingTableClean ||
               state == RestaurantCustomerState.WaitingOrder ||
               state == RestaurantCustomerState.WaitingFood;
    }

    private void EnsureOrder()
    {
        if (order == null || order.dishes.Count == 0)
        {
            order = RestaurantMenuCatalog.GenerateOrder(customerId);
        }
    }

    private static string GetStateLabel(RestaurantCustomerState state)
    {
        switch (state)
        {
            case RestaurantCustomerState.Spawned:
                return "剛進場";
            case RestaurantCustomerState.FindingSeat:
                return "找位子";
            case RestaurantCustomerState.WaitingTableClean:
                return "等清桌";
            case RestaurantCustomerState.WaitingOrder:
                return "等點餐";
            case RestaurantCustomerState.SelfService:
                return "使用自助吧";
            case RestaurantCustomerState.WaitingFood:
                return "等送餐";
            case RestaurantCustomerState.Eating:
                return "用餐中";
            case RestaurantCustomerState.Leaving:
                return "離場";
            default:
                return state.ToString();
        }
    }
}
