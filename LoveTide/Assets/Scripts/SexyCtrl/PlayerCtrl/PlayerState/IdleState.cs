using UnityEngine;

public class IdleState : IState
{
    public void OnEnterState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.isEnter = false;
        player.isHand = false;
        player.StopAllActor();
        player.animatorCtrl.SetGlobalState(GlobalSexyState.Idle);
        player.UICtrl.SetButtonDisplay(0);
        player.UICtrl.SetButtonLimitation(1, true);
        player.UICtrl.SetSliderLimitation(true);
        player.nowSlider = 0;
        player.motionSpeed = 0f;
    }

    public void OnStayState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.OrgasmDetected();
    }

    public void OnExitState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.animatorCtrl.StopAllInteractions();
        player.UICtrl.SetButtonLimitation(1, false);
        player.UICtrl.SetSliderLimitation(false);
        if (player.speedCtrl != null && player.speedCtrl.Length > 0)
        {
            player.speedCtrl[0].value = 0f;
        }
    }
}
