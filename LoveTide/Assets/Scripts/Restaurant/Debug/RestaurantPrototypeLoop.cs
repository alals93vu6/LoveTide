using System.Collections;
using UnityEngine;

// Prototype-only demand generator; production spawning/inventory will replace this.
public class RestaurantPrototypeLoop : MonoBehaviour
{
    public float customerInterval = 2f;
    private int nextCustomerId = 2;

    private IEnumerator Start()
    {
        // Upgrade previously saved prototype scenes without leaving a free debug dish source.
        var legacyPickup = GameObject.Find("PickupDish_Task");
        if (legacyPickup != null) legacyPickup.SetActive(false);
        RestaurantPrototypeFactory.CreateKitchen();
        yield return null;
        RestaurantGameManager manager = RestaurantGameManager.Instance;
        if (manager == null) yield break;
        bool hasCounter = false;
        foreach (RestaurantStaffAIController staff in FindObjectsByType<RestaurantStaffAIController>(FindObjectsSortMode.None))
            hasCounter |= staff.profile.specialty == RestaurantStaffSpecialty.Counter || staff.profile.specialty == RestaurantStaffSpecialty.Balanced;
        if (!hasCounter)
            RestaurantPrototypeFactory.CreateStaff("Staff_Counter", new Vector2(-2f, 2f), RestaurantStaffSpecialty.Counter);
        manager.SetPhase(RestaurantGamePhase.Playing);
        RestaurantCustomerAgent customer = FindFirstObjectByType<RestaurantCustomerAgent>();
        RestaurantTableObject table = FindFirstObjectByType<RestaurantTableObject>();
        RestaurantSelfServiceStationObject bar = FindFirstObjectByType<RestaurantSelfServiceStationObject>();
        RestaurantEntranceExitObject entrance = FindFirstObjectByType<RestaurantEntranceExitObject>();
        while (manager != null && manager.CurrentPhase != RestaurantGamePhase.Settlement)
        {
            if ((customer == null || !customer.gameObject.activeSelf) && table != null && table.CanSeatCustomer())
            {
                yield return new WaitForSeconds(Mathf.Max(0.1f, customerInterval));
                if (manager.CurrentPhase == RestaurantGamePhase.Settlement) yield break;
                if (customer != null) Destroy(customer.gameObject);
                Vector2 position = entrance != null ? (Vector2)entrance.GetUsePosition() : Vector2.zero;
                customer = RestaurantPrototypeFactory.CreateCustomer("Customer_" + nextCustomerId++, position, null, table, bar, entrance);
                // Simulate demand per new customer, instead of repeatedly completing an already-full station.
                foreach (RestaurantTaskSourceObject source in FindObjectsByType<RestaurantTaskSourceObject>(FindObjectsSortMode.None))
                {
                    if (source.GetType() != typeof(RestaurantTaskSourceObject)) continue;
                    RestaurantTaskType type = RestaurantTaskUtility.FromActionType(source.actionType);
                    if (type != RestaurantTaskType.RestockCutlery && type != RestaurantTaskType.RestockDrink && type != RestaurantTaskType.RestockSalad) continue;
                    if (manager.TaskBoard.FindActiveTask(type, source.objectId) != null) continue;
                    source.objectState = RestaurantInteractableState.Empty;
                    source.ReportTaskNeed();
                    source.SetTaskProgress(0f);
                }
            }
            yield return new WaitForSeconds(0.25f);
        }
    }
}
