using UnityEngine;

// Dripping water and a faint blue-green glow around the fountain.
// Chapter4HUD adds this for you. It is placed at the FountainTrigger and stands on the ground
// Tsareena starts on. If it looks off, change the numbers below.
public class FountainAmbience : MonoBehaviour
{
    [Header("Where")]
    [Tooltip("Leave at 0 to use the FountainTrigger's position.")]
    [SerializeField] private float fountainX = 0f;
    [Tooltip("How high above the floor the water comes out.")]
    [SerializeField] private float spoutHeight = 3f;
    [Tooltip("How high above the floor the water lands.")]
    [SerializeField] private float basinHeight = 1.2f;
    [SerializeField] private float dripWidth = 1.4f;

    [Header("Look")]
    [SerializeField] private Color glowColor = new Color(0.35f, 0.85f, 0.9f, 0.2f);
    [SerializeField] private Vector2 glowSize = new Vector2(9f, 5f);
    [SerializeField] private int glowSortingOrder = -5;   // above the background (-10), behind the characters
    [SerializeField] private Vector2 dripEvery = new Vector2(0.2f, 0.5f);

    private float floorY;
    private float centreX;
    private SpriteRenderer glow;
    private float nextDrip;
    private static Sprite dropSprite;
    private static Sprite glowSprite;

    private void Start()
    {
        FountainTrigger trigger = FindAnyObjectByType<FountainTrigger>();
        centreX = fountainX != 0f ? fountainX : (trigger != null ? trigger.transform.position.x : 34.2f);

        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
        floorY = player != null ? player.transform.position.y : 0f;

        MakeSprites();

        GameObject g = new GameObject("FountainGlow");
        g.transform.SetParent(transform, false);
        g.transform.position = new Vector3(centreX, floorY + 2f, 0f);
        g.transform.localScale = new Vector3(glowSize.x, glowSize.y, 1f);
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = glowSprite;
        glow.color = glowColor;
        glow.sortingOrder = glowSortingOrder;
    }

    private void Update()
    {
        if (glow != null)
        {
            float a = glowColor.a * (1f + 0.2f * Mathf.Sin(Time.time * 1.6f));
            glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, a);
        }

        // Only bother when the camera is near the fountain.
        Camera cam = Camera.main;
        if (cam == null || Mathf.Abs(cam.transform.position.x - centreX) > cam.orthographicSize * cam.aspect + 6f) return;

        if (Time.time >= nextDrip)
        {
            nextDrip = Time.time + Random.Range(dripEvery.x, dripEvery.y);
            Drip();
        }
    }

    private void Drip()
    {
        GameObject go = new GameObject("WaterDrop");
        go.transform.position = new Vector3(centreX + Random.Range(-dripWidth, dripWidth) * 0.5f, floorY + spoutHeight, 0f);
        go.transform.localScale = new Vector3(0.12f, 0.22f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dropSprite;
        sr.color = new Color(0.65f, 0.92f, 1f, 0.85f);
        sr.sortingOrder = -4;

        go.AddComponent<Drop>().landY = floorY + basinHeight;
    }

    private class Drop : MonoBehaviour
    {
        public float landY;
        private float speed;

        private void Update()
        {
            speed += 9f * Time.deltaTime;
            transform.position += Vector3.down * speed * Time.deltaTime;

            if (transform.position.y <= landY)
            {
                HitPopups.SpawnSparks(transform.position, new Color(0.65f, 0.92f, 1f), 3);
                Destroy(gameObject);
            }
        }
    }

    private static void MakeSprites()
    {
        if (dropSprite != null) return;

        Texture2D d = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) / 8f;
                d.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - dist) * 2f)));
            }
        }
        d.Apply();
        dropSprite = Sprite.Create(d, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);

        Texture2D g = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = dist < 1f ? (1f - dist) * (1f - dist) : 0f;
                g.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        g.Apply();
        glowSprite = Sprite.Create(g, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
    }
}
