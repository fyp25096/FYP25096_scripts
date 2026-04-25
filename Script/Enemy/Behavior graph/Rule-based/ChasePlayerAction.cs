using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using UnityEngine.InputSystem.Processors;
using Action = Unity.Behavior.Action;
using Random = UnityEngine.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "ChasePlayer", story: "[Agent] Chases [Player]", category: "Action", id: "385fb27d1b305609b0183348d3692daa")]
public partial class ChasePlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<GameObject> Player;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;
    [SerializeReference] public BlackboardVariable<float> DistanceToPlayer;
    [SerializeReference] public BlackboardVariable<float> AttackRange;

    [SerializeReference] public BlackboardVariable<Boolean> IsAttacking;
    [SerializeReference] public BlackboardVariable<Boolean> BuildingInFront;

    [SerializeReference] public BlackboardVariable<float> jumpForceMultiplier;

    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;

    //[SerializeReference] public BlackboardVariable<Transform> GroundCheckFront;
    //[SerializeReference] public BlackboardVariable<Transform> GroundCheckBack;

    //[SerializeReference] public BlackboardVariable<float> roamMaxWaitTime;
    //[SerializeReference] public BlackboardVariable<float> roamWalkSpeed;
    //[SerializeReference] public BlackboardVariable<float> roamDistance;


    private Transform agentTransform;
    private Transform playerTransform;
    private BoxCollider2D agentCollider;
    private int prevTargetX;

    private List<NeighbourInfo> path;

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

    //private Vector2 lastTargetPos;
    //private float waitTimeCounter = 0f;
    //private int movingDirection = 1;

    protected override Status OnStart()
    {
        rb = Agent.Value.GetComponent<Rigidbody2D>();
        animator = Agent.Value.GetComponent<Animator>();

        agentTransform = AgentPos.Value;
        playerTransform = PlayerPos.Value;

        agentCollider = Agent.Value.GetComponent<BoxCollider2D>();
        groundLayerMask = LayerMask.GetMask("Terrain", "Building");
        buildingLayerMask = LayerMask.GetMask("Building");

        isFacingRight = Agent.Value.transform.rotation.y == 0f;

        gridManagerInstance = GridManager.Instance;

        //waitTimeCounter = 0f;

        UpdatePath();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        // Player moves or the grid is updated
        if (gridManagerInstance.WorldToGridPos(playerTransform.position).x != prevTargetX
            || gridManagerInstance.requireGridUpdate)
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

        // player not reachable
        if (path == null)
        {
            return Status.Failure;
        }

        // path completed
        if (currNodeIndex >= path.Count)
        {
            // Completed full path
            if (!isFollowingPartialPath)
            {
                Debug.Log("Chase: full path completed");
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                animator.Play("idle");

                return Status.Success;
            }

            // Completed partial path
            if (IsBuildingInFront())
            {
                Debug.Log("Chase: attacking building in front");

                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                animator.Play("idle");
                IsAttacking.Value = true;
                BuildingInFront.Value = true;

                return Status.Success;
            }
            else
            {
                Debug.Log("Chase: Partial path completed but no building in front");
                return Status.Failure;
            }
        }
        else
        {
            FollowPath();
            HandleFlip();
        }

        if (DistanceToPlayer.Value <= AttackRange.Value)
        {
            IsAttacking.Value = true;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }

    private void SearchTowardsTarget()
    {
        isFollowingPartialPath = false;

        List<NeighbourInfo> fullPath = Astar.Value.FindPath(agentTransform.position, playerTransform.position);
        if (fullPath != null)
        {
            path = fullPath;
            //lastTargetPos = playerTransform.position;

            ResetPathFollowState();
            return;
        }

        List<NeighbourInfo> partialPath = Astar.Value.FindPartialPath(agentTransform.position, playerTransform.position);
        if (partialPath != null)
        {
            path = partialPath;
            isFollowingPartialPath = true;
            //Vector2Int lastNodeGridPos = partialPath[^1].node.gridPos;
            //lastTargetPos = gridManagerInstance.GridToWorldPosCenter(lastNodeGridPos.x, lastNodeGridPos.y);

            ResetPathFollowState();
            return;
        }

        path = null;
    }

    private void UpdatePath()
    {
        SearchTowardsTarget();
        ResetPathFollowState();
    }

    private void FollowPath()
    {
        // path completed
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
                    // jumped but failed to reach target position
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
        prevTargetX = gridManagerInstance.WorldToGridPos(playerTransform.position).x;
    }

    // Roam back and forth if player not reachable but in sight (removed for now)
    /*private void RoamBackAndForth()
    {
        if (waitTimeCounter > 0f)
        {
            waitTimeCounter -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0, rb.linearVelocityY);
            animator.Play("idle");
            return;
        }

        HandleFlip();

        int targetPosGridPos = gridManagerInstance.WorldToGridPos(lastTargetPos).x;
        int currGridPos = gridManagerInstance.WorldToGridPos(agentTransform.position).x;

        if (movingDirection == 1) 
        {
            Debug.Log("Chase: going right");
            if ((isFacingRight && !IsWalkableInFront()) || (!isFacingRight && !IsWalkableBehind()) 
                || Math.Abs(currGridPos - targetPosGridPos) >= roamDistance.Value)
            {
                FlipRoamDirection();
            }
        }
        else if (movingDirection == -1)
        {
            Debug.Log("Chase: going left");
            if ((isFacingRight && !IsWalkableBehind()) || (!isFacingRight && !IsWalkableInFront())
                || Math.Abs(currGridPos - targetPosGridPos) >= roamDistance.Value)
            {
                FlipRoamDirection();
            }
        }

        rb.linearVelocity = new Vector2(movingDirection * roamWalkSpeed.Value, rb.linearVelocity.y);
        animator.Play("walk");
    }

    private void FlipRoamDirection()
    {
        movingDirection *= -1;

        float randomWaitTime = Random.Range(0f, 1f) * roamMaxWaitTime.Value;
        waitTimeCounter = randomWaitTime;

        Debug.Log("Chase: roaming change direction");
    }*/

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

    // For roaming
    /*private bool IsWalkableInFront()
    {
        Vector2 direction = isFacingRight ? new(1f, 0f) : new(-1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, groundLayerMask);

        float groundCheckLength = 0.2f;
        RaycastHit2D groundHit = Physics2D.Raycast(GroundCheckFront.Value.position, Vector2.down, groundCheckLength, groundLayerMask);

        return raycastHit.collider == null && groundHit.collider != null;
    }

    private bool IsWalkableBehind()
    {
        Vector2 direction = isFacingRight ? new(-1f, 0f) : new(1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, groundLayerMask);

        float groundCheckLength = 0.2f;
        RaycastHit2D groundHit = Physics2D.Raycast(GroundCheckBack.Value.position, Vector2.down, groundCheckLength, groundLayerMask);

        return raycastHit.collider == null && groundHit.collider != null;
    }*/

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
        Vector2 direction = (playerTransform.position - agentTransform.position).normalized;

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

