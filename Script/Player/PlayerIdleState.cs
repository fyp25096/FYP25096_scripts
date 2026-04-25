using UnityEngine;

public class PlayerIdleState : PlayerState
{
    public AnimationClip anim;

    public override void Initialize()
    {
        this.isRootState = false;
    }

    public override void EnterState()
    {
        PlayerController.Instance.SetAnimation(anim.name);
        Debug.Log("PlayerState: Idle state entered");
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

    }

    public override void CheckSwitchState()
    {
        if (PlayerController.Instance.moveInput.x != 0)
        {
            SwitchState(PlayerController.Instance.playerRunState);
        }
    }

    public override void InitSubState() { }
}
