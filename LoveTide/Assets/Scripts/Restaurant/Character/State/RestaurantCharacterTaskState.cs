public class RestaurantCharacterTaskState : IRestaurantCharacterState
{
    public RestaurantCharacterStateId StateId { get { return RestaurantCharacterStateId.Task; } }

    public void OnEnter(RestaurantCharacterActor actor)
    {
        actor.SetMovementEnabled(false);
    }

    public void OnUpdate(RestaurantCharacterActor actor)
    {
        if (actor.IsTaskRunning)
        {
            return;
        }

        if (actor.HasCarryItem)
        {
            actor.ChangeState(new RestaurantCharacterCarryState());
            return;
        }

        if (actor.HasMoveInput)
        {
            actor.ChangeState(new RestaurantCharacterWalkState());
        }
        else
        {
            actor.ChangeState(new RestaurantCharacterIdleState());
        }
    }

    public void OnExit(RestaurantCharacterActor actor)
    {
    }
}

