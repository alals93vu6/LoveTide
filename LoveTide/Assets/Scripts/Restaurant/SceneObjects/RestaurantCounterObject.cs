using System.Collections.Generic;
using UnityEngine;

public class RestaurantCounterObject : RestaurantTaskSourceObject
{
    [Header("Counter State")]
    public RestaurantTableObject defaultTable;

    [Header("Runtime Debug")]
    [SerializeField] private List<RestaurantCustomerAgent> queue = new List<RestaurantCustomerAgent>();

    protected override void OnEnable()
    {
    }

    protected override void Start()
    {
    }

    public void EnqueueCustomer(RestaurantCustomerAgent customer)
    {
        if (customer == null || queue.Contains(customer))
        {
            return;
        }

        queue.Add(customer);
        objectState = RestaurantInteractableState.Ready;
        actionType = RestaurantInteractionActionType.Order;
        basePriority = 85f;
        urgency = Mathf.Min(100f, 20f + queue.Count * 10f);
        ReportTaskNeed();
    }

    public override bool CanInteract(RestaurantCharacterActor actor)
    {
        return queue.Count > 0 && base.CanInteract(actor);
    }

    public override void CompleteInteraction(RestaurantCharacterActor actor)
    {
        if (queue.Count <= 0 || !CanInteract(actor))
        {
            return;
        }

        RestaurantCustomerAgent customer = queue[0];
        base.CompleteInteraction(actor);
        queue.RemoveAt(0);

        RestaurantTableObject table = customer != null ? customer.preferredTable : null;
        if (table == null)
        {
            table = defaultTable;
        }

        if (customer != null)
        {
            customer.OnOrderTaken(table);
        }

        activeTask = null;
        if (queue.Count > 0)
        {
            ReportTaskNeed();
        }
    }
}
