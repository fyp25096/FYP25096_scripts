using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Damaged", story: "[Self] damaged", category: "Action", id: "2ba5a8d90ad866bb534d42a943d96acb")]
public partial class DamagedAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<EnemyController> EnemyController;

    private Animator animator;

    protected override Status OnStart()
    {
        animator = Agent.Value.GetComponent<Animator>();
        animator.Play("damaged");
        
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (!EnemyController.Value.isDamaged)
        {
            return Status.Success;
        }
        return Status.Running;
    }

    protected override void OnEnd()
    {
        animator.Play("idle");
    }
}

