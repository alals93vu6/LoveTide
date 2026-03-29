using UnityEngine;

public class OnQuitState : IState
{
    private float quitTime;

    public void OnEnterState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.animatorCtrl.SetGlobalState(GlobalSexyState.Exit);
        player.animatorCtrl.StopAllInteractions();
        if (player.speedCtrl != null)
        {
            if (player.isHand && player.speedCtrl.Length > 1)
            {
                player.speedCtrl[1].value = 0f;
            }
            else if (!player.isHand && player.speedCtrl.Length > 2)
            {
                player.speedCtrl[2].value = 0f;
            }
        }

        quitTime = 0f;
    }

    public void OnStayState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        quitTime += Time.deltaTime;
        if (quitTime >= 1.5f)
        {
            player.ChangeState(new IdleState());
        }
    }

    public void OnExitState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.isHand = false;
        player.isEnter = false;
        player.animatorCtrl.SetGlobalState(GlobalSexyState.Idle);
    }
}
