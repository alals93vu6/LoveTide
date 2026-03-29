using Spine;
using Spine.Unity;
using UnityEngine;
using System.Collections.Generic;

public enum GlobalSexyState
{
    Idle,
    Enter,
    Loop,
    Climax,
    Exit
}

public enum BaseMotionType
{
    Idle,
    Move,
    FastMove
}

public enum BreastActionType
{
    None,
    Grab,
    Lick,
    Pinch,
    Suck
}

public enum MouthTargetType
{
    None,
    Kiss,
    LeftBreast,
    RightBreast
}

public class SexySpineController : MonoBehaviour
{
    [Header("Spine")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    [Header("Base Animations")]
    [SerializeField] private string idleAnimation = "Move/Body-Idel";
    [SerializeField] private string moveAnimation = "Move/Body-Move";
    [SerializeField] private string fastMoveAnimation = "Move/Body-Fastmove";

    [Header("Left Interaction")]
    [SerializeField] private string leftGrabAnimation = "Pose/Play-L-Grab";
    [SerializeField] private string leftLickAnimation = "Pose/Play-L-Lick";
    [SerializeField] private string leftPinchAnimation = "Pose/Play-L-Pinch";
    [SerializeField] private string leftSuckAnimation = "Pose/Play-L-Suck";

    [Header("Right Interaction")]
    [SerializeField] private string rightGrabAnimation = "Pose/Play-R-Grab";
    [SerializeField] private string rightLickAnimation = "Pose/Play-R-Lick";
    [SerializeField] private string rightPinchAnimation = "Pose/Play-R-Pinch";
    [SerializeField] private string rightSuckAnimation = "Pose/Play-R-Suck";

    [Header("Special")]
    [SerializeField] private string enterAnimation;
    [SerializeField] private string climaxAnimation;
    [SerializeField] private string exitAnimation;
    [SerializeField] private float mixDuration = 0.2f;
    [SerializeField] private float idleIntensity = 1f;
    [SerializeField] private float moveIntensity = 1f;
    [SerializeField] private float fastMoveIntensity = 1.25f;

    private const int BaseTrack = 0;
    private const int LeftTrack = 1;
    private const int RightTrack = 2;
    private const int SpecialTrack = 3;

    private BaseMotionType currentBaseMotion = (BaseMotionType)(-1);
    private BreastActionType currentLeftAction = (BreastActionType)(-1);
    private BreastActionType currentRightAction = (BreastActionType)(-1);
    private GlobalSexyState currentGlobalState = (GlobalSexyState)(-1);
    private float currentIntensity = -1f;
    private TrackEntry baseEntry;

    private void Awake()
    {
        if (skeletonAnimation == null)
        {
            skeletonAnimation = GetComponent<SkeletonAnimation>();
        }
    }

    public void ApplyState(GlobalSexyState globalState, BaseMotionType baseMotion, float intensity,
        BreastActionType leftAction, BreastActionType rightAction)
    {
        if (skeletonAnimation == null || skeletonAnimation.AnimationState == null)
        {
            return;
        }

        ApplyGlobalState(globalState);
        ApplyBaseMotion(baseMotion, intensity);
        ApplyLeftAction(leftAction);
        ApplyRightAction(rightAction);
    }

    public void ResetState()
    {
        currentBaseMotion = (BaseMotionType)(-1);
        currentLeftAction = (BreastActionType)(-1);
        currentRightAction = (BreastActionType)(-1);
        currentGlobalState = (GlobalSexyState)(-1);
        currentIntensity = -1f;

        if (skeletonAnimation == null || skeletonAnimation.AnimationState == null)
        {
            return;
        }

        skeletonAnimation.AnimationState.ClearTracks();
        PlayBase(idleAnimation, true);
    }

    public float GetRecommendedIntensity(BaseMotionType motion, float requestedIntensity)
    {
        float normalized = Mathf.Max(0.1f, requestedIntensity);
        switch (motion)
        {
            case BaseMotionType.Move:
                return Mathf.Max(moveIntensity, normalized);
            case BaseMotionType.FastMove:
                return Mathf.Max(fastMoveIntensity, normalized);
            default:
                return Mathf.Max(idleIntensity, normalized);
        }
    }

    private void ApplyGlobalState(GlobalSexyState globalState)
    {
        if (currentGlobalState == globalState)
        {
            return;
        }

        currentGlobalState = globalState;

        switch (globalState)
        {
            case GlobalSexyState.Enter:
                PlaySpecial(enterAnimation);
                break;
            case GlobalSexyState.Climax:
                PlaySpecial(climaxAnimation);
                break;
            case GlobalSexyState.Exit:
                PlaySpecial(exitAnimation);
                break;
            default:
                StopSpecial();
                break;
        }
    }

    private void ApplyBaseMotion(BaseMotionType baseMotion, float intensity)
    {
        if (currentBaseMotion != baseMotion)
        {
            currentBaseMotion = baseMotion;
            PlayBase(GetBaseAnimation(baseMotion), true);
            currentIntensity = -1f;
        }

        if (Mathf.Abs(currentIntensity - intensity) > 0.01f)
        {
            currentIntensity = intensity;
            SetBaseIntensity(intensity);
        }
    }

    private void ApplyLeftAction(BreastActionType action)
    {
        if (currentLeftAction == action)
        {
            return;
        }

        currentLeftAction = action;
        if (action == BreastActionType.None)
        {
            skeletonAnimation.AnimationState.SetEmptyAnimation(LeftTrack, mixDuration);
            return;
        }

        string animationName = ResolveAnimationName(GetLeftAnimation(action));
        if (string.IsNullOrEmpty(animationName))
        {
            return;
        }

        TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(LeftTrack, animationName, true);
        entry.MixDuration = mixDuration;
    }

    private void ApplyRightAction(BreastActionType action)
    {
        if (currentRightAction == action)
        {
            return;
        }

        currentRightAction = action;
        if (action == BreastActionType.None)
        {
            skeletonAnimation.AnimationState.SetEmptyAnimation(RightTrack, mixDuration);
            return;
        }

        string animationName = ResolveAnimationName(GetRightAnimation(action));
        if (string.IsNullOrEmpty(animationName))
        {
            return;
        }

        TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(RightTrack, animationName, true);
        entry.MixDuration = mixDuration;
    }

    private void PlayBase(string animationName, bool loop)
    {
        if (string.IsNullOrEmpty(animationName))
        {
            return;
        }

        string resolvedName = ResolveAnimationName(animationName);
        if (string.IsNullOrEmpty(resolvedName))
        {
            return;
        }

        baseEntry = skeletonAnimation.AnimationState.SetAnimation(BaseTrack, resolvedName, loop);
        baseEntry.MixDuration = mixDuration;
    }

    private void SetBaseIntensity(float intensity)
    {
        if (baseEntry != null)
        {
            baseEntry.TimeScale = intensity;
        }
    }

    private void PlaySpecial(string animationName)
    {
        if (string.IsNullOrEmpty(animationName))
        {
            StopSpecial();
            return;
        }

        string resolvedName = ResolveAnimationName(animationName);
        if (string.IsNullOrEmpty(resolvedName))
        {
            return;
        }

        TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(SpecialTrack, resolvedName, false);
        entry.MixDuration = mixDuration;
    }

    private string ResolveAnimationName(string animationName)
    {
        if (string.IsNullOrEmpty(animationName) || skeletonAnimation == null || skeletonAnimation.SkeletonDataAsset == null)
        {
            return animationName;
        }

        SkeletonData skeletonData = skeletonAnimation.SkeletonDataAsset.GetSkeletonData(false);
        if (skeletonData == null)
        {
            return animationName;
        }

        if (skeletonData.FindAnimation(animationName) != null)
        {
            return animationName;
        }

        foreach (string candidate in BuildCandidates(animationName))
        {
            if (skeletonData.FindAnimation(candidate) != null)
            {
                return candidate;
            }
        }

        string tailName = GetTailName(animationName);
        foreach (Spine.Animation animation in skeletonData.Animations)
        {
            if (animation != null && GetTailName(animation.Name) == tailName)
            {
                return animation.Name;
            }
        }

        Debug.LogWarning($"SexySpineController could not resolve animation '{animationName}' on '{skeletonAnimation.SkeletonDataAsset.name}'.", this);
        return string.Empty;
    }

    private static IEnumerable<string> BuildCandidates(string animationName)
    {
        string tailName = GetTailName(animationName);
        yield return "Move/" + tailName;
        yield return "Pose/" + tailName;
        yield return "Face/" + tailName;
        yield return tailName;
    }

    private static string GetTailName(string animationName)
    {
        int index = animationName.LastIndexOf('/');
        return index >= 0 ? animationName.Substring(index + 1) : animationName;
    }

    private void StopSpecial()
    {
        skeletonAnimation.AnimationState.SetEmptyAnimation(SpecialTrack, mixDuration);
    }

    private string GetBaseAnimation(BaseMotionType motion)
    {
        switch (motion)
        {
            case BaseMotionType.Move:
                return moveAnimation;
            case BaseMotionType.FastMove:
                return fastMoveAnimation;
            default:
                return idleAnimation;
        }
    }

    private string GetLeftAnimation(BreastActionType action)
    {
        switch (action)
        {
            case BreastActionType.Grab:
                return leftGrabAnimation;
            case BreastActionType.Lick:
                return leftLickAnimation;
            case BreastActionType.Pinch:
                return leftPinchAnimation;
            case BreastActionType.Suck:
                return leftSuckAnimation;
            default:
                return string.Empty;
        }
    }

    private string GetRightAnimation(BreastActionType action)
    {
        switch (action)
        {
            case BreastActionType.Grab:
                return rightGrabAnimation;
            case BreastActionType.Lick:
                return rightLickAnimation;
            case BreastActionType.Pinch:
                return rightPinchAnimation;
            case BreastActionType.Suck:
                return rightSuckAnimation;
            default:
                return string.Empty;
        }
    }
}
