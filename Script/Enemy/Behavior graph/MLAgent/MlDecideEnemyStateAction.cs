using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "MLDecideEnemyState", story: "Decide ML [EnemyState]", category: "Action", id: "ed514e419146f31f2385f93c7e01a847")]
public partial class MlDecideEnemyStateAction : Action
{
    [SerializeReference] public BlackboardVariable<Boolean> HasLineOfSight;
    [SerializeReference] public BlackboardVariable<Vector2Int> LastKnownPlayerPos;

    [SerializeReference] public BlackboardVariable<MLEnemyState> State;

    [SerializeReference] public BlackboardVariable<EnemyController> EnemyController;

    protected override Status OnStart()
    {
        bool hasLineOfSightValue = HasLineOfSight.Value;

        if (EnemyController.Value.isDamaged)
        {
            State.Value = MLEnemyState.Damaged;
        }
        else if (hasLineOfSightValue)
        {
            State.Value = MLEnemyState.MLBrain;
        }
        else if (!hasLineOfSightValue && LastKnownPlayerPos.Value != new Vector2Int(-1, -1))
        {
            State.Value = MLEnemyState.Search;
        }
        else
        {
            State.Value = MLEnemyState.Patrol;
        }

        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

