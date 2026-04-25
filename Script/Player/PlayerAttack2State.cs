using UnityEngine;

public class PlayerAttack2State : PlayerState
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

        if (PlayerController.Instance.nextAttack == AttackCombo.FIRST)
        {
            SwitchState(PlayerController.Instance.playerAttack1State);
        }
        else if (PlayerController.Instance.nextAttack == AttackCombo.THIRD)
        {
            isStateComplete = true;
        }
        else
        {
            PlayerController.Instance.SetAnimation(anim.name);
            Debug.Log("PlayerState: Attack2 state entered");

            isStateComplete = false;

            PlayerController.Instance.PerformAttack(timeTillComplete, attackDamage, attackDelay);
        }
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        if (!isStateComplete && Time.time - startTime >= timeTillComplete)
        {
            Debug.Log("PlayerState: Attack 2 completed");
            isStateComplete = true;
            PlayerController.Instance.nextAttack = AttackCombo.THIRD;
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
            SwitchState(PlayerController.Instance.playerAttack3State);
        }
    }

    public override void InitSubState() { }
}
