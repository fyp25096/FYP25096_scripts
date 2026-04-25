using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "SearchPlayer", story: "[Self] searches for player", category: "Action", id: "216d98777c4504319a68cb5d4b3a53fa")]
public partial class SearchPlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> GroundCheck;

    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;
    [SerializeReference] public BlackboardVariable<Vector2Int> LastKnownPlayerPos;

    [SerializeReference] public BlackboardVariable<Boolean> IsAttacking;

    [SerializeReference] public BlackboardVariable<float> SearchTime;
    [SerializeReference] public BlackboardVariable<float> SearchTimeCounter;

    [SerializeReference] public BlackboardVariable<float> jumpForceMultiplier;

    [SerializeReference] public BlackboardVariable<float> patrolDistance;
    [SerializeReference] public BlackboardVariable<float> patrolSpeed;
    [SerializeReference] public BlackboardVariable<float> patrolWaitTime;


    private Transform agentTransform;
    private BoxCollider2D agentCollider;

    private List<NeighbourInfo> path;

    private Vector2 currTargetPos;
    private Vector2 prevTargetPos;
    private Vector2Int nullTargetPos = new(-1, -1);

    private Vector2Int prevJumpTarget;
    private int currNodeIndex = 0;
    private bool hasJumped = false;
    private NeighbourInfo nextNode;

    private LayerMask groundLayerMask;
    private LayerMask buildingLayerMask;

    private bool isFacingRight = true;
    private bool isJumping = false;
    private bool updatePathBuffer = false;

    private Rigidbody2D rb;
    private Animator animator;
    private GridManager gridManagerInstance;

    private bool isFollowingPartialPath = false;

    private Vector2 lastKnownPlayerWorldPos;

    private float waitTimeCounter = 0;
    private bool hasFlippedInPatrol = false;


    protected override Status OnStart()
    {
        SearchTimeCounter.Value = SearchTime.Value;

        rb = Agent.Value.GetComponent<Rigidbody2D>();
        animator = Agent.Value.GetComponent<Animator>();

        agentTransform = AgentPos.Value;

        agentCollider = Agent.Value.GetComponent<BoxCollider2D>();
        groundLayerMask = LayerMask.GetMask("Terrain", "Building");
        buildingLayerMask = LayerMask.GetMask("Building");

        isFacingRight = Agent.Value.transform.rotation.y == 0f;

        gridManagerInstance = GridManager.Instance;

        lastKnownPlayerWorldPos = gridManagerInstance.GridToWorldPos(LastKnownPlayerPos.Value.x, LastKnownPlayerPos.Value.y);
        waitTimeCounter = 0f;

        UpdatePath();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (gridManagerInstance.requireGridUpdate)
        {
            if (isJumping)
            {
                // do not update path immediately when the character is in the air
                updatePathBuffer = true;
            }
            else
            {
                UpdatePath();
            }
        }

        if (!isJumping && updatePathBuffer)
        {
            UpdatePath();
            updatePathBuffer = false;
        }

        if (SearchTimeCounter.Value <= 0)
        {
            LastKnownPlayerPos.Value = nullTargetPos;
            return Status.Success;
        }

        // player not reachable
        if (path == null)
        {
            PatrolAround();
            return Status.Running;
        }

        // path completed
        if (currNodeIndex >= path.Count)
        {
            if (!isFollowingPartialPath)
            {
                Debug.Log("Search: full path completed");

                PatrolAround();
                return Status.Running;
            }

            Debug.Log("Search: partial path completed");
            if (IsBuildingInFront())
            {
                Debug.Log("Search: attacking building in front");
                IsAttacking.Value = true;

                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                animator.Play("idle");

                // switch to attacking branch
                return Status.Success;
            }
            else
            {
                IsAttacking.Value = false;
                Debug.Log("Search: Partial path completed but no building in front");

                PatrolAround();
            }
        }
        else
        {
            FollowPath();
            HandleFlip();
            IsAttacking.Value = false;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }

    private void SearchTowardsTarget()
    {
        isFollowingPartialPath = false;

        List<NeighbourInfo> fullPath = Astar.Value.FindPath(agentTransform.position, lastKnownPlayerWorldPos);
        if (fullPath != null)
        {
            Debug.Log("Search: full path found");
            path = fullPath;
            currTargetPos = lastKnownPlayerWorldPos;
            prevTargetPos = currTargetPos;

            ResetPathFollowState();
            return;
        }

        List<NeighbourInfo> partialPath = Astar.Value.FindPartialPath(agentTransform.position, lastKnownPlayerWorldPos);
        if (partialPath != null)
        {
            Debug.Log("Search: partial path found");

            path = partialPath;
            isFollowingPartialPath = true;

            Vector2Int lastNodeGridPos = partialPath[^1].node.gridPos;
            currTargetPos = gridManagerInstance.GridToWorldPosCenter(lastNodeGridPos.x, lastNodeGridPos.y);
            prevTargetPos = currTargetPos;

            ResetPathFollowState();
            return;
        }

        Debug.Log("SearchPatrol: path set to null");
        path = null;
        currTargetPos = nullTargetPos;
    }

    private void UpdatePath()
    {
        SearchTowardsTarget();
        ResetPathFollowState();
    }

    private void FollowPath()
    {
        if (currNodeIndex >= path.Count)
        {
            nextNode = null;
            return;
        }

        nextNode = path[currNodeIndex];

        Vector2Int nextNodeGridPos = nextNode.node.gridPos;
        Vector2 nextNodeWorldPos = gridManagerInstance.GridToWorldPosCenter(nextNodeGridPos.x, nextNodeGridPos.y);

        Vector2 direction = (nextNodeWorldPos - (Vector2)agentTransform.position).normalized;
        float dir = direction.x >= 0 ? 1 : -1;

        bool isGrounded = IsGrounded();

        switch (nextNode.movementType)
        {
            case MovementType.WALK:
                WalkToNextNode(dir);
                animator.Play("walk");
                break;

            case MovementType.JUMP:
                if (isGrounded && !hasJumped)
                {
                    JumpToNextNode(dir);
                    prevJumpTarget = nextNodeGridPos;
                }
                else if (isGrounded && hasJumped && (gridManagerInstance.WorldToGridPos(agentTransform.position).y != nextNodeGridPos.y))
                {
                    // Jumped but failed to reach target position
                    UpdatePath();
                }
                else
                {
                    // move horizontally in air
                    WalkToNextNode(dir);
                }

                if (!isGrounded)
                {
                    hasJumped = true;
                }
                else if (isGrounded && hasJumped)
                {
                    isJumping = false;
                }

                // reset jump to allow consecutive jumps
                if (prevJumpTarget != nextNodeGridPos)
                {
                    hasJumped = false;
                }

                animator.Play("jump");
                break;

            case MovementType.FALL:
                FallToNextNode(dir);
                animator.Play("fall");
                break;
        }

        // node reached
        if (gridManagerInstance.WorldToGridPos(agentTransform.position).x == nextNodeGridPos.x)
        {
            currNodeIndex++;
            hasJumped = false;
            isJumping = false;
        }
    }

    private void ResetPathFollowState()
    {
        currNodeIndex = 1;
        hasJumped = false;
        isJumping = false;
        prevJumpTarget = default;
    }

    private void PatrolAround()
    {
        if (waitTimeCounter > 0f) 
        {
            Debug.Log("SearchPatrol: waiting");
            waitTimeCounter -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0, rb.linearVelocityY);
            animator.Play("idle");
            return;
        }
        else if (!hasFlippedInPatrol)
        {
            hasFlippedInPatrol = true;
            Flip();
        }

        int targetPosGridPos = gridManagerInstance.WorldToGridPos(prevTargetPos).x;
        int currGridPos = gridManagerInstance.WorldToGridPos(AgentPos.Value.position).x;

        if (!IsWalkableInFront() || Math.Abs(currGridPos - targetPosGridPos) >= patrolDistance.Value)
        {
            hasFlippedInPatrol = false;
            waitTimeCounter = patrolWaitTime.Value;
        }

        float direction = isFacingRight ? 1 : -1;

        rb.linearVelocity = new Vector2(direction * patrolSpeed, rb.linearVelocityY);
        animator.Play("walk");
    }

    private bool IsGrounded()
    {
        float extraLength = 0.1f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, Vector2.down, extraLength, groundLayerMask);

        return raycastHit.collider != null;
    }

    private bool IsBuildingInFront()
    {
        Vector2 direction = isFacingRight ? new(1f, 0f) : new(-1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, buildingLayerMask);

        return raycastHit.collider != null;
    }

    // not obstacle and not ledge in front
    private bool IsWalkableInFront()
    {
        Vector2 direction = isFacingRight ? new(1f, 0f) : new(-1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, groundLayerMask);

        float groundCheckLength = 0.2f;
        RaycastHit2D groundHit = Physics2D.Raycast(GroundCheck.Value.position, Vector2.down, groundCheckLength, groundLayerMask);

        return raycastHit.collider == null && groundHit.collider != null;
    }

    private void WalkToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, rb.linearVelocityY);
    }

    private void JumpToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, Astar.Value.jumpForce * jumpForceMultiplier.Value);

        isJumping = true;
    }

    private void FallToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, rb.linearVelocityY);
    }

    private void HandleFlip()
    {
        Vector2 direction;

        if (currTargetPos != nullTargetPos)
        {
            direction = (currTargetPos - (Vector2)agentTransform.position).normalized;
        }
        else
        {
            direction = Vector2.zero;
        }

        if (direction.x > 0 && !isFacingRight)
        {
            Flip();
        }
        else if (direction.x < 0 && isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        float newDirection = isFacingRight ? 180f : 0f;

        isFacingRight = !isFacingRight;

        Vector3 rotation = new(Agent.Value.transform.rotation.x, newDirection, Agent.Value.transform.rotation.z);
        Agent.Value.transform.rotation = Quaternion.Euler(rotation);
    }
}


