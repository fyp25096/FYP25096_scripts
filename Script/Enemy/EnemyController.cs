using UnityEngine;

public class EnemyController : MonoBehaviour, IDamageable
{

    public int maxHP;
    public int currentHP;

    public bool recentlyTookDmg = false;
    public bool isDamaged = false;

    private float isDamagedCounter = 0f;
    [SerializeField] private float stunTime;

    private float recentlyDamagedCounter = 0f;
    [SerializeField] private float recentlyDamagedTime;

    public bool attackLanded = false;

    // For ML-Agents
    public bool isPlayerReachable = true;
    public float currAttackCD = 0f;
    public float currDodgeBackCD = 0f;
    public float distanceToPlayer = 0f;

    [SerializeField] private PlayerAgent playerAgent;
    [SerializeField] private EnemyAgent enemyAgent;

    void Start()
    {
        currentHP = maxHP;
    }

    void Update()
    {
        if (isDamagedCounter > 0f)
        {
            isDamagedCounter -= Time.deltaTime;
        }
        else
        {
            isDamaged = false;
        }

        if (recentlyDamagedCounter > 0f)
        {
            recentlyDamagedCounter -= Time.deltaTime;
        }
        else
        {
            recentlyTookDmg = false;
        }
    }

    public void TakeDamage(int damage, Vector2 damageSourcePos, float impactForce)
    {
        currentHP -= damage;

        recentlyTookDmg = true;
        recentlyDamagedCounter = recentlyDamagedTime;

        isDamaged = true;
        isDamagedCounter = stunTime;

        if (enemyAgent != null)
        {
            enemyAgent.OnEnemyTakeDamage();
        }

        if (currentHP <= 0)
        {
            OnDeath();
        }
    }

    public void OnDeath()
    {
        // ML-Agents
        if (playerAgent != null)
        {
            playerAgent.OnEnemyDeath();
            //return; // for playerAgent vs BTenemy
        }

        if (enemyAgent != null)
        {
            enemyAgent.OnEnemyDeath(); 
            return;
        }

        gameObject.SetActive(false);
    }
}
