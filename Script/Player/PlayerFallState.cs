using UnityEngine;

public class PlayerFallState : PlayerState
{
    public AnimationClip anim;
    [SerializeField] private float maxFallSpeed;

    public override void Initialize()
    {
        this.isRootState = false;
    }

    public override void EnterState()
    {
        if (PlayerController.Instance.isJumping && PlayerController.Instance.rb.linearVelocity.y >= -0.01f)
        {
            SwitchState(PlayerController.Instance.playerJumpState);
        }
        else
        {
            PlayerController.Instance.SetAnimation(anim.name);
            Debug.Log("PlayerState: Fall state entered");
        }
    }

    public override void UpdateState()
    {
        CheckSwitchState();
    }

    public override void ExitState()
    {
        
    }

    public override void FixedUpdateState()
    {
        if (PlayerController.Instance.rb.linearVelocityY < maxFallSpeed)
        {
            PlayerController.Instance.rb.linearVelocity = new Vector2(PlayerController.Instance.rb.linearVelocityX, maxFallSpeed);
        }
    }

    public override void CheckSwitchState()
    {
        if (PlayerController.Instance.isJumping) 
        {
            SwitchState(PlayerController.Instance.playerJumpState);
        }
    }

    public override void InitSubState() { }
}
