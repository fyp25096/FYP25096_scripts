using System;
using UnityEngine;

public class PlayerDashState : PlayerState
{
    public AnimationClip anim;

    public override void Initialize() {}

    public override void EnterState()
    {
        PlayerController.Instance.SetAnimation(anim.name);
        Debug.Log("PlayerState: Dash state entered");

        PlayerController.Instance.isJumping = false;

        PlayerController.Instance.dashTime = 0f;
        PlayerController.Instance.dashCDCounter = PlayerController.Instance.dashCD;
        PlayerController.Instance.dashBufferTimeCounter = 0f;
        PlayerController.Instance.rb.gravityScale = PlayerController.Instance.dashGravity;
    }

    public override void UpdateState()
    {
        CheckSwitchState();
    }

    public override void ExitState()
    {
        PlayerController.Instance.rb.gravityScale = PlayerController.Instance.normalGravity;
    }

    public override void FixedUpdateState()
    {
        float dashDirection = 1f;
        if (!PlayerController.Instance.isFacingRight)
        {
            dashDirection = -1f;
        }

        if (PlayerController.Instance.dashTime < PlayerController.Instance.maxDashTime)
        {
            PlayerController.Instance.rb.linearVelocity = new Vector2(
                PlayerController.Instance.transform.localScale.x * PlayerController.Instance.dashForce * dashDirection, 
                0
            );
            PlayerController.Instance.dashTime += Time.fixedDeltaTime;
        }
        else
        {
            PlayerController.Instance.isDashing = false; 
        }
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
        else if (!PlayerController.Instance.isDashing)
        {
            if (PlayerController.Instance.IsGrounded())
            {
                SwitchState(PlayerController.Instance.playerGroundedState);
            }
            else
            {
                SwitchState(PlayerController.Instance.playerAirState);
            }
        }
    }

    public override void InitSubState() { }
}