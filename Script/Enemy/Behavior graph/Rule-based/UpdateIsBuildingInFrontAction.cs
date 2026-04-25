using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "UpdateIsBuildingInFront", story: "Update IsBuildingInFront", category: "Action", id: "b4608dd513709b3faa8cb933dd1c69fc")]
public partial class UpdateIsBuildingInFrontAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<bool> BuildingInFront;

    private bool isFacingRight = false;

    private BoxCollider2D agentCollider;
    private LayerMask buildingLayerMask;

    protected override Status OnStart()
    {
        isFacingRight = Agent.Value.transform.rotation.y == 0f;
        agentCollider = Agent.Value.GetComponent<BoxCollider2D>();
        buildingLayerMask = LayerMask.GetMask("Building");

        BuildingInFront.Value = IsBuildingInFront();
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }

    private bool IsBuildingInFront()
    {
        Vector2 direction = isFacingRight ? new(1f, 0f) : new(-1, 0f);
        float extraLength = 0.5f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(agentCollider.bounds.center, agentCollider.bounds.size, 0f, direction, extraLength, buildingLayerMask);

        return raycastHit.collider != null;
    }
}

