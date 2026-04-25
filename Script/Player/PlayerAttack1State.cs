using UnityEngine;

public class PlayerAttack1State : PlayerState
{
    public AnimationClip anim;
    [SerializeField] private int attackDamage;
    [SerializeField] private float attackDelay;

    public override void Initialize()
    {
        this.isRootState = false;
    }

    public override void EnterState()
    {
        startTime = Time.time;

        if (PlayerController.Instance.nextAttack == AttackCombo.SECOND)
        {
            isStateComplete = true;
        } 
        else
        {
            PlayerController.Instance.SetAnimation(anim.name);
            Debug.Log("PlayerState: Attack1 state entered");

            isStateComplete = false;

            PlayerController.Instance.PerformAttack(timeTillComplete, attackDamage, attackDelay);
        }
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        if (!isStateComplete && Time.time - startTime >= timeTillComplete)
        {
            Debug.Log("PlayerState: Attack 1 completed");
            isStateComplete = true;
            PlayerController.Instance.nextAttack = AttackCombo.SECOND;
            PlayerController.Instance.isAttacking = false;
            PlayerController.Instance.attackComboCDCounter = PlayerController.Instance.attackComboCD;
        }
    }

    public override void ExitState()
    {

    }

    public override void FixedUpdateState()
    {

    }

    public override void CheckSwitchState()
    {
        if (isStateComplete && PlayerController.Instance.isAttacking)
        {
            SwitchState(PlayerController.Instance.playerAttack2State);
        }
    }

    public override void InitSubState() { }
}
