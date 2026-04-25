using System;
using System.Collections.Generic;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "MLPick", story: "Let MLAgent pick action", category: "Action", id: "382b303a0593d2e4db1cab533bfeff77")]
public partial class MlPickAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;
    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;

    [SerializeReference] public BlackboardVariable<EnemyController> EnemyController;
    [SerializeReference] public BlackboardVariable<EnemyAgent> EnemyAgent;

    [SerializeReference] public BlackboardVariable<EnemyActionEnum> EnemyAction;

    protected override Status OnStart()
    {
        List<NeighbourInfo> path = Astar.Value.FindPath(AgentPos.Value.position, PlayerPos.Value.position);
        Boolean isPlayerReachable = path != null;

        EnemyController.Value.isPlayerReachable = isPlayerReachable;

        EnemyAgent.Value.actionChosen = false;
        EnemyAgent.Value.RequestDecision();

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (EnemyAgent.Value.actionChosen)
        {
            EnemyAction.Value = EnemyAgent.Value.action;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
    }
}

