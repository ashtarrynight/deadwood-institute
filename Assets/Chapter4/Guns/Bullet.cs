using UnityEngine;

// Attach to the Bullet prefab.
public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 25f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float lifetime = 2f;

    private int direction = 1;
    private bool used;

    public void Launch(int newDirection)
    {
        direction = newDirection;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.position += Vector3.right * (direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Ignore Tsareena and anything that has no health.
        if (used || other.GetComponent<PlayerMovement>() != null) return;
        if (!other.TryGetComponent(out Health health)) return;

        used = true;
        health.TakeDamage(damage);
        Destroy(gameObject);
    }
}
