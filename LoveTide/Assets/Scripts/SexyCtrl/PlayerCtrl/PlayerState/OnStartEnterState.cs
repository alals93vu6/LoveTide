using UnityEngine;

public class OnStartEnterState : IState
{
    private float passTime;

    public void OnEnterState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.isEnter = true;
        player.animatorCtrl.SetGlobalState(GlobalSexyState.Enter);
        passTime = 0f;
    }

    public void OnStayState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        passTime += Time.deltaTime;
        if (passTime >= 1.5f)
        {
            if (player.isHand)
            {
                player.ChangeState(new HandJobState());
            }
            else
            {
                player.ChangeState(new ThrustingState());
            }
        }
    }

    public void OnExitState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.nowSlider = player.isHand ? 1 : 2;
    }
}
