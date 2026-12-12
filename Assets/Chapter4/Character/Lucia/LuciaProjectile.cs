using UnityEngine;

// Lucia's blood orb: a dark red core with a glowing halo, a slow pulse and a dripping trail.
// Made entirely in code by LuciaBoss, no prefab needed.
public class LuciaProjectile : MonoBehaviour
{
    private const float HitRadius = 0.22f;   // about the size of the dark red body

    private Vector2 velocity;
    private int damage;
    private float trailClock;
    private float pulseOffset;
    private SpriteRenderer sr;

    private static Sprite orbSprite;
    private static Sprite dropSprite;

    public static void Spawn(Vector3 position, int direction, float speed, int damage)
    {
        EnsureSprites();

        Chapter4Audio.Orb();
        GameObject go = new GameObject("LuciaOrb");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = orbSprite;
        sr.sortingOrder = 25;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = HitRadius;

        LuciaProjectile orb = go.AddComponent<LuciaProjectile>();
        orb.velocity = new Vector2(direction * speed, 0f);
        orb.damage = damage;
        orb.sr = sr;
        orb.pulseOffset = Random.value * 6f;
        Destroy(go, 4f);
    }

    private void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);

        // Slow throb.
        float pulse = 1f + 0.1f * Mathf.Sin(Time.time * 14f + pulseOffset);
        transform.localScale = new Vector3(pulse, pulse, 1f);

        // A drop of blood falls off the back every so often.
        trailClock += Time.deltaTime;
        if (trailClock >= 0.045f)
        {
            trailClock = 0f;
            Vector3 behind = transform.position - (Vector3)(velocity.normalized * 0.15f);
            behind += new Vector3(0f, Random.Range(-0.08f, 0.08f), 0f);
            Drop.Create(behind, dropSprite, sr.sortingOrder - 1);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null) return;
        if (other.TryGetComponent(out Health health)) health.TakeDamage(damage);
        HitPopups.SpawnSparks(transform.position, new Color(0.7f, 0.05f, 0.1f), 10);
        Destroy(gameObject);
    }

    // ---------- The trail ----------

    private class Drop : MonoBehaviour
    {
        private SpriteRenderer renderer;
        private float age;
        private float life;
        private float size;

        public static void Create(Vector3 position, Sprite sprite, int order)
        {
            GameObject go = new GameObject("OrbDrop");
            go.transform.position = position;

            Drop d = go.AddComponent<Drop>();
            d.renderer = go.AddComponent<SpriteRenderer>();
            d.renderer.sprite = sprite;
            d.renderer.sortingOrder = order;
            d.life = Random.Range(0.3f, 0.45f);
            d.size = Random.Range(0.22f, 0.34f);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float k = age / life;
            if (k >= 1f) { Destroy(gameObject); return; }

            // Shrinks, fades and sinks, so it looks like it is dripping.
            transform.position += Vector3.down * 0.7f * Time.deltaTime;
            float s = size * (1f - k * 0.7f);
            transform.localScale = new Vector3(s, s, 1f);
            renderer.color = new Color(1f, 1f, 1f, 0.85f * (1f - k));
        }
    }

    // ---------- Pictures, drawn in code ----------

    private static void EnsureSprites()
    {
        if (orbSprite != null) return;

        // 64 pixels = 1 unit. The glowing halo fills the picture, the body is about 0.44 units wide.
        const int size = 64;
        const float halo = 32f, body = 14f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));

                // Soft red glow.
                float glow = Mathf.Clamp01(1f - d / halo);
                Color c = new Color(0.85f, 0.05f, 0.1f, glow * glow * 0.6f);

                // Dark red body: almost black in the middle, brighter at the rim.
                if (d < body + 1f)
                {
                    float t = Mathf.Clamp01(d / body);
                    Color inner = new Color(0.16f, 0f, 0.03f, 1f);
                    Color rim = new Color(0.9f, 0.1f, 0.14f, 1f);
                    Color bodyColor = Color.Lerp(inner, rim, t * t);
                    float edge = Mathf.Clamp01(body + 1f - d);   // soft edge
                    c = Color.Lerp(c, bodyColor, edge);
                    c.a = Mathf.Max(c.a, edge);
                }

                // Small shiny spot, top left.
                float hl = Vector2.Distance(new Vector2(x, y), new Vector2(27f, 36f));
                if (hl < 3f)
                {
                    float h = 1f - hl / 3f;
                    c = Color.Lerp(c, new Color(1f, 0.65f, 0.65f, 1f), h * 0.8f);
                    c.a = Mathf.Max(c.a, h);
                }

                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        orbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

        // A single round drop for the trail.
        const int ds = 16;
        Texture2D dt = new Texture2D(ds, ds, TextureFormat.RGBA32, false);
        dt.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < ds; y++)
        {
            for (int x = 0; x < ds; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) / 8f;
                float a = Mathf.Clamp01((1f - d) * 2f);
                dt.SetPixel(x, y, new Color(0.55f, 0.02f, 0.07f, a));
            }
        }
        dt.Apply();
        dropSprite = Sprite.Create(dt, new Rect(0, 0, ds, ds), new Vector2(0.5f, 0.5f), ds);
    }
}
