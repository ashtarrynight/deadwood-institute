using UnityEngine;
using UnityEngine.UI;

// Drifting dust, a dark vignette around the screen edges, and an occasional light flicker.
public class Chapter4Atmosphere : MonoBehaviour
{
    [SerializeField] private int dustCount = 24;
    [SerializeField] private float vignetteStrength = 0.55f;
    [SerializeField] private Vector2 flickerEvery = new Vector2(6f, 14f);

    private Transform[] motes;
    private float[] speeds;
    private float[] seeds;
    private Image flicker;
    private Image redEdge;
    private bool intense;
    private float nextFlicker;
    private float flickerLeft;

    private void Start()
    {
        BuildVignette();
        BuildDust();
        nextFlicker = Time.time + Random.Range(flickerEvery.x, flickerEvery.y);
    }

    private void BuildVignette()
    {
        Canvas canvas = UIBuilder.CreateCanvas("AtmosphereCanvas", 80);
        canvas.transform.SetParent(transform, false);

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x / (size - 1f) - 0.5f) * 2f;
                float dy = (y / (size - 1f) - 0.5f) * 2f;
                float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.6f) / 0.9f);
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, d * d * vignetteStrength));
            }
        }
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;

        Image vignette = UIBuilder.CreateImage("Vignette", canvas.transform, Color.white);
        vignette.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        UIBuilder.Stretch(vignette.rectTransform, Vector2.zero, Vector2.zero);

        // A blood red edge that only shows during the boss fight.
        Texture2D red = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x / (size - 1f) - 0.5f) * 2f;
                float dy = (y / (size - 1f) - 0.5f) * 2f;
                float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.5f) / 0.9f);
                red.SetPixel(x, y, new Color(0.55f, 0f, 0.03f, d * d * 0.7f));
            }
        }
        red.Apply();
        red.wrapMode = TextureWrapMode.Clamp;
        redEdge = UIBuilder.CreateImage("RedEdge", canvas.transform, new Color(1f, 1f, 1f, 0f));
        redEdge.sprite = Sprite.Create(red, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        UIBuilder.Stretch(redEdge.rectTransform, Vector2.zero, Vector2.zero);
        redEdge.raycastTarget = false;

        flicker = UIBuilder.CreateImage("Flicker", canvas.transform, new Color(0f, 0f, 0f, 0f));
        UIBuilder.Stretch(flicker.rectTransform, Vector2.zero, Vector2.zero);
    }

    private void BuildDust()
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) / 8f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d)));
            }
        }
        tex.Apply();
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);

        motes = new Transform[dustCount];
        speeds = new float[dustCount];
        seeds = new float[dustCount];

        GameObject holder = new GameObject("Dust");
        holder.transform.SetParent(transform, false);

        for (int i = 0; i < dustCount; i++)
        {
            GameObject m = new GameObject("Mote");
            m.transform.SetParent(holder.transform, false);
            float s = Random.Range(0.06f, 0.16f);
            m.transform.localScale = new Vector3(s, s, 1f);

            SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.85f, 0.88f, 0.95f, Random.Range(0.18f, 0.45f));
            sr.sortingOrder = 20;

            motes[i] = m.transform;
            speeds[i] = Random.Range(0.15f, 0.45f);
            seeds[i] = Random.Range(0f, 100f);
            m.transform.position = RandomSpot();
        }
    }

    private Vector3 RandomSpot()
    {
        Camera cam = Camera.main;
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        return new Vector3(c.x + Random.Range(-w, w), c.y + Random.Range(-h, h), 0f);
    }

    // Boss fight: the edges go red and throb, and the lights flicker more often.
    public void Intensify()
    {
        intense = true;
        flickerEvery = new Vector2(2.5f, 6f);
        nextFlicker = Time.time + 1f;
    }

    private void Update()
    {
        if (redEdge != null)
        {
            float target = intense ? 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 2.2f) : 0f;
            Color c = redEdge.color;
            redEdge.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(c.a, target, Time.unscaledDeltaTime * 0.8f));
        }

        Camera cam = Camera.main;
        if (cam != null && motes != null)
        {
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            Vector3 c = cam.transform.position;

            for (int i = 0; i < motes.Length; i++)
            {
                Vector3 p = motes[i].position;
                p.x += Mathf.Sin(Time.time * 0.6f + seeds[i]) * 0.25f * Time.deltaTime;
                p.y += speeds[i] * Time.deltaTime;

                if (p.y > c.y + h) p.y = c.y - h;
                if (p.x < c.x - w - 1f) p.x = c.x + w;
                else if (p.x > c.x + w + 1f) p.x = c.x - w;
                motes[i].position = p;
            }
        }

        // Quick dark flicker every so often.
        if (flicker == null) return;
        if (flickerLeft > 0f)
        {
            flickerLeft -= Time.unscaledDeltaTime;
            float a = Random.value < 0.5f ? 0.35f : 0.12f;
            flicker.color = new Color(0f, 0f, 0f, flickerLeft > 0f ? a : 0f);
        }
        else if (Time.time >= nextFlicker)
        {
            flickerLeft = 0.25f;
            nextFlicker = Time.time + Random.Range(flickerEvery.x, flickerEvery.y);
        }
    }
}
