using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RestaurantStaffProfile
{
    public string displayName = "Staff";
    public RestaurantStaffSpecialty specialty = RestaurantStaffSpecialty.Balanced;
    public float moveSpeedMultiplier = 1f;
    public float actionDuration = 1.5f;
    public List<RestaurantStaffTaskWeight> taskWeights = new List<RestaurantStaffTaskWeight>();

    public float GetTaskWeight(RestaurantTaskType taskType)
    {
        float defaultWeight = GetRoleWeight(taskType);
        if (defaultWeight <= 0f) return 0f;
        for (int i = 0; i < taskWeights.Count; i++)
        {
            if (taskWeights[i].taskType == taskType)
            {
                return Mathf.Max(0f, taskWeights[i].weight);
            }
        }

        return defaultWeight;
    }

    private float GetRoleWeight(RestaurantTaskType taskType)
    {
        switch (specialty)
        {
            case RestaurantStaffSpecialty.Counter:
                return taskType == RestaurantTaskType.TakeOrder ||
                       taskType == RestaurantTaskType.SubmitOrder ? 1.4f : 0f;
            case RestaurantStaffSpecialty.Service:
                return taskType == RestaurantTaskType.PickupFood ||
                       taskType == RestaurantTaskType.ServeFood ||
                       taskType == RestaurantTaskType.CleanTable ||
                       taskType == RestaurantTaskType.WashDirtyDish ? 1.4f : 0f;
            case RestaurantStaffSpecialty.Restock:
                return taskType == RestaurantTaskType.RestockCutlery ||
                       taskType == RestaurantTaskType.RestockDrink ||
                       taskType == RestaurantTaskType.RestockSalad ? 1.4f : 0f;
            case RestaurantStaffSpecialty.Cleaning:
                return taskType == RestaurantTaskType.CleanTable ||
                       taskType == RestaurantTaskType.WashDirtyDish ? 1.4f : 0f;
            default:
                return 1f;
        }
    }
}
