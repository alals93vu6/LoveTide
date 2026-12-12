using System.Collections.Generic;
using UnityEngine;

public enum RestaurantKitchenOrderState { Queued, Cooking, Ready, Carried, Delivered, Cancelled }

[System.Serializable]
public class RestaurantKitchenOrder
{
    public RestaurantTableObject table;
    public RestaurantOrder order;
    public RestaurantKitchenOrderState state;
    public float progress;
    public RestaurantCharacterActor carrier;
    internal readonly List<RestaurantDishDefinition> pendingDishes = new List<RestaurantDishDefinition>();
    internal int carriedIndex = -1;
    public RestaurantDishDefinition CarriedDish { get; internal set; }
    public int RemainingDishCount => pendingDishes.Count;
}

public class RestaurantKitchenObject : MonoBehaviour, IRestaurantProgressSource
{
    public Transform submitPoint;
    public Transform pickupPoint;
    public float cookSecondsPerDish = 1.5f;
    public float interactionDistance = 0.4f;
    public int pickupCapacity = 5;
    public readonly List<RestaurantKitchenOrder> orders = new List<RestaurantKitchenOrder>();
    public Vector3 SubmitPosition { get { return submitPoint != null ? submitPoint.position : transform.position; } }
    public Vector3 PickupPosition { get { return pickupPoint != null ? pickupPoint.position : transform.position; } }
    public float Progress01 { get { var item = orders.Find(o => o.state == RestaurantKitchenOrderState.Cooking); return item == null ? 0f : item.progress; } }
    public string ProgressLabel { get { return "製作 " + Mathf.RoundToInt(Progress01 * 100) + "% / 待取 " + ReadyDishCount; } }
    public int ReadyDishCount
    {
        get
        {
            int count = 0;
            foreach (var item in orders) if (item.state == RestaurantKitchenOrderState.Ready) count += item.RemainingDishCount;
            return count;
        }
    }

    public bool IsNear(RestaurantCharacterActor actor, Vector3 position)
    {
        if (actor == null) return false;
        Vector3 delta = actor.transform.position - position;
        float distance = actor.movementPlane == RestaurantMovementPlane.XZ
            ? new Vector2(delta.x, delta.z).magnitude : new Vector2(delta.x, delta.y).magnitude;
        return distance <= Mathf.Max(0.05f, interactionDistance);
    }

    public RestaurantKitchenOrder Submit(RestaurantTableObject table, RestaurantCharacterActor actor)
    {
        if (!isActiveAndEnabled || table == null || !table.HasDeliveryDemand || !IsNear(actor, SubmitPosition)) return null;
        var existing = orders.Find(o => o.table == table && o.order == table.CurrentOrder &&
            o.state != RestaurantKitchenOrderState.Cancelled && o.state != RestaurantKitchenOrderState.Delivered);
        if (existing != null) return existing;
        var ticket = new RestaurantKitchenOrder { table = table, order = table.CurrentOrder, state = RestaurantKitchenOrderState.Queued };
        ticket.pendingDishes.AddRange(ticket.order.dishes);
        orders.Add(ticket);
        return ticket;
    }

    public bool Pickup(RestaurantKitchenOrder ticket, RestaurantCharacterActor actor, int dishIndex = 0)
    {
        if (!isActiveAndEnabled || ticket == null || !orders.Contains(ticket) ||
            dishIndex < 0 || dishIndex >= ticket.RemainingDishCount ||
            ticket.state != RestaurantKitchenOrderState.Ready || actor == null || actor.HasCarryItem ||
            !IsNear(actor, PickupPosition)) return false;
        ticket.carriedIndex = dishIndex;
        ticket.CarriedDish = ticket.pendingDishes[dishIndex];
        ticket.carrier = actor;
        ticket.state = RestaurantKitchenOrderState.Carried;
        actor.SetCarryItem(RestaurantCarryItemType.Dish);
        return true;
    }

    public bool CanServe(RestaurantKitchenOrder ticket, RestaurantTableObject table, RestaurantCharacterActor actor)
    {
        return ticket != null && orders.Contains(ticket) && ticket.carriedIndex >= 0 &&
            ticket.carriedIndex < ticket.RemainingDishCount && ticket.table == table && ticket.order == table.CurrentOrder &&
            ticket.state == RestaurantKitchenOrderState.Carried && ticket.carrier == actor &&
            actor != null && actor.CurrentCarryItem == RestaurantCarryItemType.Dish;
    }

    public bool ServePlate(RestaurantKitchenOrder ticket, RestaurantTableObject table, RestaurantCharacterActor actor)
    {
        if (!CanServe(ticket, table, actor) ||
            !IsNear(actor, table.interactionPoint != null ? table.interactionPoint.Position : table.transform.position))
            return false;

        var expected = ticket.pendingDishes[ticket.carriedIndex];
        bool matches = ticket.CarriedDish != null && ticket.CarriedDish.dishType == expected.dishType;
        if (matches) ticket.pendingDishes.RemoveAt(ticket.carriedIndex);
        ClearCarrier(ticket);
        ticket.state = ticket.RemainingDishCount == 0 ? RestaurantKitchenOrderState.Delivered : RestaurantKitchenOrderState.Ready;
        return matches;
    }

    public void Cancel(RestaurantKitchenOrder ticket)
    {
        if (ticket == null || ticket.state == RestaurantKitchenOrderState.Delivered) return;
        ClearCarrier(ticket);
        ticket.state = RestaurantKitchenOrderState.Cancelled;
    }

    public void Return(RestaurantKitchenOrder ticket, RestaurantCharacterActor actor)
    {
        if (ticket == null || ticket.state != RestaurantKitchenOrderState.Carried || ticket.carrier != actor) return;
        ClearCarrier(ticket);
        // A returned dish waits for outlet capacity; another worker must physically collect it.
        ticket.progress = 1f;
        ticket.state = RestaurantKitchenOrderState.Queued;
    }

    private void ClearCarrier(RestaurantKitchenOrder ticket)
    {
        if (ticket.carrier != null) ticket.carrier.ClearCarryItem();
        ticket.carrier = null;
        ticket.carriedIndex = -1;
        ticket.CarriedDish = null;
    }

    private void Update()
    {
        var manager = RestaurantGameManager.Instance;
        if (manager == null || manager.CurrentPhase == RestaurantGamePhase.Settlement) return;
        foreach (var ticket in orders)
            if (ticket.state != RestaurantKitchenOrderState.Delivered && ticket.state != RestaurantKitchenOrderState.Cancelled &&
                (ticket.table == null || !ticket.table.isActiveAndEnabled || !ticket.table.HasDeliveryDemand || ticket.table.CurrentOrder != ticket.order)) Cancel(ticket);
        var cooking = orders.Find(o => o.state == RestaurantKitchenOrderState.Cooking);
        if (cooking == null)
        {
            cooking = orders.Find(o => o.state == RestaurantKitchenOrderState.Queued);
            if (cooking == null) return;
            cooking.state = RestaurantKitchenOrderState.Cooking;
        }
        cooking.progress = Mathf.Min(1f, cooking.progress + Time.deltaTime /
            Mathf.Max(0.1f, cookSecondsPerDish * cooking.order.dishes.Count));
        if (cooking.progress >= 1f && ReadyDishCount + cooking.RemainingDishCount <= Mathf.Max(1, pickupCapacity))
            cooking.state = RestaurantKitchenOrderState.Ready;
    }

    private void OnDisable()
    {
        foreach (var ticket in orders) Cancel(ticket);
    }
}
