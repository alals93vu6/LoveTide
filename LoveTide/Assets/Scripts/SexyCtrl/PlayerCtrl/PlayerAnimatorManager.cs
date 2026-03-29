using UnityEngine;

public class PlayerAnimatorManager : MonoBehaviour
{
    [Header("Legacy Debug Controllers")]
    [SerializeField] public SexyCtrl_Head headCtrl;
    [SerializeField] public SexyCtrl_Body bodyCtrl;
    [SerializeField] public SexyCtrl_Chests leftChestsCtrl;
    [SerializeField] public SexyCtrl_Chests rightChestsCtrl;
    [SerializeField] public SexyCtrl_Hand leftHandCtrl;
    [SerializeField] public SexyCtrl_Hand rightHandCtrl;
    [SerializeField] public Sexyctrl_GirlHand girlHandCtrl;

    [Header("Spine Integration")]
    [SerializeField] private SexySpineController spineBodyCtrl;

    [SerializeField] public int stimulationTotal;
    [SerializeField] private GlobalSexyState globalState = GlobalSexyState.Idle;
    [SerializeField] private BaseMotionType baseMotion = BaseMotionType.Idle;
    [SerializeField] private BreastActionType leftAction = BreastActionType.None;
    [SerializeField] private BreastActionType rightAction = BreastActionType.None;
    [SerializeField] private MouthTargetType mouthTarget = MouthTargetType.None;
    [SerializeField] private float baseIntensity = 1f;

    private void Start()
    {
        ApplyRuntimeState(true);
    }

    public void StimulationDetected()
    {
        stimulationTotal = 0;
        if (mouthTarget == MouthTargetType.Kiss)
        {
            stimulationTotal += 1;
        }
        if (leftAction != BreastActionType.None)
        {
            stimulationTotal += 1;
        }
        if (rightAction != BreastActionType.None)
        {
            stimulationTotal += 1;
        }
        if (baseMotion != BaseMotionType.Idle)
        {
            stimulationTotal += 1;
        }
    }

    public void OnKiss_ANCtrl()
    {
        if (mouthTarget == MouthTargetType.Kiss)
        {
            mouthTarget = MouthTargetType.None;
        }
        else
        {
            mouthTarget = MouthTargetType.Kiss;
            ClearMouthActions();
        }

        ApplyRuntimeState();
    }

    public void OnLick_ANCtrl(bool isRight)
    {
        if (isRight)
        {
            leftAction = leftAction == BreastActionType.Lick ? BreastActionType.None : BreastActionType.Lick;
            mouthTarget = leftAction == BreastActionType.Lick ? MouthTargetType.LeftBreast : MouthTargetType.None;
            if (leftAction == BreastActionType.Lick && IsMouthAction(rightAction))
            {
                rightAction = BreastActionType.None;
            }
        }
        else
        {
            rightAction = rightAction == BreastActionType.Lick ? BreastActionType.None : BreastActionType.Lick;
            mouthTarget = rightAction == BreastActionType.Lick ? MouthTargetType.RightBreast : MouthTargetType.None;
            if (rightAction == BreastActionType.Lick && IsMouthAction(leftAction))
            {
                leftAction = BreastActionType.None;
            }
        }

        if (mouthTarget != MouthTargetType.None)
        {
            SetKissLegacy(false);
        }

        ApplyRuntimeState();
    }

    public void OnGrasp_ANCtrl(bool isRight)
    {
        if (isRight)
        {
            leftAction = leftAction == BreastActionType.Grab ? BreastActionType.None : BreastActionType.Grab;
        }
        else
        {
            rightAction = rightAction == BreastActionType.Grab ? BreastActionType.None : BreastActionType.Grab;
        }

        ApplyRuntimeState();
    }

    public void OnSuck_ANCtrl(bool isRight)
    {
        if (isRight)
        {
            leftAction = leftAction == BreastActionType.Suck ? BreastActionType.None : BreastActionType.Suck;
            mouthTarget = leftAction == BreastActionType.Suck ? MouthTargetType.LeftBreast : MouthTargetType.None;
            if (leftAction == BreastActionType.Suck && IsMouthAction(rightAction))
            {
                rightAction = BreastActionType.None;
            }
        }
        else
        {
            rightAction = rightAction == BreastActionType.Suck ? BreastActionType.None : BreastActionType.Suck;
            mouthTarget = rightAction == BreastActionType.Suck ? MouthTargetType.RightBreast : MouthTargetType.None;
            if (rightAction == BreastActionType.Suck && IsMouthAction(leftAction))
            {
                leftAction = BreastActionType.None;
            }
        }

        if (mouthTarget != MouthTargetType.None)
        {
            SetKissLegacy(false);
        }

        ApplyRuntimeState();
    }

    public void OnPinch_ANCtrl(bool isRight)
    {
        if (isRight)
        {
            leftAction = leftAction == BreastActionType.Pinch ? BreastActionType.None : BreastActionType.Pinch;
        }
        else
        {
            rightAction = rightAction == BreastActionType.Pinch ? BreastActionType.None : BreastActionType.Pinch;
        }

        ApplyRuntimeState();
    }

    public void OnStopHandMotion_ANCtrl(bool isRight)
    {
        if (isRight)
        {
            leftAction = BreastActionType.None;
        }
        else
        {
            rightAction = BreastActionType.None;
        }

        ApplyRuntimeState();
    }

    public void OnMassage_ANCtrl()
    {
        leftAction = BreastActionType.None;
        ApplyRuntimeState();
    }

    public void OnGrasp_TwoSide_ANCtrl()
    {
        leftAction = BreastActionType.Grab;
        rightAction = BreastActionType.Grab;
        ApplyRuntimeState();
    }

    public void OnPinch_TwoSide_ANCtrl()
    {
        leftAction = BreastActionType.Pinch;
        rightAction = BreastActionType.Pinch;
        ApplyRuntimeState();
    }

    public void OnInterlockingFingers_ANCtrl()
    {
        leftAction = BreastActionType.None;
        rightAction = BreastActionType.None;
        ApplyRuntimeState();
    }

    public void OnGrabTheHands_ANCtrl()
    {
        leftAction = BreastActionType.None;
        rightAction = BreastActionType.None;
        ApplyRuntimeState();
    }

    public void SetAnimatorMotionSpeed(float motionSpeed)
    {
        if (Mathf.Approximately(motionSpeed, 0f))
        {
            baseMotion = BaseMotionType.Idle;
            baseIntensity = 1f;
        }
        else if (Mathf.Approximately(motionSpeed, 1f))
        {
            baseMotion = BaseMotionType.Move;
            baseIntensity = 1f;
        }
        else if (Mathf.Approximately(motionSpeed, 2f))
        {
            baseMotion = BaseMotionType.Move;
            baseIntensity = 1.5f;
        }
        else if (motionSpeed >= 3f)
        {
            baseMotion = BaseMotionType.FastMove;
            baseIntensity = spineBodyCtrl != null
                ? spineBodyCtrl.GetRecommendedIntensity(baseMotion, 1f)
                : 1f;
        }
        else
        {
            baseMotion = BaseMotionType.Move;
            baseIntensity = 1f;
        }

        ApplyRuntimeState();
    }

    public void SetGlobalState(GlobalSexyState nextState)
    {
        globalState = nextState;
        switch (nextState)
        {
            case GlobalSexyState.Idle:
                baseMotion = BaseMotionType.Idle;
                mouthTarget = MouthTargetType.None;
                break;
            case GlobalSexyState.Climax:
                baseMotion = BaseMotionType.Idle;
                baseIntensity = 1f;
                break;
        }

        ApplyRuntimeState();
    }

    public void StopAllInteractions()
    {
        leftAction = BreastActionType.None;
        rightAction = BreastActionType.None;
        mouthTarget = MouthTargetType.None;
        SetKissLegacy(false);
        ApplyRuntimeState();
    }

    public void ResetAll()
    {
        globalState = GlobalSexyState.Idle;
        baseMotion = BaseMotionType.Idle;
        leftAction = BreastActionType.None;
        rightAction = BreastActionType.None;
        mouthTarget = MouthTargetType.None;
        baseIntensity = 1f;
        SetKissLegacy(false);
        StimulationDetected();

        if (spineBodyCtrl != null)
        {
            spineBodyCtrl.ResetState();
        }
    }

    private void ApplyRuntimeState(bool forceReset = false)
    {
        SetKissLegacy(mouthTarget == MouthTargetType.Kiss);

        if (forceReset && spineBodyCtrl != null)
        {
            spineBodyCtrl.ResetState();
        }

        if (spineBodyCtrl != null)
        {
            spineBodyCtrl.ApplyState(globalState, baseMotion, baseIntensity, leftAction, rightAction);
        }

        StimulationDetected();
    }

    private void ClearMouthActions()
    {
        if (IsMouthAction(leftAction))
        {
            leftAction = BreastActionType.None;
        }

        if (IsMouthAction(rightAction))
        {
            rightAction = BreastActionType.None;
        }
    }

    private static bool IsMouthAction(BreastActionType action)
    {
        return action == BreastActionType.Lick || action == BreastActionType.Suck;
    }

    private void SetKissLegacy(bool value)
    {
        if (headCtrl != null)
        {
            headCtrl.onKiss = value;
        }
    }
}
