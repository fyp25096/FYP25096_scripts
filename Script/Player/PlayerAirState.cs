using UnityEngine;

public class PlayerAirState : PlayerState
{
    public override void Initialize() {}

    public override void EnterState()
    {
        Debug.Log("PlayerState: Air state entered");
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        if (PlayerController.Instance.coyoteTimeCounter > 0)
        {
            PlayerController.Instance.coyoteTimeCounter -= Time.deltaTime;
        }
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
        else if (PlayerController.Instance.isAttacking 
            && PlayerController.Instance.attackInAirCounter < PlayerController.Instance.attackInAirLimit)
        {
            PlayerController.Instance.attackInAirCounter += 1;
            SwitchState(PlayerController.Instance.playerAttackState);
        }
        else if (PlayerController.Instance.isDashing)
        {
            SwitchState(PlayerController.Instance.playerDashState);
        }
        else if (!PlayerController.Instance.isJumping && PlayerController.Instance.IsGrounded())
        {
            SwitchState(PlayerController.Instance.playerGroundedState);
        }
    }

    public override void InitSubState()
    {
        if (PlayerController.Instance.rb.linearVelocity.y >= -0.01f)
        {
            SetSubState(PlayerController.Instance.playerJumpState);
        } 
        else if (PlayerController.Instance.rb.linearVelocity.y < -0.01f)
        {
            SetSubState(PlayerController.Instance.playerFallState);
        }
    }
}
