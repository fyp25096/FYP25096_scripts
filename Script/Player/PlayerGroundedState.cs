using UnityEngine;

public class PlayerGroundedState : PlayerState
{
    public override void Initialize() {}

    public override void EnterState()
    {
        Debug.Log("PlayerState: Grounded state entered");
        PlayerController.Instance.isJumping = false;
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        PlayerController.Instance.coyoteTimeCounter = PlayerController.Instance.coyoteTime;
    }

    public override void FixedUpdateState()
    {
        PlayerController.Instance.Move();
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
        else if (PlayerController.Instance.isAttacking)
        {
            SwitchState(PlayerController.Instance.playerAttackState);
        }
        else if (PlayerController.Instance.isDashing)
        {
            SwitchState(PlayerController.Instance.playerDashState);
        }
        else if (PlayerController.Instance.isJumping || !PlayerController.Instance.IsGrounded())
        {
            PlayerController.Instance.attackInAirCounter = 0;
            SwitchState(PlayerController.Instance.playerAirState);
        }
    }

    public override void InitSubState()
    {
        if (PlayerController.Instance.moveInput.x == 0)
        {
            SetSubState(PlayerController.Instance.playerIdleState);
        }
        else if (PlayerController.Instance.moveInput.x != 0)
        {
            SetSubState(PlayerController.Instance.playerRunState);
        }
    }
}
