public interface IRestaurantCharacterState
{
    RestaurantCharacterStateId StateId { get; }
    void OnEnter(RestaurantCharacterActor actor);
    void OnUpdate(RestaurantCharacterActor actor);
    void OnExit(RestaurantCharacterActor actor);
}

