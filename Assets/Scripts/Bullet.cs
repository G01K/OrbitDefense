using UnityEngine;

/// <summary>
/// Simple projectile that travels toward the origin and reacts to shield/core collisions.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 5f;

    private Vector3 direction;

    public void SetTarget(Vector3 targetPosition)
    {
        direction = (targetPosition - transform.position).normalized;
    }

    private void Start()
    {
        if (direction == Vector3.zero)
        {
            direction = (Vector3.zero - transform.position).normalized;
        }

        Destroy(gameObject, 5f);
    }

    private void Update()
    {
        transform.position += direction * speed * Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Core"))
        {
            Core core = other.GetComponent<Core>();
            if (core != null)
            {
                core.HandleHit();
            }
            else
            {
                GameManager.Instance.GameOver();
            }

            Destroy(gameObject);
        }
    }
}
