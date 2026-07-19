using UnityEngine;

public static class RestaurantMenuCatalog
{
    private static readonly RestaurantDishDefinition[] DefaultDishes =
    {
        new RestaurantDishDefinition(RestaurantDishType.Starter, "Starter", 8),
        new RestaurantDishDefinition(RestaurantDishType.MainCourse, "Main Course", 15),
        new RestaurantDishDefinition(RestaurantDishType.Dessert, "Dessert", 10),
        new RestaurantDishDefinition(RestaurantDishType.Beverage, "Beverage", 5)
    };

    public static RestaurantOrder GenerateOrder(string customerId)
    {
        RestaurantOrder order = new RestaurantOrder();
        order.orderId = "Order_" + customerId;

        int dishCount = Random.value < 0.2f ? 2 : 1;
        for (int i = 0; i < dishCount; i++)
        {
            int index = Random.Range(0, DefaultDishes.Length);
            order.dishes.Add(DefaultDishes[index]);
        }

        return order;
    }
}
