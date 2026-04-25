using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Decide EnemyState", story: "Decide EnemyState", category: "Action", id: "a24c5e45ca1dcedb1d06ad5057451bc5")]
public partial class DecideEnemyStateAction : Action
{

    [SerializeReference] public BlackboardVariable<float> Fear;

    [SerializeReference] public BlackboardVariable<Boolean> PlayerDetected;
    [SerializeReference] public BlackboardVariable<Boolean> HasLineOfSight;
    [SerializeReference] public BlackboardVariable<Vector2Int> LastKnownPlayerPos;

    [SerializeReference] public BlackboardVariable<EnemyState> State;

    [SerializeReference] public BlackboardVariable<float> panicEnterThreshold;
    [SerializeReference] public BlackboardVariable<float> panicExitThreshold;
    [SerializeReference] public BlackboardVariable<float> defensiveEnterThreshold;
    [SerializeReference] public BlackboardVariable<float> defensiveExitThreshold;

    [SerializeReference] public BlackboardVariable<EnemyController> EnemyController;


    protected override Status OnStart()
    {
        float fearValue = Fear.Value;
        bool hasLineOfSightValue = HasLineOfSight.Value;

        if (EnemyController.Value.isDamaged)
        {
            State.Value = EnemyState.Damaged;
        }
        else if (hasLineOfSightValue && fearValue >= panicEnterThreshold.Value) 
        {
            State.Value = EnemyState.Panic;
        }
        else if (hasLineOfSightValue && fearValue >= defensiveEnterThreshold.Value)
        {
            if (State.Value != EnemyState.Panic)
            {
                State.Value = EnemyState.Defensive;
            }
            else if (fearValue < panicExitThreshold.Value)
            {
                State.Value = EnemyState.Defensive;
            }
        }
        else if (hasLineOfSightValue && fearValue < defensiveEnterThreshold.Value)
        {
            if (State.Value != EnemyState.Defensive)
            {
                State.Value = EnemyState.Aggressive;
            }
            else if (fearValue < defensiveExitThreshold.Value)
            {
                State.Value = EnemyState.Aggressive;
            }
        }
        else if (!hasLineOfSightValue && LastKnownPlayerPos.Value != new Vector2Int(-1, -1))
        {
            State.Value = EnemyState.Search;
        }
        else
        {
            State.Value = EnemyState.Patrol;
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

