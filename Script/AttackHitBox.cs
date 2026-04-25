using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class AttackHitBox : MonoBehaviour
{
    public int damage;
    public float impactForce;
    public float hitStopTime;
    public float hitStopTimeScale;

    public Transform damageSource;

    private bool isCameraShakePerformed;
    private HashSet<IDamageable> alreadyHit;

    [SerializeField] private LayerMask targetLayerMask;
    [SerializeField] private LayerMask buildingLayerMask;
    [SerializeField] private LayerMask playerLayerMask;
    [SerializeField] private LayerMask enemyLayerMask;

    [SerializeField] private Transform particleSpawn;
    [SerializeField] private ParticleSystem attackParticle;

    public CinemachineImpulseSource cinemachineImpulseSource;
    public float cameraShakeForce;

    [SerializeField] private bool isRangedAttack;
    [SerializeField] private bool isPlayerAttack;
    [SerializeField] private int penetration;

    [SerializeField] private EnemyController enemyController;

    [SerializeField] private PlayerAgent playerAgent; // only set for player
    [SerializeField] private EnemyAgent enemyAgent; // only set for enmeies

    private bool attackLanded = false;


    private void Awake()
    {
        alreadyHit = new HashSet<IDamageable>();
        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        alreadyHit.Clear();
        isCameraShakePerformed = false;
        penetration = damage;

        attackLanded = false;

        if (isPlayerAttack)
        {
            //Instantiate(attackParticle, particleSpawn.position, Quaternion.identity);
        }
    }

    private void OnDisable()
    {
        if (isPlayerAttack)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        // ML-Agents
        if (playerAgent != null && !attackLanded)
        {
            playerAgent.OnPlayerMissAttack();
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (((1 << collision.gameObject.layer) & targetLayerMask) == 0)
        {
            return;
        }

        IDamageable damageable = collision.gameObject.GetComponent<IDamageable>();

        if (damageable != null && !alreadyHit.Contains(damageable))
        {
            attackLanded = true;

            int rangedDamage = penetration;

            // ranged attack hitting buildings
            if (isRangedAttack && ((1 << collision.gameObject.layer) & buildingLayerMask) != 0)
            {
                if (collision.gameObject.TryGetComponent<BuildingHealth>(out var buildingHP))
                {
                    penetration -= buildingHP.currentHP;
                    Debug.Log("Ranged: attack hit building " + penetration);
                }
            }

            if (((1 << collision.gameObject.layer) & playerLayerMask) != 0)
            {
                enemyController.attackLanded = true;
            }

            // ML-Agents
            if (playerAgent != null && ((1 << collision.gameObject.layer) & enemyLayerMask) != 0)
            {
                playerAgent.OnPlayerHitEnemy();
            }

            if (enemyAgent != null && ((1 << collision.gameObject.layer) & playerLayerMask) != 0)
            {
                enemyAgent.OnEnemyHitPlayer();
            }

            if (!isRangedAttack)
            {
                damageable.TakeDamage(damage, damageSource.position, impactForce);
            }
            else
            {
                damageable.TakeDamage(rangedDamage, damageSource.position, impactForce);
            }

            alreadyHit.Add(damageable);

            if (cinemachineImpulseSource != null && !isCameraShakePerformed)
            {
                CameraShakeManager.Instance.GenerateCameraShake(cinemachineImpulseSource, cameraShakeForce);
                isCameraShakePerformed = true;

                if (!gameObject.activeSelf) { return; }

                Instantiate(attackParticle, particleSpawn.position, Quaternion.identity);
                StartCoroutine(AttackHitStop());
            }
        }
        else if (damageable == null)
        {
            // stop projectile after hitting something not damageable
            penetration = 0;

            // player hit enemy projectiles
            if (isPlayerAttack && collision.gameObject.CompareTag("Projectile"))
            {
                Debug.Log("Particle: player hit projectile");

                attackLanded = true;

                if (cinemachineImpulseSource != null && !isCameraShakePerformed)
                {
                    CameraShakeManager.Instance.GenerateCameraShake(cinemachineImpulseSource, cameraShakeForce);
                    isCameraShakePerformed = true;

                    if (!gameObject.activeSelf) { return; }

                    Instantiate(attackParticle, particleSpawn.position, Quaternion.identity);
                    StartCoroutine(AttackHitStop());
                }
            }
        }

        // stop projectile when the penetration goes to 0
        if (isRangedAttack && penetration <= 0)
        {
            Debug.Log("Ranged: attack stopped " + penetration);
            gameObject.SetActive(false);
        }
    }

    // Perform hit stop
    private IEnumerator AttackHitStop()
    {
        float originalTimeScale = Time.timeScale;
        Time.timeScale = hitStopTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return StartCoroutine(WaitForRealSeconds());

        Time.timeScale = originalTimeScale;
        Time.fixedDeltaTime = 0.02f;
    }

    // Wait for seconds (unaffected by the timescale
    private IEnumerator WaitForRealSeconds()
    {
        float startTime = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup < startTime + hitStopTime)
        {
            yield return null;
        }
    }
}
