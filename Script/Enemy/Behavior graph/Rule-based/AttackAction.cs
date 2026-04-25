using System;
using System.Collections;
using Unity.AppUI.UI;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Attack", story: "[Agent] attacks", category: "Action", id: "fa73e355fd8a6708b9512039d24910b3")]
public partial class AttackAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Boolean> IsAttacking;

    [SerializeReference] public BlackboardVariable<float> AttackCD;
    [SerializeReference] public BlackboardVariable<EnemyActionEnum> EnemyAction;

    [SerializeReference] public BlackboardVariable<GameObject> MeleeAttackHitBox;
    [SerializeReference] public BlackboardVariable<GameObject> RangedAttackHitBox;

    [SerializeReference] public BlackboardVariable<int> normalMeleeAttackDamage;
    [SerializeReference] public BlackboardVariable<float> normalMeleeAttackForce;
    [SerializeReference] public BlackboardVariable<float> normalMeleeAttackTime;
    [SerializeReference] public BlackboardVariable<float> normalMeleeAttackDelay;
    [SerializeReference] public BlackboardVariable<float> normalMeleeAttackCD;

    [SerializeReference] public BlackboardVariable<int> heavyMeleeAttackDamage;
    [SerializeReference] public BlackboardVariable<float> heavyMeleeAttackForce;
    [SerializeReference] public BlackboardVariable<float> heavyMeleeAttackTime;
    [SerializeReference] public BlackboardVariable<float> heavyMeleeAttackDelay;
    [SerializeReference] public BlackboardVariable<float> heavyMeleeAttackCD;

    [SerializeReference] public BlackboardVariable<int> rangedAttackDamage;
    [SerializeReference] public BlackboardVariable<float> rangedAttackForce;
    [SerializeReference] public BlackboardVariable<float> rangedAttackTime;
    [SerializeReference] public BlackboardVariable<float> rangedAttackDelay;
    [SerializeReference] public BlackboardVariable<float> rangedAttackCD;

    private bool hasAttacked = false;
    private bool isAttackingCoroutine = false;

    private float attackTime = 0f;
    private float attackDelay = 0f;
    private GameObject attackHitBox = null;
    private float attackCD = 0f;

    private Coroutine attackCoroutine = null;

    private Animator animator;
    private AttackHitBox meleeHitBoxScript;
    private AttackHitBox rangedHitBoxScript;


    protected override Status OnStart()
    {
        isAttackingCoroutine = false;
        hasAttacked = false;

        animator = Agent.Value.GetComponent<Animator>();
        meleeHitBoxScript = MeleeAttackHitBox.Value.GetComponent<AttackHitBox>();
        rangedHitBoxScript = RangedAttackHitBox.Value.GetComponent<AttackHitBox>();

        animator.Play("idle");

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (hasAttacked)
        {
            return Status.Success;
        }

        if (!IsAttacking.Value)
        {
            return Status.Failure;
        }

        if (AttackCD.Value > 0) 
        {
            return Status.Running;
        }

        if (!isAttackingCoroutine)
        {
            PerformAttack(EnemyAction.Value);
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (attackCoroutine != null)
        {
            CoroutineHelper.Instance.RemoveCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        if (attackHitBox != null)
        {
            attackHitBox.SetActive(false);
        }

        isAttackingCoroutine = false;
        animator.Play("idle");
    }

    private void PerformAttack(EnemyActionEnum action)
    {
        switch (action)
        {
            case EnemyActionEnum.NormalMeleeAttack:
                attackTime = normalMeleeAttackTime.Value;
                attackDelay = normalMeleeAttackDelay.Value;
                attackHitBox = MeleeAttackHitBox.Value;
                attackCD = normalMeleeAttackCD.Value;

                meleeHitBoxScript.damage = normalMeleeAttackDamage.Value;
                meleeHitBoxScript.impactForce = normalMeleeAttackForce.Value;

                // Call StartCoroutine in MonoBehavior
                attackCoroutine = CoroutineHelper.Instance.RunCoroutine(HandleMeleeAttackHitbox());
                animator.Play("normalAttack");
                break;

            case EnemyActionEnum.HeavyMeleeAttack:
                attackTime = heavyMeleeAttackTime.Value;
                attackDelay = heavyMeleeAttackDelay.Value;
                attackHitBox = MeleeAttackHitBox.Value;
                attackCD = heavyMeleeAttackCD.Value;

                meleeHitBoxScript.damage = heavyMeleeAttackDamage.Value;
                meleeHitBoxScript.impactForce = heavyMeleeAttackForce.Value;

                // Call StartCoroutine in MonoBehavior
                attackCoroutine = CoroutineHelper.Instance.RunCoroutine(HandleMeleeAttackHitbox());

                animator.Play("heavyAttack");
                break;

            case EnemyActionEnum.RangedAttack:
                rangedHitBoxScript.damage = rangedAttackDamage.Value;
                rangedHitBoxScript.impactForce = rangedAttackForce.Value;

                // Call StartCoroutine in MonoBehavior
                attackCoroutine = CoroutineHelper.Instance.RunCoroutine(HandleRangedAttack());

                animator.Play("rangedAttack");
                break;

            case EnemyActionEnum.KeepDistance:
                hasAttacked = true;
                break;

            case EnemyActionEnum.Fallback:
                hasAttacked = true;
                break;

            case EnemyActionEnum.Reposition:
                hasAttacked = true;
                break;
        }
    }

    private IEnumerator HandleMeleeAttackHitbox()
    {
        isAttackingCoroutine = true;

        // prevent multiple attack
        AttackCD.Value = attackCD;

        yield return new WaitForSeconds(attackDelay);
        attackHitBox.SetActive(true);

        yield return new WaitForSeconds(attackTime - attackDelay);
        attackHitBox.SetActive(false);

        hasAttacked = true;
        AttackCD.Value = attackCD;
        IsAttacking.Value = false;

        isAttackingCoroutine = false;
        attackCoroutine = null;
        attackHitBox = null;
    }

    private IEnumerator HandleRangedAttack()
    {
        isAttackingCoroutine = true;

        // prevent multiple attack
        AttackCD.Value = rangedAttackCD.Value;

        yield return new WaitForSeconds(rangedAttackDelay.Value);
        RangedAttackHitBox.Value.SetActive(true);

        yield return new WaitForSeconds(rangedAttackTime.Value - rangedAttackDelay.Value);

        hasAttacked = true;
        AttackCD.Value = rangedAttackCD.Value;
        IsAttacking.Value = false;

        isAttackingCoroutine = false;
        attackCoroutine = null;
    }
}

