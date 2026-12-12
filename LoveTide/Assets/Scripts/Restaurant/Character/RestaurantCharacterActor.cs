using UnityEngine;

public enum RestaurantMovementPlane
{
    XY,
    XZ
}

public class RestaurantCharacterActor : MonoBehaviour
{
    [Header("Identity")]
    public string actorId;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float carryMoveSpeedMultiplier = 0.85f;
    public RestaurantMovementPlane movementPlane = RestaurantMovementPlane.XY;

    [Header("Runtime Debug")]
    [SerializeField] private RestaurantCharacterStateId currentStateId;
    [SerializeField] private RestaurantCarryItemType currentCarryItem;
    [SerializeField] private RestaurantInteractionActionType currentActionType;
    [SerializeField] private Vector2 moveInput;
    [SerializeField] private bool isMovementEnabled;
    [SerializeField] private bool isTaskRunning;

    private IRestaurantCharacterState currentState;
    private Rigidbody2D cachedRigidbody2D;
    private RestaurantInteractableObject currentTaskSource;
    private float moveSpeedMultiplier = 1f;

    public string ActorId { get { return actorId; } }
    public RestaurantCharacterStateId CurrentStateId { get { return currentStateId; } }
    public RestaurantCarryItemType CurrentCarryItem { get { return currentCarryItem; } }
    public RestaurantInteractionActionType CurrentActionType { get { return currentActionType; } }
    public bool HasCarryItem { get { return currentCarryItem != RestaurantCarryItemType.None; } }
    public bool HasMoveInput { get { return moveInput.sqrMagnitude > 0.0001f; } }
    public bool IsTaskRunning { get { return isTaskRunning; } }
    public Vector2 MoveInput { get { return moveInput; } }

    private void Awake()
    {
        if (string.IsNullOrEmpty(actorId))
        {
            actorId = name;
        }

        cachedRigidbody2D = GetComponent<Rigidbody2D>();
        ChangeState(new RestaurantCharacterIdleState());
    }

    private void Update()
    {
        if (currentState != null)
        {
            currentState.OnUpdate(this);
        }
    }

    private void FixedUpdate()
    {
        ApplyMovement();
    }

    public void ChangeState(IRestaurantCharacterState nextState)
    {
        if (nextState == null)
        {
            return;
        }

        if (currentState != null && currentState.StateId == nextState.StateId)
        {
            return;
        }

        if (currentState != null)
        {
            currentState.OnExit(this);
        }

        currentState = nextState;
        currentStateId = nextState.StateId;
        currentState.OnEnter(this);
    }

    public void SetMoveInput(Vector2 input)
    {
        moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    public void SetCarryItem(RestaurantCarryItemType itemType)
    {
        currentCarryItem = itemType;
    }

    public void ClearCarryItem()
    {
        currentCarryItem = RestaurantCarryItemType.None;
    }

    public void StartTask(RestaurantInteractionActionType actionType, RestaurantInteractableObject taskSource)
    {
        currentActionType = actionType;
        currentTaskSource = taskSource;
        isTaskRunning = true;
    }

    public void CompleteTask()
    {
        if (currentTaskSource != null)
        {
            currentTaskSource.CompleteInteraction(this);
        }

        currentActionType = RestaurantInteractionActionType.None;
        currentTaskSource = null;
        isTaskRunning = false;
    }

    public void CancelTask()
    {
        currentActionType = RestaurantInteractionActionType.None;
        currentTaskSource = null;
        isTaskRunning = false;
    }

    public void SetMovementEnabled(bool isEnabled)
    {
        isMovementEnabled = isEnabled;
    }

    public void SetMoveSpeedMultiplier(float multiplier)
    {
        moveSpeedMultiplier = Mathf.Max(0f, multiplier);
    }

    private void ApplyMovement()
    {
        Vector2 velocity = Vector2.zero;

        if (isMovementEnabled && HasMoveInput)
        {
            velocity = moveInput.normalized * moveSpeed * moveSpeedMultiplier;
        }

        if (cachedRigidbody2D != null)
        {
            cachedRigidbody2D.linearVelocity = velocity;
            return;
        }

        Vector3 delta;
        if (movementPlane == RestaurantMovementPlane.XZ)
        {
            delta = new Vector3(velocity.x, 0f, velocity.y) * Time.fixedDeltaTime;
        }
        else
        {
            delta = new Vector3(velocity.x, velocity.y, 0f) * Time.fixedDeltaTime;
        }

        transform.position += delta;
    }
}
