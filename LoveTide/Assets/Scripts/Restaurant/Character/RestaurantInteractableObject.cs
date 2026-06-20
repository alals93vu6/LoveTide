using UnityEngine;

public enum RestaurantInteractableState
{
    Disabled,
    Ready,
    Busy,
    Empty,
    Full,
    Dirty,
    Clean
}

public class RestaurantInteractableObject : MonoBehaviour
{
    [Header("Interaction")]
    public string displayName = "Interactable";
    public RestaurantInteractionActionType actionType = RestaurantInteractionActionType.None;
    public RestaurantInteractableState objectState = RestaurantInteractableState.Ready;
    public RestaurantCarryItemType requiredCarryItem = RestaurantCarryItemType.None;
    public RestaurantCarryItemType resultCarryItem = RestaurantCarryItemType.None;
    public bool clearCarryItemOnComplete;

    [Header("Task")]
    public bool startsTask = true;

    public virtual bool CanInteract(RestaurantCharacterActor actor)
    {
        if (actor == null)
        {
            return false;
        }

        if (objectState == RestaurantInteractableState.Disabled ||
            objectState == RestaurantInteractableState.Busy)
        {
            return false;
        }

        if (requiredCarryItem != RestaurantCarryItemType.None &&
            actor.CurrentCarryItem != requiredCarryItem)
        {
            return false;
        }

        return true;
    }

    public virtual void Interact(RestaurantCharacterActor actor)
    {
        if (!CanInteract(actor))
        {
            return;
        }

        if (startsTask)
        {
            actor.StartTask(actionType, this);
        }
        else
        {
            CompleteInteraction(actor);
        }
    }

    public virtual void CompleteInteraction(RestaurantCharacterActor actor)
    {
        if (actor == null)
        {
            return;
        }

        if (clearCarryItemOnComplete)
        {
            actor.ClearCarryItem();
        }

        if (resultCarryItem != RestaurantCarryItemType.None)
        {
            actor.SetCarryItem(resultCarryItem);
        }
    }
}

