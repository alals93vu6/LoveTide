using System.Collections.Generic;

[System.Serializable]
public class RestaurantOrder
{
    public string orderId;
    public readonly List<RestaurantDishDefinition> dishes = new List<RestaurantDishDefinition>();

    public int FoodScore
    {
        get
        {
            int total = 0;
            for (int i = 0; i < dishes.Count; i++)
            {
                total += dishes[i].scoreValue;
            }

            return total;
        }
    }
}
