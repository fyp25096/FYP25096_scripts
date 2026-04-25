using UnityEngine;

/// <summary>
/// Player state in the finite state machine for the player.
/// </summary>
public abstract class PlayerState : MonoBehaviour
{
    public bool isRootState = true;

    public PlayerState currSubState;
    public PlayerState currSuperState;

    public bool isStateComplete;
    public float startTime;
    public float timeTillComplete;

    public abstract void Initialize();
    public abstract void EnterState();
    public abstract void UpdateState();
    public abstract void FixedUpdateState();
    public abstract void ExitState();
    public abstract void CheckSwitchState();
    public abstract void InitSubState();

    /// <summary>
    /// Initial set up.
    /// </summary>
    public void SetUp()
    {
        this.Initialize();
        this.InitSubState();
    }

    /// <summary>
    /// Switch to the given state.
    /// </summary>
    /// <param name="state">The state to be switched to.</param>
    public void SwitchState(PlayerState state)
    {
        this.ExitState();

        if (this.isRootState)
        {
            PlayerController.Instance.currPlayerState = state;
            state.EnterState();

            if (state.currSubState != null)
            {
                state.currSubState.EnterState();
            }
        }
        else if (this.currSuperState != null)
        {
            this.currSuperState.SetSubState(state);
            state.EnterState();
        }
    }

    /// <summary>
    /// Call the update function in both current state and its substates
    /// </summary>
    public void UpdateStates() {
        this.UpdateState();

        // Parent state already changed
        if (PlayerController.Instance.currPlayerState != this)
        {
            return;
        }

        if (currSubState != null)
        {
            currSubState.UpdateState();
        }
    }

    /// <summary>
    /// Call the fixed update function in both current state and its substates
    /// </summary>
    public void FixedUpdateStates()
    {
        this.FixedUpdateState();
        if (currSubState != null)
        {
            currSubState.FixedUpdateState();
        }
    }

    /// <summary>
    /// Set the super state of the current state.
    /// </summary>
    /// <param name="superState">The super state.</param>
    public void SetSuperState(PlayerState superState) {
        this.currSuperState = superState;
    }

    /// <summary>
    /// Set the sub state of the current state.
    /// </summary>
    /// <param name="subState">The sub state.</param>
    public void SetSubState(PlayerState subState) {
        this.currSubState = subState;
        subState.SetSuperState(this);
    }
}

