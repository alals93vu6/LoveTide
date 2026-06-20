using UnityEngine;

[RequireComponent(typeof(RestaurantCharacterActor))]
public class RestaurantPlayerController : MonoBehaviour
{
    [Header("Input")]
    public KeyCode taskKey = KeyCode.E;
    public KeyCode cancelTaskKey = KeyCode.Escape;
    public KeyCode clearCarryKey = KeyCode.Q;

    [Header("Debug Carry Hotkeys")]
    public bool enableDebugCarryHotkeys = true;
    public KeyCode dishKey = KeyCode.Alpha1;
    public KeyCode dirtyDishKey = KeyCode.Alpha2;
    public KeyCode cutlerySupplyKey = KeyCode.Alpha3;
    public KeyCode drinkSupplyKey = KeyCode.Alpha4;
    public KeyCode saladSupplyKey = KeyCode.Alpha5;

    private RestaurantCharacterActor actor;
    private RestaurantInteractionDetector interactionDetector;

    private void Awake()
    {
        actor = GetComponent<RestaurantCharacterActor>();
        interactionDetector = GetComponent<RestaurantInteractionDetector>();
    }

    private void Update()
    {
        UpdateMovementInput();
        UpdateTaskInput();
        UpdateCarryDebugInput();
    }

    private void UpdateMovementInput()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        actor.SetMoveInput(input);
    }

    private void UpdateTaskInput()
    {
        if (Input.GetKeyDown(taskKey))
        {
            if (actor.IsTaskRunning)
            {
                actor.CompleteTask();
            }
            else
            {
                if (interactionDetector == null || !interactionDetector.TryInteract())
                {
                    Debug.Log("No restaurant interactable target.");
                }
            }
        }

        if (Input.GetKeyDown(cancelTaskKey))
        {
            actor.CancelTask();
        }
    }

    private void UpdateCarryDebugInput()
    {
        if (!enableDebugCarryHotkeys)
        {
            return;
        }

        if (Input.GetKeyDown(clearCarryKey))
        {
            actor.ClearCarryItem();
        }

        if (Input.GetKeyDown(dishKey))
        {
            actor.SetCarryItem(RestaurantCarryItemType.Dish);
        }
        else if (Input.GetKeyDown(dirtyDishKey))
        {
            actor.SetCarryItem(RestaurantCarryItemType.DirtyDish);
        }
        else if (Input.GetKeyDown(cutlerySupplyKey))
        {
            actor.SetCarryItem(RestaurantCarryItemType.CutlerySupply);
        }
        else if (Input.GetKeyDown(drinkSupplyKey))
        {
            actor.SetCarryItem(RestaurantCarryItemType.DrinkSupply);
        }
        else if (Input.GetKeyDown(saladSupplyKey))
        {
            actor.SetCarryItem(RestaurantCarryItemType.SaladSupply);
        }
    }
}
