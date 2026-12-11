using UnityEngine;

// A purple orb Lucia throws. Made entirely in code by LuciaBoss, no prefab needed.
public class LuciaProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private int damage;
    private static Sprite orbSprite;

    public static void Spawn(Vector3 position, int direction, float speed, int damage)
    {
        if (orbSprite == null)
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 16f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 2.5f)));
                }
            }
            tex.Apply();
            orbSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        GameObject go = new GameObject("LuciaOrb");
        go.transform.position = position;
        go.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = orbSprite;
        sr.color = new Color(0.75f, 0.25f, 0.95f);
        sr.sortingOrder = 25;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;

        LuciaProjectile orb = go.AddComponent<LuciaProjectile>();
        orb.velocity = new Vector2(direction * speed, 0f);
        orb.damage = damage;
        Destroy(go, 4f);
    }

    private void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null) return;
        if (other.TryGetComponent(out Health health)) health.TakeDamage(damage);
        Destroy(gameObject);
    }
}
