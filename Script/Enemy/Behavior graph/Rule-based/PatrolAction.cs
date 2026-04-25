using Mono.Cecil;
using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using Unity.VisualScripting;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Random = UnityEngine.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Patrol", story: "[Self] patrols", category: "Action", id: "67d8b6dcd4644c12ff04ee05aaa4dce9")]
public partial class PatrolAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;

    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;
    [SerializeReference] public BlackboardVariable<List<GameObject>> Waypoints;
    [SerializeReference] public BlackboardVariable<float> WaypointWaitTime;

    [SerializeReference] public BlackboardVariable<int> horizontalCheckDistance;
    [SerializeReference] public BlackboardVariable<float> jumpForceMultiplier;
    [SerializeReference] public BlackboardVariable<float> patrolSpeed;

    private Transform agentTransform;
    private BoxCollider2D agentCollider;

    private int currWaypoint;
    private Vector2 currTargetPos;
    private bool isWaiting;
    private float waypointWaitCounter;

    private List<NeighbourInfo> path;

    private Vector2Int prevJumpTarget;
    private int currNodeIndex = 0;
    private bool hasJumped = false;
    private NeighbourInfo nextNode;

    private LayerMask groundLayerMask;

    private bool isFacingRight = true;
    private bool isJumping = false;
    private bool updatePathBuffer = false;

    private Rigidbody2D rb;
    private Animator animator;
    private GridManager gridManagerInstance;

    protected override Status OnStart()
    {
        rb = Agent.Value.GetComponent<Rigidbody2D>();
        animator = Agent.Value.GetComponent<Animator>();

        agentTransform = AgentPos.Value;

        agentCollider = Agent.Value.GetComponent<BoxCollider2D>();
        groundLayerMask = LayerMask.GetMask("Terrain", "Building");

        gridManagerInstance = GridManager.Instance;

        isFacingRight = Agent.Value.transform.rotation.y == 0f;

        currWaypoint = -1;
        isWaiting = false;
        waypointWaitCounter = 0f;

        SearchForNextWaypoint();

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

        if (waypointWaitCounter > 0f)
        {
            waypointWaitCounter -= Time.deltaTime;
        }
        else if (waypointWaitCounter <= 0f && isWaiting)
        {
            isWaiting = false;
            SearchForNextWaypoint();
        } 

        if (!isWaiting)
        {
            if (gridManagerInstance.WorldToGridPos(agentTransform.position).x == gridManagerInstance.WorldToGridPos(currTargetPos).x)
            {
                isWaiting = true;
                waypointWaitCounter = WaypointWaitTime.Value;

                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                animator.Play("idle");
            }
            else
            {
                FollowPath();
                HandleFlip();
            }
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }

    private void UpdatePath()
    {
        List<NeighbourInfo> reviewPath = Astar.Value.FindPath(agentTransform.position, currTargetPos);

        // target pos not reachable anymore
        if (reviewPath == null)
        {
            SearchForNextWaypoint();
        }
        else
        {
            path = reviewPath;
        }

        Debug.Log("Patrol: update path: " + gridManagerInstance.WorldToGridPos(currTargetPos));

        currNodeIndex = 1;
        hasJumped = false;
        isJumping = false;
    }

    private void SearchForNextWaypoint()
    {
        List<int> reachableWaypoints = new();

        for (int i = 0; i < Waypoints.Value.Count; i++)
        {
            Vector2 waypointPos = Waypoints.Value[i].transform.position;
            if (i != currWaypoint && Astar.Value.FindPath(agentTransform.position, waypointPos) != null)
            {
                reachableWaypoints.Add(i);
            }
        }

        if (reachableWaypoints.Count == 0)
        {
            HandleUnreachableWaypoints();
        } 
        else
        {
            // Randomly chooses a reachable waypoint
            int chosenWaypoint = Random.Range(0, reachableWaypoints.Count);
            currWaypoint = reachableWaypoints[chosenWaypoint];
            currTargetPos = Waypoints.Value[currWaypoint].transform.position;
        }

        path = Astar.Value.FindPath(agentTransform.position, currTargetPos);

        currNodeIndex = 1;
        hasJumped = false;
        isJumping = false;

        Debug.Log("Patrol: search for next: " + GridManager.Instance.WorldToGridPos(currTargetPos));
    }

    // Choose a reachable point within horizontalCheckDistance as target and update currTargetPos
    private void HandleUnreachableWaypoints()
    {
        Debug.Log("Patrol: waypoints unreachable");

        // expand by xRange (horizontally) and yRange (vertically) to both directions 
        int xRange = horizontalCheckDistance.Value;
        int yRange = Astar.Value.maxJumpHeight;

        Vector2Int center = GridManager.Instance.WorldToGridPos(AgentPos.Value.position);
        int centerX = center.x;
        int centerY = center.y;

        int characterHeight = Astar.Value.characterHeight;

        // 1 or -1
        int direction = Random.Range(0, 2) * 2 - 1;

        for (int i = 0; i <= 1; i++)
        {
            // another side
            if (i == 1)
            {
                direction *= -1;
            }

            for (int x = xRange; x >= 1; x--)
            {
                int currX = direction * x + centerX;

                for (int y = centerY - yRange; y <= centerY + yRange; y++)
                {
                    Vector2Int gridPos = new(currX, y);

                    if (!GridManager.Instance.IsInsideGrid(gridPos)) { continue; }

                    Vector2 worldPos = GridManager.Instance.GridToWorldPosCenter(currX, y);

                    GridNode node = GridManager.Instance.GetNodeFromWorld(worldPos);
                    if (node == null || !node.isWalkable) { continue; }

                    if (!GridManager.Instance.CanFitVertically(characterHeight, worldPos)) { continue; }

                    List<NeighbourInfo> pathToTarget = Astar.Value.FindPath(AgentPos.Value.position, worldPos);

                    if (pathToTarget != null)
                    {
                        currTargetPos = worldPos;
                        path = pathToTarget;

                        return;
                    }
                }
            }
        }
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
        Vector2 nextNodeWorldPos = GridManager.Instance.GridToWorldPosCenter(nextNodeGridPos.x, nextNodeGridPos.y);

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
                else if (isGrounded && hasJumped && (GridManager.Instance.WorldToGridPos(agentTransform.position).y != nextNodeGridPos.y))
                {
                    // Jumped but failed to reach target position
                    UpdatePath();
                }
                else
                {
                    MoveHorizontallyInAirToNextNode(dir);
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
        if (GridManager.Instance.WorldToGridPos(agentTransform.position).x == nextNodeGridPos.x)
        {
            currNodeIndex++;
            hasJumped = false;
            isJumping = false;
        }
    }

    private bool IsGrounded()
    {
        float extraLength = 0.1f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, Vector2.down, extraLength, groundLayerMask);

        return raycastHit.collider != null;
    }

    private void WalkToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * patrolSpeed.Value, rb.linearVelocityY);
    }

    private void JumpToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, Astar.Value.jumpForce * jumpForceMultiplier);

        isJumping = true;
    }

    private void FallToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, rb.linearVelocityY);
    }

    private void MoveHorizontallyInAirToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(direction * Astar.Value.moveSpeed, rb.linearVelocityY);
    }

    private void HandleFlip()
    {
        Vector2 direction;

        if (currTargetPos != null)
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

