using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

public class PlayerAgent : Agent
{
    [SerializeField] private GameObject enemy;

    [SerializeField] private Transform agentTransform;
    [SerializeField] private Transform enemyTransform;
    [SerializeField] private Transform projectileTransform;

    [SerializeField] private PlayerController playerController;
    [SerializeField] private EnemyController enemyController;

    [SerializeField] private int verticalCheck;
    [SerializeField] private int horizontalCheck;

    [SerializeField] private Transform MLBuildingContainer;


    public override void OnEpisodeBegin()
    {
        transform.localPosition = new Vector3(9.14f, 1.94f, 0);
        enemy.transform.localPosition = Vector3.zero;

        enemyController.currentHP = enemyController.maxHP;
        playerController.playerHP = playerController.maxPlayerHP;

        foreach (Transform child in MLBuildingContainer)
        {
            Destroy(child.gameObject);
        }
        GridManager.Instance.ResetGridForML();
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActions = actionsOut.DiscreteActions;

        discreteActions[0] = 0;
        float move = Input.GetAxisRaw("Horizontal");
        if (move < 0) discreteActions[0] = 1;
        else if (move > 0) discreteActions[0] = 2;

        discreteActions[1] = 0;
        if (Input.GetKey(KeyCode.Space)) discreteActions[1] = 1;
        else discreteActions[1] = 0;

        discreteActions[2] = 0;
        if (Input.GetKey(KeyCode.LeftShift)) discreteActions[2] = 1;

        discreteActions[3] = 0;
        if (Input.GetKey(KeyCode.Tab))
        {
            discreteActions[3] = 1;
        }
        else
        {
            discreteActions[3] = 0;
        }

        discreteActions[4] = 0;
        if (Input.GetKey(KeyCode.Mouse0) && playerController.isBuilding)
        {
            discreteActions[4] = 1;
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2Int mouseGridPos = GridManager.Instance.WorldToGridPos(mouseWorldPos);
            Vector2Int agentGridPos = GridManager.Instance.WorldToGridPos(agentTransform.position);

            int offsetX = mouseGridPos.x - agentGridPos.x;
            int offsetY = mouseGridPos.y - agentGridPos.y;

            discreteActions[6] = Mathf.Clamp(offsetX + horizontalCheck, 0, horizontalCheck * 2);
            discreteActions[7] = Mathf.Clamp(offsetY + verticalCheck, 0, verticalCheck * 2);
        }

        discreteActions[5] = 0;
        if (Input.GetKey(KeyCode.Mouse0) && !playerController.isBuilding) discreteActions[5] = 1;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 relativeToEnemy = enemyTransform.position - agentTransform.position;
        sensor.AddObservation(relativeToEnemy.x);
        sensor.AddObservation(relativeToEnemy.y);

        sensor.AddObservation(projectileTransform.gameObject.activeSelf ? 1 : 0);

        if (projectileTransform.gameObject.activeSelf)
        {
            Vector3 relativeToProjectile = projectileTransform.position - agentTransform.position;
            sensor.AddObservation(relativeToProjectile.x);
            sensor.AddObservation(relativeToProjectile.y);
        }
        else
        {
            sensor.AddObservation(0);
            sensor.AddObservation(0);
        }

        sensor.AddObservation(playerController.isBuilding ? 1 : 0);

        sensor.AddObservation(Vector2.Distance(agentTransform.position, enemyTransform.position));

        sensor.AddObservation(playerController.jumpTime / playerController.maxJumpHoldTime);
        sensor.AddObservation(playerController.attackCDCounter / 0.8f);
        sensor.AddObservation(playerController.dashCDCounter / playerController.dashCD);

        sensor.AddObservation(playerController.playerHP / playerController.maxPlayerHP);
        sensor.AddObservation(enemyController.currentHP / enemyController.maxHP);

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
        // 0: idle, 1: left, 2: right
        int moveAction = actions.DiscreteActions[0];
        Vector2 moveDirection = Vector2.zero;

        if (moveAction == 1)
        {
            moveDirection = Vector2.left;
        }
        else if (moveAction == 2)
        {
            moveDirection = Vector2.right;
        }

        playerController.SetMoveInput(moveDirection);

        // 1: jump start, 0: jump cancel
        int jumpAction = actions.DiscreteActions[1];
        if (jumpAction == 1)
        {
            playerController.HandleJumpStarted();
        }
        else if (jumpAction == 0)
        {
            playerController.HandleJumpCanceled();
        }

        // 0: idle, 1: dash
        int dashAction = actions.DiscreteActions[2];
        if (dashAction == 1)
        {
            playerController.HandleDashPerformed();
        }

        // 0: idle, 1: enter build mode
        int enterBuildAction = actions.DiscreteActions[3];
        if (enterBuildAction == 1 && !playerController.isBuilding)
        {
            playerController.HandleSwitchToBuild();
        }
        else if (enterBuildAction == 0 && playerController.isBuilding)
        {
            playerController.HandleSwitchToBuild();
        }

        // 0: idle, 1: build
        int buildAction = actions.DiscreteActions[4];
        if (buildAction == 1)
        {
            Vector2Int currGridPos = GridManager.Instance.WorldToGridPos(agentTransform.position);
            int x = actions.DiscreteActions[6] - horizontalCheck + currGridPos.x;
            int y = actions.DiscreteActions[7] - verticalCheck + currGridPos.y;
            bool buildSuccess = playerController.HandleBuildPerformed(x, y);

            if (buildSuccess)
            {
                AddReward(0.06f);
                Debug.Log("PlayerAgent: build success");
            }
            else
            {
                AddReward(-0.005f);
                Debug.Log("PlayerAgent: build failure");
            }
        }

        // 0: idle, 1: attack
        int attackAction = actions.DiscreteActions[5];
        if (attackAction == 1)
        {
            playerController.HandleAttackPerformed();
        }
    }

    // [Documentation] At each step, the state of an action is reset and enabled by default
    public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
    {
        if (playerController.isDamaged || playerController.isAttacking)
        {
            // disable moving
            actionMask.SetActionEnabled(0, 1, false);
            actionMask.SetActionEnabled(0, 2, false);

            // disable jumping
            actionMask.SetActionEnabled(1, 1, false);

            // disable dashing
            actionMask.SetActionEnabled(2, 1, false);

            // disable switching to build mode
            actionMask.SetActionEnabled(3, 1, false);

            // disable building
            actionMask.SetActionEnabled(4, 1, false);

            // disable attacking
            actionMask.SetActionEnabled(5, 1, false);
        }
        else if (playerController.isDashing)
        {
            actionMask.SetActionEnabled(0, 1, false);
            actionMask.SetActionEnabled(0, 2, false);

            actionMask.SetActionEnabled(1, 1, false);

            actionMask.SetActionEnabled(2, 1, false);
        }

        if (!playerController.isBuilding || MLBuildingContainer.childCount > 20)
        {
            actionMask.SetActionEnabled(4, 1, false);
        }

        if (playerController.dashCDCounter > 0f)
        {
            actionMask.SetActionEnabled(2, 1, false);
        }

        if (playerController.attackCDCounter > 0f)
        {
            actionMask.SetActionEnabled(5, 1, false);
        }
    }

    public void OnPlayerHitEnemy()
    {
        Debug.Log("PlayerAgent: hit enemy");
        AddReward(0.2f);
    }

    public void OnPlayerTakeDamage()
    {
        Debug.Log("PlayerAgent: take damage");
        AddReward(-0.03f);
    }

    public void OnPlayerDeath()
    {
        Debug.Log("PlayerAgent: player dead");
        AddReward(-1f);
        EndEpisode();
    }

    public void OnEnemyDeath()
    {
        Debug.Log("PlayerAgent: enemy dead");
        AddReward(1f);
        EndEpisode(); 
    }

    public void OnPlayerMissAttack()
    {
        Debug.Log("PlayerAgent: miss attack");
        AddReward(-0.005f);
    }
}
