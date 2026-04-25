using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

public class EnemyAgent : Agent
{
    [SerializeField] private GameObject player;

    [SerializeField] private Transform agentTransform;
    [SerializeField] private Transform playerTransform;
    public EnemyActionEnum action;

    public bool actionChosen = false;

    [SerializeField] private PlayerController playerController;
    [SerializeField] private EnemyController enemyController;

    [SerializeField] private int verticalCheck;
    [SerializeField] private int horizontalCheck;


    public override void OnEpisodeBegin()
    {

    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActions = actionsOut.DiscreteActions;

        discreteActions[0] = 0;

        if (Input.GetKey(KeyCode.Alpha1))
        {
            discreteActions[0] = 0;
        }
        else if (Input.GetKey(KeyCode.Alpha2))
        {
            discreteActions[0] = 1;
        }
        else if (Input.GetKey(KeyCode.Alpha3))
        {
            discreteActions[0] = 2;
        }
        else if (Input.GetKey(KeyCode.Alpha4))
        {
            discreteActions[0] = 3;
        }
        else if (Input.GetKey(KeyCode.Alpha5))
        {
            discreteActions[0] = 4;
        }
        else if (Input.GetKey(KeyCode.Alpha6))
        {
            discreteActions[0] = 5;
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 relativeToPlayer = playerTransform.position - agentTransform.position;
        sensor.AddObservation(relativeToPlayer.x);
        sensor.AddObservation(relativeToPlayer.y);

        sensor.AddObservation(enemyController.isPlayerReachable ? 1 : 0); // only updated when picking action
        sensor.AddObservation(enemyController.distanceToPlayer);

        sensor.AddObservation(enemyController.currAttackCD);
        sensor.AddObservation(enemyController.currDodgeBackCD);
        sensor.AddObservation(playerController.attackCDCounter);

        sensor.AddObservation(playerController.playerHP / playerController.maxPlayerHP);
        sensor.AddObservation(enemyController.currentHP / enemyController.maxHP);

        sensor.AddObservation(enemyController.isDamaged ? 0 : 1);

        Vector2Int currGridPos = GridManager.Instance.WorldToGridPos(agentTransform.position);
        for (int x = -horizontalCheck; x <= horizontalCheck; x++)
        {
            for (int y = -verticalCheck; y <= verticalCheck; y++)
            {
                Vector2Int checkPos = currGridPos + new Vector2Int(x, y);
                GridNode node = GridManager.Instance.GetNodeFromGrid(checkPos);
                if (node != null)
                {
                    if (node.isTerrain)
                    {
                        sensor.AddObservation(0.6f);
                    }
                    else if (node.isBuilding)
                    {
                        sensor.AddObservation(1.0f);
                    }
                    else if (node.isEmpty)
                    {
                        sensor.AddObservation(0.3f);
                    }
                }
                else
                {
                    sensor.AddObservation(0f);
                }
            }
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        action = (EnemyActionEnum)actions.DiscreteActions[0];
        actionChosen = true;
        Debug.Log("EnemyAgent: chosen action " + action);
    }

    // [Documentation] At each step, the state of an action is reset and enabled by default
    public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
    {
        bool canAttack = enemyController.currAttackCD <= 0f;
        bool canDashBack = enemyController.currDodgeBackCD <= 0f;

        if (!canAttack || !enemyController.isPlayerReachable)
        {
            actionMask.SetActionEnabled(0, (int)EnemyActionEnum.NormalMeleeAttack, false);
            actionMask.SetActionEnabled(0, (int)EnemyActionEnum.HeavyMeleeAttack, false);
        }

        if (!canAttack)
        {
            actionMask.SetActionEnabled(0, (int)EnemyActionEnum.RangedAttack, false);
        }

        if (!canDashBack)
        {
            actionMask.SetActionEnabled(0, (int)EnemyActionEnum.Fallback, false);
        }
    }

    public void OnEnemyHitPlayer()
    {
        Debug.Log("EnemyAgent: hit player");
        AddReward(0.08f);
    }

    public void OnEnemyTakeDamage()
    {
        Debug.Log("EnemyAgent: take damage");
        AddReward(-0.05f);
    }

    public void OnPlayerDeath()
    {
        Debug.Log("EnemyAgent: player dead");
        AddReward(1f);
        EndEpisode();
    }

    public void OnEnemyDeath()
    {
        Debug.Log("EnemyAgent: enemy dead");
        AddReward(-1f);
        EndEpisode();
    }
}
