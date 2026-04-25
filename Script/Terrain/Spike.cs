using UnityEngine;

public class Spike : MonoBehaviour
{
    [SerializeField] private int damage;
    [SerializeField] private float impactForce;

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController.Instance.TakeDamage(damage, transform.position, impactForce);
        }
        else if (collision.gameObject.CompareTag("Enemy"))
        {
            collision.gameObject.GetComponent<EnemyController>().OnDeath();
        }
    }
}
