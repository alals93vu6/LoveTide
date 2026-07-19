[System.Serializable]
public class RestaurantDishDefinition
{
    public RestaurantDishType dishType;
    public string displayName;
    public int scoreValue;

    public RestaurantDishDefinition(RestaurantDishType dishType, string displayName, int scoreValue)
    {
        this.dishType = dishType;
        this.displayName = displayName;
        this.scoreValue = scoreValue;
    }
}
