using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Update Conditions", story: "Update Conditions", category: "Action", id: "288b18600224b63c4f5ad45d75acf651")]
public partial class UpdateConditionsAction : Action
{

    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Transform> AgentPos;
    [SerializeReference] public BlackboardVariable<Transform> PlayerPos;

    [SerializeReference] public BlackboardVariable<float> DistanceToPlayer;
    [SerializeReference] public BlackboardVariable<Boolean> PlayerDetected;
    [SerializeReference] public BlackboardVariable<Boolean> HasLineOfSight;
    [SerializeReference] public BlackboardVariable<Vector2Int> LastKnownPlayerPos;

    [SerializeReference] public BlackboardVariable<float> AttackCD;
    [SerializeReference] public BlackboardVariable<float> DodgeBackCD;
    [SerializeReference] public BlackboardVariable<float> SearchTimeCounter;

    [SerializeReference] public BlackboardVariable<float> Fear;
    [SerializeReference] public BlackboardVariable<EnemyController> EnemyController;

    [SerializeReference] public BlackboardVariable<float> baseFear;

    [SerializeReference] public BlackboardVariable<float> lowHpFearMultiplier;

    [SerializeReference] public BlackboardVariable<float> proximityFearThreshold; // only increase fear when fear is above threshold
    [SerializeReference] public BlackboardVariable<float> proximityFearMultiplier;
    [SerializeReference] public BlackboardVariable<float> increaseFearDistance;

    [SerializeReference] public BlackboardVariable<float> bravery; // Range 0 - 2, larger braver -> fear increase slower
    [SerializeReference] public BlackboardVariable<float> fearRiseSpeed; // Range 0 - 1 larger faster
    [SerializeReference] public BlackboardVariable<float> fearFallSpeed; 

    [SerializeReference] public BlackboardVariable<float> landedAttackFearBoost;
    [SerializeReference] public BlackboardVariable<float> attackedFearBoost;

    [SerializeReference] public BlackboardVariable<Boolean> HasAlly;
    [SerializeReference] public BlackboardVariable<float> allyRadius;
    [SerializeReference] public BlackboardVariable<float> hasAllyBraveryBoost;
    private LayerMask enemyLayerMask;


    protected override Status OnStart()
    {
        /* Update DistanceToPlayer */
        DistanceToPlayer.Value = Vector2.Distance(AgentPos.Value.position, PlayerPos.Value.position);
        EnemyController.Value.distanceToPlayer = DistanceToPlayer.Value;

        /* Update LastKnownPlayerPos */
        if (PlayerDetected.Value && HasLineOfSight.Value)
        {
            Vector2Int gridPos = GridManager.Instance.WorldToGridPos(PlayerPos.Value.position);
            LastKnownPlayerPos.Value = new(gridPos.x, gridPos.y);
        }

        /* Update AttackCD */
        if (AttackCD.Value > 0)
        {
            AttackCD.Value -= Time.deltaTime;
        }
        EnemyController.Value.currAttackCD = AttackCD.Value;

        /* Update DodgeBackCD */
        if (DodgeBackCD.Value > 0)
        {
            DodgeBackCD.Value -= Time.deltaTime;
        }
        EnemyController.Value.currDodgeBackCD = DodgeBackCD.Value;

        /* Update SearchTimeCounter */
        if (SearchTimeCounter.Value > 0)
        {
            SearchTimeCounter.Value -= Time.deltaTime;
        }

        /* Update HasAlly */
        enemyLayerMask = LayerMask.GetMask("Enemy");
        Collider2D[] allies = Physics2D.OverlapCircleAll(Agent.Value.transform.position, allyRadius, enemyLayerMask);
        Collider2D selfCollider = Agent.Value.GetComponent<BoxCollider2D>();

        bool isAllyNearby = false;
        foreach (Collider2D c in allies)
        {
            if (c == selfCollider) { continue; }
            isAllyNearby = true;
            break;
        }
        HasAlly.Value = isAllyNearby;

        /* Update Fear */
        float targetFear = baseFear.Value;

        // HP
        float hp01 = Mathf.Clamp01((float) EnemyController.Value.currentHP / EnemyController.Value.maxHP);
        targetFear += (1f - hp01) * lowHpFearMultiplier.Value;

        // Proximity
        if (Fear.Value >= proximityFearThreshold.Value && DistanceToPlayer.Value <= increaseFearDistance.Value)
        {
            float proximity01 = 1f - Mathf.Clamp01(DistanceToPlayer.Value / increaseFearDistance.Value);
            targetFear += proximity01 * proximityFearMultiplier.Value;
        }

        // Bravery affecting the fear value
        float affectedBravery = bravery.Value;
        if (HasAlly.Value) 
        {
            affectedBravery += hasAllyBraveryBoost.Value;
        }
        targetFear = Mathf.Clamp01(targetFear / affectedBravery);

        float fearChangeSpeed = Fear.Value > targetFear ? fearFallSpeed.Value : fearRiseSpeed.Value;
        Fear.Value = Mathf.MoveTowards(Fear.Value, targetFear, fearChangeSpeed * Time.deltaTime);

        // Base fear slowly resets
        if (baseFear.Value > 0f)
        {
            baseFear.Value = Mathf.Max(baseFear.Value - fearFallSpeed.Value * Time.deltaTime, 0f);
        }
        else if (baseFear.Value < 0f)
        {
            baseFear.Value = Mathf.Min(baseFear.Value + fearRiseSpeed.Value * Time.deltaTime, 0f);
        }

        // Taking damage increase fear
        if (EnemyController.Value.recentlyTookDmg)
        {
            baseFear.Value = Mathf.Min(baseFear.Value + attackedFearBoost.Value, 1f);
            EnemyController.Value.recentlyTookDmg = false;
        }

        // Dealing damage decrease fear
        if (EnemyController.Value.attackLanded)
        {
            baseFear.Value = Mathf.Max(baseFear.Value - landedAttackFearBoost.Value, -1f);
            EnemyController.Value.attackLanded = false;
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

