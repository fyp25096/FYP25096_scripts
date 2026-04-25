using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyChaser : MonoBehaviour
{
    public Transform target;
    public Transform source;
    private int prevTargetX;

    private List<NeighbourInfo> path;

    public AstarPathfinding astar;
    public int currNodeIndex = 0;
    private bool isPathComplete = false;
    private bool hasJumped = false;

    [SerializeField] private float moveDistanceThreshold;
    [SerializeField] private float jumpDistanceThreshold;
    [SerializeField] private float jumpForceMultiplier;
    [SerializeField] private float moveSpeedMultiplier;
    [SerializeField] private float jumpMoveSpeedMultiplier;

    [SerializeField] private LayerMask groundLayerMask;

    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private BoxCollider2D boxCollider;

    private NeighbourInfo nextNode;

    private bool isFacingRight = true;
    private bool isJumping = false;
    private bool updatePathBuffer = false;

    private float lastUpdateTime;
    private float pathUpdateInterval;

    private void OnEnable()
    {
        path = null;
    }

    private void Update()
    {
        if (GridManager.Instance.WorldToGridPos(target.position).x != prevTargetX
            || GridManager.Instance.requireGridUpdate)
        {
            if (isJumping)
            {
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

            Debug.Log("Pathfind: JUMP BUFFER CONSUMED");
        }

        if (path == null || isPathComplete)
        {
            Debug.Log("Pathfind: " + isJumping + " " + updatePathBuffer);
            Debug.Log("Pathfind: path null");

            // TODO: change
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

            return;
        }

        FollowPath();

        Vector2 direction = (target.position - source.position).normalized;

        if (direction.x >= 0 && !isFacingRight)
        {
            Flip();
        }
        else if (direction.x < 0 && isFacingRight)
        {
            Flip();
        }
    }

    // delete
    private void Start()
    {
        UpdatePath();
    }

    // updated when
    public void UpdatePath()
    {
        path = astar.FindPath(source.position, target.position);
        currNodeIndex = 1;
        isPathComplete = false;
        prevTargetX = GridManager.Instance.WorldToGridPos(target.position).x;
        hasJumped = false;
        isJumping = false;

        Debug.Log("Pathfind: path updated");
    }

    private void FollowPath()
    {
        nextNode = null;
        if (currNodeIndex < path.Count)
        {
            nextNode = path[currNodeIndex];
        }
        else
        {
            Debug.Log("Pathfind: currIndex: " + currNodeIndex + " pathCount: " + path.Count);
            return;
        }

        Vector2Int nextNodeGridPos = nextNode.node.gridPos;
        Vector2 nextNodeWorldPos = GridManager.Instance.GridToWorldPosCenter(nextNodeGridPos.x, nextNodeGridPos.y);

        Vector2 direction = (nextNodeWorldPos - (Vector2)source.position).normalized;
        float dir = direction.x >= 0 ? 1 : -1;

        bool isGrounded = IsGrounded();
        //float distanceThreshold = 0f;

        switch (nextNode.movementType)
        {
            case MovementType.WALK:
                WalkToNextNode(dir);
                //distanceThreshold = moveDistanceThreshold;
                break;

            case MovementType.JUMP:
                if (isGrounded && !hasJumped)
                {
                    JumpToNextNode(dir);
                }
                else if (isGrounded && hasJumped && (GridManager.Instance.WorldToGridPos(source.position).y != nextNodeGridPos.y))
                {
                    UpdatePath();
                    Debug.Log("Pathfind: JUMPING FAILED");
                }
                else
                {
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

                //distanceThreshold = jumpDistanceThreshold;
                break;

            case MovementType.FALL:
                FallToNextNode(dir);
                //distanceThreshold = moveDistanceThreshold;
                break;
        }

        if (GridManager.Instance.WorldToGridPos(source.position).x == nextNodeGridPos.x)
        {
            Debug.Log("Pathfind: node reached");
            currNodeIndex++;
            hasJumped = false;

            isJumping = false;

            if (currNodeIndex >= path.Count)
            {
                isPathComplete = true;
            }
        }

        /*if (Vector2.Distance(source.position, nextNodeWorldPos) < distanceThreshold && isGrounded)
        {
            Debug.Log("Pathfind: node reached");
            currNodeIndex++;
            hasJumped = false;

            if (currNodeIndex >= path.Count)
            {
                isPathComplete = true;
            }
        }*/
    }

    private void FixedUpdate()
    {
        
    }

    private bool IsGrounded()
    {
        float extraLength = 0.1f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(boxCollider.bounds.center, boxCollider.bounds.size, 0f, Vector2.down, extraLength, groundLayerMask);

        return raycastHit.collider != null;
    }

    private void WalkToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(moveSpeedMultiplier * direction * astar.moveSpeed, rb.linearVelocityY);
        //isJumping = false;

        Debug.Log("Pathfind: walking");
    }

    private void JumpToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(jumpMoveSpeedMultiplier * direction * astar.moveSpeed, astar.jumpForce * jumpForceMultiplier);
        isJumping = true;

        Debug.Log("Pathfind: jumping");
    }

    private void FallToNextNode(float direction)
    {
        rb.linearVelocity = new Vector2(moveSpeedMultiplier * direction * astar.moveSpeed, rb.linearVelocityY);
        //isJumping = false;

        Debug.Log("Pathfind: falling");
    }

    private void Flip()
    {
        float newDirection = isFacingRight ? 180f : 0f;

        isFacingRight = !isFacingRight;

        Vector3 rotation = new(transform.rotation.x, newDirection, transform.rotation.z);
        transform.rotation = Quaternion.Euler(rotation);
    }

    private void OnDrawGizmos()
    {
        if (path != null)
        {
            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int gridPos1 = path[i].node.gridPos;
                if (i != path.Count - 1)
                {
                    Vector2Int gridPos2 = path[i + 1].node.gridPos;

                    Debug.DrawLine(
                        GridManager.Instance.GridToWorldPosCenter(gridPos1.x, gridPos1.y),
                        GridManager.Instance.GridToWorldPosCenter(gridPos2.x, gridPos2.y),
                        Color.green,
                        0.1f
                    );
                }

                MovementType movement = path[i].movementType;
                Color color = Color.white;

                if (movement == MovementType.WALK)
                {
                    color = Color.red;
                }
                else if (movement == MovementType.FALL)
                {
                    color = Color.blue;
                }
                else if (movement == MovementType.JUMP)
                {
                    color = Color.green;
                }

                Debug.DrawRay(GridManager.Instance.GridToWorldPosCenter(gridPos1.x, gridPos1.y), Vector3.down * 0.1f, color);
            }
            if (nextNode != null) 
            {
                Debug.DrawRay(GridManager.Instance.GridToWorldPosCenter(nextNode.node.gridPos.x, nextNode.node.gridPos.y), Vector3.up * 0.5f, Color.white);
            }
        }
    }
}
