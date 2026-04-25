using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEditor.SearchService;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Random = UnityEngine.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Reposition", story: "repositions", category: "Action", id: "1c18119c16c7b678b518700bd696f053")]
public partial class RepositionAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;

    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;

    [SerializeReference] public BlackboardVariable<Boolean> BuildingInFront;

    [SerializeReference] public BlackboardVariable<float> jumpForceMultiplier;
    [SerializeReference] public BlackboardVariable<float> repositionDistance;

    private Transform agentTransform;
    private BoxCollider2D agentCollider;
    private Transform playerTransform;

    private List<NeighbourInfo> path;

    private Vector2 currTargetPos;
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

        UpdateTargetPos();

        if (currTargetPos == nullTargetPos) { return Status.Failure; }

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
                Debug.Log("Reposition: full path completed");
                return Status.Success;
            }

            Debug.Log("Reposition: partial path completed");
            if (IsBuildingInFront())
            {
                Debug.Log("Reposition: attacking building in front");
                BuildingInFront.Value = true;

                return Status.Success;
            }
            else
            {
                Debug.Log("Reposition: Partial path completed but no building in front");
                return Status.Success;
            }
        }
        else
        {
            FollowPath();
            HandleFlip();
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        animator.Play("idle");
    }

    // Choose a reachable target pos and update currTargetPos
    private void UpdateTargetPos()
    {
        Vector2 directionToPlayer = (playerTransform.position - agentTransform.position).normalized;

        int targetDirection = directionToPlayer.x > 0f ? -1 : 1;  // opposite direction

        // randomly chooses horizontal distance
        int xRange = (int)(Random.Range(0.5f, 1f) * repositionDistance.Value);
        int yRange = Astar.Value.maxJumpHeight;

        int characterHeight = Astar.Value.characterHeight;

        Vector2Int currPos = GridManager.Instance.WorldToGridPos(AgentPos.Value.position);

        for (int x = xRange; x >= 1; x--)
        {
            int currX = targetDirection * x + currPos.x;

            for (int y = currPos.y - yRange; y <= currPos.y + yRange; y++)
            {
                Vector2Int gridPos = new(currX, y);

                if (!GridManager.Instance.IsInsideGrid(gridPos)) { continue; }

                Vector2 worldPos = GridManager.Instance.GridToWorldPosCenter(currX, y);

                GridNode node = GridManager.Instance.GetNodeFromWorld(worldPos);
                if (node == null || !node.isWalkable) { continue; }

                if (!GridManager.Instance.CanFitVertically(characterHeight, worldPos)) { continue; }

                List<NeighbourInfo> pathToTarget = Astar.Value.FindPartialPath(AgentPos.Value.position, worldPos);

                if (pathToTarget != null)
                {
                    currTargetPos = worldPos;

                    return;
                }
            }
        }

        currTargetPos = nullTargetPos;
    }

    private void SearchTowardsTarget()
    {
        if (currTargetPos == nullTargetPos)
        {
            path = null;
            return;
        }

        isFollowingPartialPath = false;

        List<NeighbourInfo> fullPath = Astar.Value.FindPath(agentTransform.position, currTargetPos);
        if (fullPath != null)
        {
            Debug.Log("Reposition: full path found");
            path = fullPath;

            Vector2Int lastNodeGridPos = fullPath[^1].node.gridPos;
            currTargetPos = gridManagerInstance.GridToWorldPosCenter(lastNodeGridPos.x, lastNodeGridPos.y);

            ResetPathFollowState();
            return;
        }

        List<NeighbourInfo> partialPath = Astar.Value.FindPartialPath(agentTransform.position, currTargetPos);
        if (partialPath != null)
        {
            Debug.Log("Reposition: partial path found");

            path = partialPath;
            isFollowingPartialPath = true;
            Vector2Int lastNodeGridPos = partialPath[^1].node.gridPos;
            currTargetPos = gridManagerInstance.GridToWorldPosCenter(lastNodeGridPos.x, lastNodeGridPos.y);

            ResetPathFollowState();
            return;
        }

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
            Debug.Log("Reposition: currTargetPos == nullTargetPos");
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

