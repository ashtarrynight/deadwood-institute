using UnityEngine;

// The green cross health kit, same look as your groupmates' one: a small bobbing cross
// with a soft green glow. Touching it puts a kit in Tsareena's bag (press H to use one).
public class HealKit : MonoBehaviour
{
    [SerializeField] private int kitsGranted = 1;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 2.4f;

    // Their kit is drawn for a smaller world, so everything is scaled up to suit Tsareena.
    private const float WorldScale = 2f;

    private Vector3 basePos;
    private SpriteRenderer sr;
    private static Sprite crossSprite;
    private static Sprite haloSprite;

    public static Sprite CrossSprite
    {
        get { EnsureSprites(); return crossSprite; }
    }

    public static GameObject Spawn(Vector3 position)
    {
        EnsureSprites();

        GameObject go = new GameObject("HealKit");
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.14f * WorldScale, 0.14f * WorldScale, 1f);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = crossSprite;
        renderer.sortingOrder = 22;

        // Soft green halo underneath so it shows up on dark floors.
        GameObject halo = new GameObject("HealHalo");
        halo.transform.SetParent(go.transform, false);
        halo.transform.localScale = Vector3.one * 7.5f;
        SpriteRenderer haloSr = halo.AddComponent<SpriteRenderer>();
        haloSr.sprite = haloSprite;
        haloSr.color = new Color(0.25f, 1f, 0.45f, 0.32f);
        haloSr.sortingOrder = 21;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 3.2f;

        go.AddComponent<HealKit>();
        return go;
    }

    private void Start()
    {
        basePos = transform.position;
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bobHeight, 0f);

        float glow = 0.88f + 0.12f * Mathf.Sin(Time.time * 4f);
        sr.color = new Color(glow, 1f, glow, 1f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null) return;

        HealKitBag bag = other.GetComponent<HealKitBag>();
        if (bag == null) return;

        bag.Add(kitsGranted);
        HitPopups.ShowText(other.transform.position + Vector3.up * 5.2f, "+" + kitsGranted + " Health Kit", new Color(0.35f, 1f, 0.55f), 0.9f);
        Destroy(gameObject);
    }

    private static void EnsureSprites()
    {
        if (crossSprite != null) return;

        Texture2D halo = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float dx = (x - 15.5f) / 15.5f;
                float dy = (y - 15.5f) / 15.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                halo.SetPixel(x, y, new Color(1f, 1f, 1f, dist <= 1f ? Mathf.Clamp01(1f - dist * dist) : 0f));
            }
        }
        halo.Apply();
        haloSprite = Sprite.Create(halo, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);

        Texture2D cross = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 0 || x == 15 || y == 0 || y == 15;
                bool plus = (x >= 6 && x <= 9 && y >= 3 && y <= 12) || (y >= 6 && y <= 9 && x >= 3 && x <= 12);
                if (border) cross.SetPixel(x, y, new Color(0.2f, 0.6f, 0.3f, 1f));
                else if (plus) cross.SetPixel(x, y, new Color(0.2f, 0.95f, 0.45f, 1f));
                else cross.SetPixel(x, y, Color.white);
            }
        }
        cross.Apply();
        cross.filterMode = FilterMode.Point;
        crossSprite = Sprite.Create(cross, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
