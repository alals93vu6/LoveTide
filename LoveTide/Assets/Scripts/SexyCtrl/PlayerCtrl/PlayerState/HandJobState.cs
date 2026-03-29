public class HandJobState : IState
{
    public void OnEnterState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.animatorCtrl.SetGlobalState(GlobalSexyState.Loop);
        player.UICtrl.SetButtonDisplay(1);
        player.UICtrl.SetButtonLimitation(2, true);
        player.UICtrl.SetSliderLimitation(true);
    }

    public void OnStayState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.OrgasmDetected();
    }

    public void OnExitState(object action)
    {
        var player = (PlayerActor_Sexy)action;
        player.UICtrl.SetButtonLimitation(2, false);
        player.UICtrl.SetSliderLimitation(false);
    }
}
