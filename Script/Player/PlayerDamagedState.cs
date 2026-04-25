using UnityEngine;

public class PlayerDamagedState : PlayerState
{
    public AnimationClip anim;

    public override void Initialize() { }

    public override void EnterState()
    {
        if (PlayerController.Instance.isBuilding)
        {
            BuildingManager.Instance.ExitBuildMode();
        }

        PlayerController.Instance.isAttacking = false;
        PlayerController.Instance.isDashing = false;
        PlayerController.Instance.isJumping = false;

        Debug.Log("PlayerState: Damaged state entered");
        PlayerController.Instance.SetAnimation(anim.name);

        startTime = Time.time;
        PlayerController.Instance.invincibleTimeCounter = PlayerController.Instance.invincibleTime;
    }

    public override void UpdateState()
    {
        CheckSwitchState();

        if (Time.time - startTime >= timeTillComplete)
        {
            Debug.Log("PlayerState: Damaged completed");
            PlayerController.Instance.isDamaged = false;
        }
    }

    public override void FixedUpdateState()
    {

    }

    public override void ExitState()
    {
        
    }

    public override void CheckSwitchState()
    {
        if (!PlayerController.Instance.isDamaged)
        {
            if (PlayerController.Instance.isAttacking)
            {
                SwitchState(PlayerController.Instance.playerAttackState);
            }
            else if (PlayerController.Instance.isDashing)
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

    public override void InitSubState() { }
}
