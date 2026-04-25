using System;
using Unity.Behavior;
using Unity.Properties;
using Unity.VisualScripting;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "DetectPlayer", story: "Update [PlayerDetected] and [hasLineOfSight]", category: "Action", id: "dd703a5c1ebde61d2a6cd1f62b91cd93")]
public partial class DetectPlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<bool> PlayerDetected;
    [SerializeReference] public BlackboardVariable<bool> HasLineOfSight;
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentSight;
    [SerializeReference] public BlackboardVariable<GameObject> Player;

    [SerializeReference] public BlackboardVariable<float> detectRadius;
    [SerializeReference] public BlackboardVariable<float> chaseRadius;

    [SerializeReference] public BlackboardVariable<float> rayCount;
    [SerializeReference] public BlackboardVariable<float> raySpread;

    private LayerMask playerLayerMask;
    private LayerMask enemySightLayerMask;


    protected override Status OnStart()
    {
        // Update PlayerDetected
        playerLayerMask = LayerMask.GetMask("Player");

        float currRadius = PlayerDetected.Value ? chaseRadius.Value : detectRadius.Value;
        Collider2D player = Physics2D.OverlapCircle(Agent.Value.transform.position, currRadius, playerLayerMask);

        PlayerDetected.Value = player != null;


        // Update HasLineOfSight
        bool lineOfSight = false;

        Vector3 sightPos = AgentSight.Value.position;
        Vector2 direction = (Player.Value.transform.position - sightPos).normalized;

        float startingAngle = -raySpread.Value * Mathf.Floor(rayCount.Value / 2);
        enemySightLayerMask = LayerMask.GetMask("Player", "Terrain", "Spike", "Building");

        for (float angle = startingAngle; angle <= Mathf.Abs(startingAngle); angle += raySpread.Value)
        {
            Vector2 rayDirection = Quaternion.Euler(0, 0, angle) * direction.normalized;
            RaycastHit2D hit = Physics2D.Raycast(sightPos, rayDirection, chaseRadius.Value, enemySightLayerMask);

            if (hit.collider != null)
            {
                if ((playerLayerMask & (1 << hit.collider.gameObject.layer)) != 0)
                {
                    //Debug.DrawLine(sightPos, hit.point, Color.green);
                    lineOfSight = true;
                    break;
                }
                /*else
                {
                    Debug.DrawLine(sightPos, hit.point, Color.red);
                }*/
            }
        }
        HasLineOfSight.Value = lineOfSight;

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

