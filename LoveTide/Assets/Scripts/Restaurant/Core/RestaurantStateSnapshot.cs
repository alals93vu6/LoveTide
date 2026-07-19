using System.Collections.Generic;

public class RestaurantStateSnapshot
{
    public RestaurantGamePhase phase = RestaurantGamePhase.Setup;
    public readonly List<RestaurantTask> openTasks = new List<RestaurantTask>();
    public readonly List<RestaurantTask> reservedTasks = new List<RestaurantTask>();
    public readonly List<RestaurantTask> completedTasks = new List<RestaurantTask>();
}
