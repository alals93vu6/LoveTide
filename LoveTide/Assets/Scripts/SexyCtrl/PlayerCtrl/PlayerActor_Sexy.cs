using UnityEngine;
using UnityEngine.UI;

public class PlayerActor_Sexy : MonoBehaviour
{
    [Header("狀態")]
    [SerializeField] public bool isEnter;
    [SerializeField] public bool isHand;
    [SerializeField] public float motionSpeed;
    [SerializeField] private int actionState;
    public IState CurrenState = new IdleState();

    [Header("物件")]
    [SerializeField] public PlayerAnimatorManager animatorCtrl;
    [SerializeField] public SexyUIManager UICtrl;
    [SerializeField] public PlayerAudioManager audioCtrl;
    [SerializeField] public NumericalRecords_Sexy numericalCtrl;
    [SerializeField] public Slider[] speedCtrl;
    public int nowSlider;

    private void Start()
    {
        CurrenState.OnEnterState(this);
        animatorCtrl.SetGlobalState(GlobalSexyState.Idle);
        animatorCtrl.SetAnimatorMotionSpeed(0f);
    }

    private void Update()
    {
        CurrenState.OnStayState(this);
        SpeedDetected(nowSlider);
    }

    public void StopAllActor()
    {
        if (speedCtrl != null && nowSlider >= 0 && nowSlider < speedCtrl.Length)
        {
            speedCtrl[nowSlider].value = 0;
        }

        motionSpeed = 0f;
        animatorCtrl.StopAllInteractions();
        animatorCtrl.SetAnimatorMotionSpeed(0f);
    }

    private void SpeedDetected(int targetSlider)
    {
        if (Input.GetMouseButtonUp(0) && speedCtrl != null && targetSlider >= 0 && targetSlider < speedCtrl.Length)
        {
            motionSpeed = speedCtrl[targetSlider].value;
            animatorCtrl.SetAnimatorMotionSpeed(motionSpeed);
        }
    }

    public void OrgasmDetected()
    {
        if (numericalCtrl.playerDelight >= 100 || numericalCtrl.girlDelight >= 100)
        {
            ChangeState(new ReadyCumState());
        }
    }

    public void ChangeState(IState nextState)
    {
        CurrenState.OnExitState(this);
        nextState.OnEnterState(this);
        CurrenState = nextState;
    }
}
