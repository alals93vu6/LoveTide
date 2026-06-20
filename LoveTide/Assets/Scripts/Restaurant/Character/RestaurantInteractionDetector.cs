using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RestaurantCharacterActor))]
public class RestaurantInteractionDetector : MonoBehaviour
{
    [Header("Runtime Debug")]
    [SerializeField] private RestaurantInteractableObject currentTarget;

    private readonly List<RestaurantInteractableObject> targets = new List<RestaurantInteractableObject>();
    private RestaurantCharacterActor actor;

    public RestaurantInteractableObject CurrentTarget { get { return currentTarget; } }

    private void Awake()
    {
        actor = GetComponent<RestaurantCharacterActor>();
    }

    private void Update()
    {
        RefreshCurrentTarget();
    }

    public bool TryInteract()
    {
        RefreshCurrentTarget();

        if (currentTarget == null || !currentTarget.CanInteract(actor))
        {
            return false;
        }

        currentTarget.Interact(actor);
        return true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        RestaurantInteractableObject target = other.GetComponent<RestaurantInteractableObject>();
        AddTarget(target);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        RestaurantInteractableObject target = other.GetComponent<RestaurantInteractableObject>();
        RemoveTarget(target);
    }

    private void OnTriggerEnter(Collider other)
    {
        RestaurantInteractableObject target = other.GetComponent<RestaurantInteractableObject>();
        AddTarget(target);
    }

    private void OnTriggerExit(Collider other)
    {
        RestaurantInteractableObject target = other.GetComponent<RestaurantInteractableObject>();
        RemoveTarget(target);
    }

    private void AddTarget(RestaurantInteractableObject target)
    {
        if (target != null && !targets.Contains(target))
        {
            targets.Add(target);
        }
    }

    private void RemoveTarget(RestaurantInteractableObject target)
    {
        if (target != null)
        {
            targets.Remove(target);
        }
    }

    private void RefreshCurrentTarget()
    {
        targets.RemoveAll(target => target == null || !target.CanInteract(actor));

        RestaurantInteractableObject nearest = null;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < targets.Count; i++)
        {
            float distance = Vector3.SqrMagnitude(targets[i].transform.position - transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = targets[i];
            }
        }

        currentTarget = nearest;
    }
}
