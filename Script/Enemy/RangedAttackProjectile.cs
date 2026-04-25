using UnityEngine;

public class RangedAttackProjectile : MonoBehaviour
{
    [SerializeField] private GameObject player;
    [SerializeField] private Transform spawnPos;

    [SerializeField] private float speed;
    [SerializeField] private float lifeTime;

    private Vector2 direction;
    private float lifeTimeCounter = 0f;

    void OnEnable()
    {
        gameObject.transform.position = spawnPos.position;

        direction = (player.transform.position - spawnPos.position).normalized;

        float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, rotation);

        lifeTimeCounter = lifeTime;
    }

    void Update()
    {
        if (lifeTimeCounter <= 0f)
        {
            Debug.Log("Ranged: attack life time ends");
            gameObject.SetActive(false);
        }
        else
        {
            lifeTimeCounter -= Time.deltaTime;
        }

        transform.position += (Vector3)(speed * Time.deltaTime * direction);
    }
}
