public class RestaurantCharacterCarryState : IRestaurantCharacterState
{
    public RestaurantCharacterStateId StateId { get { return RestaurantCharacterStateId.Carry; } }

    public void OnEnter(RestaurantCharacterActor actor)
    {
        actor.SetMovementEnabled(true);
        actor.SetMoveSpeedMultiplier(actor.carryMoveSpeedMultiplier);
    }

    public void OnUpdate(RestaurantCharacterActor actor)
    {
        if (actor.IsTaskRunning)
        {
            actor.ChangeState(new RestaurantCharacterTaskState());
            return;
        }

        if (!actor.HasCarryItem)
        {
            if (actor.HasMoveInput)
            {
                actor.ChangeState(new RestaurantCharacterWalkState());
            }
            else
            {
                actor.ChangeState(new RestaurantCharacterIdleState());
            }
        }
    }

    public void OnExit(RestaurantCharacterActor actor)
    {
        actor.SetMoveSpeedMultiplier(1f);
    }
}

