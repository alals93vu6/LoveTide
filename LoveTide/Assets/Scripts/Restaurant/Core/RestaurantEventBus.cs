public class RestaurantEventBus
{
    public void Publish(RestaurantEventData eventData)
    {
        Project.EventBus.DynamicPost(eventData);
    }
}
