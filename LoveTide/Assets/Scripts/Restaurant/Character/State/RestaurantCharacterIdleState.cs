public class RestaurantCharacterIdleState : IRestaurantCharacterState
{
    public RestaurantCharacterStateId StateId { get { return RestaurantCharacterStateId.Idle; } }

    public void OnEnter(RestaurantCharacterActor actor)
    {
        actor.SetMovementEnabled(false);
    }

    public void OnUpdate(RestaurantCharacterActor actor)
    {
        if (actor.IsTaskRunning)
        {
            actor.ChangeState(new RestaurantCharacterTaskState());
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
    }

    public void OnExit(RestaurantCharacterActor actor)
    {
    }
}

