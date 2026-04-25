using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using System.Collections.Generic;
using Random = UnityEngine.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "PickAction", story: "Picks a random action with weights", category: "Action", id: "6e46f5e01a51abc3fb91b83fefe926fd")]
public partial class PickAction : Action
{
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;
    [SerializeReference] public BlackboardVariable<AstarPathfinding> Astar;

    [SerializeReference] public BlackboardVariable<float> normalMeleeAttackWeight;
    [SerializeReference] public BlackboardVariable<float> heavyMeleeAttackWeight;
    [SerializeReference] public BlackboardVariable<float> rangedAttackWeight;
    [SerializeReference] public BlackboardVariable<float> fallBackWeight;
    [SerializeReference] public BlackboardVariable<float> keepDistanceWeight;
    [SerializeReference] public BlackboardVariable<float> repositionWeight;

    [SerializeReference] public BlackboardVariable<float> fallBackDistanceThreshold; // too close -> fallback
    [SerializeReference] public BlackboardVariable<float> repositionDistanceThreshold; // too close -> reposition

    [SerializeReference] public BlackboardVariable<float> MeleeAttackRange;
    [SerializeReference] public BlackboardVariable<float> AttackCD;
    [SerializeReference] public BlackboardVariable<float> DodgeBackCD;
    [SerializeReference] public BlackboardVariable<float> DistanceToPlayer;

    [SerializeReference] public BlackboardVariable<EnemyActionEnum> EnemyAction;


    protected override Status OnStart()
    {
        List<EnemyActionEnum> availableActions = new();

        // Check if the player is reachable and add available actions accordingly
        List<NeighbourInfo> path = Astar.Value.FindPath(AgentPos.Value.position, PlayerPos.Value.position);
        Boolean isPlayerReachable = path != null;

        if (AttackCD.Value <= 0f)
        {
            if (isPlayerReachable)
            {
                availableActions.Add(EnemyActionEnum.NormalMeleeAttack);
                availableActions.Add(EnemyActionEnum.HeavyMeleeAttack);
            }
            
            availableActions.Add(EnemyActionEnum.RangedAttack);
        }

        if (DistanceToPlayer.Value <= fallBackDistanceThreshold.Value && DodgeBackCD.Value <= 0f)
        {
            availableActions.Add(EnemyActionEnum.Fallback);
        }

        if (DistanceToPlayer.Value <= repositionDistanceThreshold.Value)
        {
            availableActions.Add(EnemyActionEnum.Reposition);
        }

        availableActions.Add(EnemyActionEnum.KeepDistance);

        float totalWeight = 0f;
        foreach (EnemyActionEnum action in availableActions)
        {
            totalWeight += GetActionWeight(action);
        }

        // Randomly pick an action based on the weights
        float random = Random.Range(0f, 1f) * totalWeight;
        float cumulativeWeight = 0f;

        foreach (EnemyActionEnum action in availableActions)
        {
            cumulativeWeight += GetActionWeight(action);

            if (random <= cumulativeWeight)
            {
                EnemyAction.Value = action;
                return Status.Success;
            }
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }

    private float GetActionWeight(EnemyActionEnum action)
    {
        switch (action)
        {
            case EnemyActionEnum.NormalMeleeAttack:
                return normalMeleeAttackWeight.Value;

            case EnemyActionEnum.HeavyMeleeAttack:
                return heavyMeleeAttackWeight.Value;

            case EnemyActionEnum.RangedAttack:
                return rangedAttackWeight.Value;

            case EnemyActionEnum.Fallback:
                return fallBackWeight.Value;

            case EnemyActionEnum.KeepDistance:
                return keepDistanceWeight.Value;

            case EnemyActionEnum.Reposition:
                return repositionWeight.Value;
        }

        return 0f;
    }
}

