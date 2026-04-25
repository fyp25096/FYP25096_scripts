using Mono.Cecil;
using UnityEngine;

public class PlayerDetector : MonoBehaviour
{
    [SerializeField] private LayerMask playerLayerMask;
    [SerializeField] private float detectionRadius;
    [SerializeField] private float chaseRadius;

    private float currRadius;
    private bool isChasing;

    public LayerMask enemySightMask;
    public Transform sight;
    public Transform player;

    public int rayCount;
    public float angleSpread;

    private void Start()
    {
        isChasing = false;
        currRadius = detectionRadius;
    }

    private void Update()
    {
        Vector2 direction = (player.position - sight.position).normalized;

        float startingAngle = -angleSpread * Mathf.Floor(rayCount / 2);

        for (float angle = startingAngle; angle <= Mathf.Abs(startingAngle); angle += angleSpread)
        {
            Vector2 rayDirection = Quaternion.Euler(0, 0, angle) * direction.normalized;

            RaycastHit2D hit = Physics2D.Raycast(sight.position, rayDirection, chaseRadius, enemySightMask);

            if (hit.collider != null)
            {
                if ((playerLayerMask & (1 << hit.collider.gameObject.layer)) != 0)
                {
                    Debug.DrawLine(sight.position, hit.point, Color.green);
                }
                else
                {
                    Debug.DrawLine(sight.position, hit.point, Color.red);
                }
            }
        }
    }

    public bool IsTargetDetected()
    {
        currRadius = isChasing ? chaseRadius : detectionRadius;
        Collider2D player = Physics2D.OverlapCircle(transform.position, currRadius, playerLayerMask);

        isChasing = player != null;

        return player != null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, currRadius);
    }
}
