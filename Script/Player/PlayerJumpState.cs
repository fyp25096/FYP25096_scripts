using UnityEngine;

public class PlayerJumpState : PlayerState
{
    public AnimationClip anim;

    public override void Initialize()
    {
        this.isRootState = false;
    }

    public override void EnterState()
    {
        PlayerController.Instance.SetAnimation(anim.name);
        Debug.Log("PlayerState: Jump state entered");

        PlayerController.Instance.rb.gravityScale = PlayerController.Instance.jumpGrvaity;
        PlayerController.Instance.jumpTime = 0f;
        PlayerController.Instance.coyoteTimeCounter = 0f;
        PlayerController.Instance.jumpBufferCounter = 0f;
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        PlayerController.Instance.coyoteTimeCounter = 0f;
    }

    public override void ExitState()
    {
        PlayerController.Instance.rb.gravityScale = PlayerController.Instance.normalGravity; 
    }

    public override void FixedUpdateState()
    {
        if (PlayerController.Instance.isHoldingJump 
            && PlayerController.Instance.jumpTime < PlayerController.Instance.maxJumpHoldTime 
            && PlayerController.Instance.isJumping)
        {
            float forceMultiplier = PlayerController.Instance.jumpForceCurve.Evaluate(
                PlayerController.Instance.jumpTime / PlayerController.Instance.maxJumpHoldTime
            );

            // Apply diminishing force
            PlayerController.Instance.rb.linearVelocity = new Vector2(
                PlayerController.Instance.rb.linearVelocity.x,
                PlayerController.Instance.initialJumpForce * forceMultiplier
            );

            PlayerController.Instance.jumpTime += Time.fixedDeltaTime;
        }
        else
        {
            PlayerController.Instance.isJumping = false;
        }
    }

    public override void CheckSwitchState()
    {
        if (!PlayerController.Instance.isJumping && PlayerController.Instance.rb.linearVelocity.y < -0.01f)
        {
            SwitchState(PlayerController.Instance.playerFallState);
        }
    }

    public override void InitSubState() { }
}
