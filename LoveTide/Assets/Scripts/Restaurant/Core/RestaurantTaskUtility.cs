public static class RestaurantTaskUtility
{
    public static RestaurantTaskType FromActionType(RestaurantInteractionActionType actionType)
    {
        switch (actionType)
        {
            case RestaurantInteractionActionType.Order:
                return RestaurantTaskType.TakeOrder;
            case RestaurantInteractionActionType.SubmitOrder:
                return RestaurantTaskType.SubmitOrder;
            case RestaurantInteractionActionType.PickupDish:
                return RestaurantTaskType.PickupFood;
            case RestaurantInteractionActionType.ServeDish:
                return RestaurantTaskType.ServeFood;
            case RestaurantInteractionActionType.CleanTable:
                return RestaurantTaskType.CleanTable;
            case RestaurantInteractionActionType.WashDirtyDish:
                return RestaurantTaskType.WashDirtyDish;
            case RestaurantInteractionActionType.RestockCutlery:
                return RestaurantTaskType.RestockCutlery;
            case RestaurantInteractionActionType.RestockDrink:
                return RestaurantTaskType.RestockDrink;
            case RestaurantInteractionActionType.RestockSalad:
                return RestaurantTaskType.RestockSalad;
            case RestaurantInteractionActionType.Reception:
                return RestaurantTaskType.Reception;
            default:
                return RestaurantTaskType.None;
        }
    }
}
