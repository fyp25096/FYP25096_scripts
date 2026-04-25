using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Random = UnityEngine.Random;
using UnityEditor.Build;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "KeepDistance", story: "[Self] keeps distance from [Player]", category: "Action", id: "2d30407eb76632237aeafb84a7c9b63a")]
public partial class KeepDistanceAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<GameObject> Player;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;

    [SerializeReference] public BlackboardVariable<Transform> GroundCheckFront;
    [SerializeReference] public BlackboardVariable<Transform> GroundCheckBack;

    [SerializeReference] public BlackboardVariable<float> moveSpeed;
    [SerializeReference] public BlackboardVariable<float> desiredDistance; // set it to be larger than fall back distance
    [SerializeReference] public BlackboardVariable<float> graceDistance;
    [SerializeReference] public BlackboardVariable<float> disengageDistance;

    [SerializeReference] public BlackboardVariable<float> maxKeepDistanceTime;

    [SerializeReference] public BlackboardVariable<float> kiteSpeed;
    [SerializeReference] public BlackboardVariable<float> kiteInterval;
    [SerializeReference] public BlackboardVariable<float> kiteChance;

    private Rigidbody2D rb;
    private Animator animator;

    private Transform agentTransform;
    private Transform playerTransform;
    private BoxCollider2D agentCollider;

    private LayerMask groundLayerMask;

    private bool isFacingRight = true;

    private float timeTillComplete = 0f;
    private float timeCounter = 0f;

    private float kiteCD = 0f;
    private float kiteDirection = 0f;


    protected override Status OnStart()
    {
        rb = Agent.Value.GetComponent<Rigidbody2D>();
        animator = Agent.Value.GetComponent<Animator>();

        agentTransform = AgentPos.Value;
        playerTransform = PlayerPos.Value;

        agentCollider = Agent.Value.GetComponent<BoxCollider2D>();
        groundLayerMask = LayerMask.GetMask("Terrain", "Building");

        isFacingRight = Agent.Value.transform.rotation.y == 0f;

        timeCounter = 0f;
        timeTillComplete = Random.Range(0.5f, 1f) * maxKeepDistanceTime.Value;

        kiteCD = 0f;
        kiteDirection = 0f;

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        HandleFlip();

        if (timeCounter < timeTillComplete)
        {
            timeCounter += Time.deltaTime;
        }
        else
        {
            return Status.Success;
        }

        if (kiteCD > 0f)
        {
            kiteCD -= Time.deltaTime;
        }

        float distance = playerTransform.position.x - agentTransform.position.x;
        float difference = Math.Abs(distance) - desiredDistance.Value;
        float playerDirection = Mathf.Sign(distance);  // +: right, -: left

        float targetVelocity = 0f;

        if (Mathf.Abs(difference) > disengageDistance.Value)
        {
            return Status.Failure;
        }

        // graceDistance < difference < disengageDistance
        if (Mathf.Abs(difference) > graceDistance.Value)
        {
            float moveDirection = difference < 0f ? -playerDirection : playerDirection;  // too close : too far

            if (CanMoveInDirection(moveDirection))
            {
                targetVelocity = moveDirection * moveSpeed.Value;
            }
            else
            {
                Debug.Log("Kite: not walkable behind");
                return Status.Failure;
            }
        }
        else
        {
            ChooseKiteDirection();

            if (CanMoveInDirection(kiteDirection))
            {
                Debug.Log("Kite: moving in chosen direction");
                targetVelocity = kiteDirection * kiteSpeed.Value;
            }
            else
            {
                // try another direction
                if (CanMoveInDirection(-kiteDirection))
                {
                    Debug.Log("Kite: moving in another direction");
                    targetVelocity = -kiteDirection * kiteSpeed.Value;
                }
                else
                {
                    targetVelocity = 0f;
                }
            }
        }

        if (targetVelocity != 0f)
        {
            animator.Play("walk");
        }
        else
        {
            animator.Play("idle");
        }

        rb.linearVelocity = new Vector2(targetVelocity, rb.linearVelocityY);

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }

    private bool CanMoveInDirection(float direction)
    {
        if (direction == 1f)
        {
            return isFacingRight ? IsWalkableInFront() : IsWalkableBehind();
        }
        else if (direction == -1f)
        {
            return isFacingRight ? IsWalkableBehind() : IsWalkableInFront();
        }

        return false;
    }

    // not obstacle and not ledge in front
    private bool IsWalkableInFront()
    {
        Vector2 direction = isFacingRight ? new(1f, 0f) : new(-1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, groundLayerMask);

        float groundCheckLength = 1.2f;
        RaycastHit2D groundHit = Physics2D.Raycast(GroundCheckFront.Value.position, Vector2.down, groundCheckLength, groundLayerMask);

        return raycastHit.collider == null && groundHit.collider != null;
    }

    // not obstacle and not ledge behind
    private bool IsWalkableBehind()
    {
        Vector2 direction = isFacingRight ? new(-1f, 0f) : new(1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, groundLayerMask);

        float groundCheckLength = 1.2f;
        RaycastHit2D groundHit = Physics2D.Raycast(GroundCheckBack.Value.position, Vector2.down, groundCheckLength, groundLayerMask);

        return raycastHit.collider == null && groundHit.collider != null;
    }

    private void ChooseKiteDirection()
    {
        if (kiteCD > 0f)
        {
            return;
        }
        kiteCD = Random.Range(0.5f, 1f) * kiteInterval.Value;

        if (Random.Range(0f, 1f) > kiteChance.Value)
        {
            kiteDirection = 0f;
            return;
        }

        // randomly chooses left or right
        kiteDirection = Random.Range(0f, 1f) > 0.5f ? 1 : -1;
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

