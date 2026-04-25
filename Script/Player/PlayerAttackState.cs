using UnityEngine;

public class PlayerAttackState : PlayerState
{

    public override void Initialize() { }

    public override void EnterState()
    {
        Debug.Log("PlayerState: Attack state entered");

        PlayerController.Instance.isDashing = false;
        PlayerController.Instance.isJumping = false;
    }

    public override void UpdateState()
    {
        CheckSwitchState();
    }

    public override void FixedUpdateState()
    {
        PlayerController.Instance.rb.linearVelocity = new Vector2(0, 0);
    }

    public override void ExitState()
    {

    }

    public override void CheckSwitchState()
    {
        if (PlayerController.Instance.isDamaged)
        {
            SwitchState(PlayerController.Instance.playerDamagedState);
        }

        if (!PlayerController.Instance.isAttacking)
        {
            if (PlayerController.Instance.isDashing)
            {
                SwitchState(PlayerController.Instance.playerDashState);
            }
            else if (PlayerController.Instance.isJumping || !PlayerController.Instance.IsGrounded())
            {
                SwitchState(PlayerController.Instance.playerAirState);
            }
            else
            {
                SwitchState(PlayerController.Instance.playerGroundedState);
            }
        }
        
    }

    public override void InitSubState() 
    {
        if (PlayerController.Instance.nextAttack == AttackCombo.FIRST)
        {
            SetSubState(PlayerController.Instance.playerAttack1State);
        }
        else if (PlayerController.Instance.nextAttack == AttackCombo.SECOND)
        {
            SetSubState(PlayerController.Instance.playerAttack2State);
        }
        else
        {
            SetSubState(PlayerController.Instance.playerAttack3State);
        }
    }
}
