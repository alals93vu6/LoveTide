public class RestaurantCharacterWalkState : IRestaurantCharacterState
{
    public RestaurantCharacterStateId StateId { get { return RestaurantCharacterStateId.Walk; } }

    public void OnEnter(RestaurantCharacterActor actor)
    {
        actor.SetMovementEnabled(true);
        actor.SetMoveSpeedMultiplier(1f);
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

        if (!actor.HasMoveInput)
        {
            actor.ChangeState(new RestaurantCharacterIdleState());
        }
    }

    public void OnExit(RestaurantCharacterActor actor)
    {
    }
}

