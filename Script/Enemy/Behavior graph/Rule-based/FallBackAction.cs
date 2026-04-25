using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Random = UnityEngine.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "FallBack", story: "[Self] falls back", category: "Action", id: "63bd812659ec1ab0bd5020945522c0cd")]
public partial class FallBackAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;
    [SerializeReference] public BlackboardVariable<float> DodgeBackCD;

    [SerializeReference] public BlackboardVariable<float> dashSpeed;
    [SerializeReference] public BlackboardVariable<float> dashMinTime;
    [SerializeReference] public BlackboardVariable<float> dashMaxTime;
    [SerializeReference] public BlackboardVariable<float> dashCD;

    private float dashTimeCounter = 0f;
    private float dashTime = 0f;
    private float dashDirection = 0;

    private Transform agentTransform;
    private Transform playerTransform;

    private Rigidbody2D rb;
    private Animator animator;

    protected override Status OnStart()
    {
        rb = Agent.Value.GetComponent<Rigidbody2D>();
        animator = Agent.Value.GetComponent<Animator>();

        agentTransform = AgentPos.Value;
        playerTransform = PlayerPos.Value;

        DodgeBackCD.Value = dashCD.Value;

        // Randomly choose dash time -> random distance
        dashTime = Random.Range(0f, 1f) * (dashMaxTime.Value - dashMinTime.Value) + dashMinTime.Value;
        dashTimeCounter = 0f;

        Vector2 direction = (playerTransform.position - agentTransform.position).normalized;

        if (direction.x > 0f)
        {
            dashDirection = -1;
        }
        else if (direction.x < 0f) 
        {
            dashDirection = 1;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (dashTimeCounter >= dashTime)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocityY);
            animator.Play("idle");
            return Status.Success;
        }

        dashTimeCounter += Time.deltaTime;
        animator.Play("dash");

        rb.linearVelocity = new Vector2(dashSpeed.Value * dashDirection, 0);

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }
}

