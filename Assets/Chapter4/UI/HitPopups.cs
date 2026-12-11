using System.Collections;
using UnityEngine;

// Floating "-1" numbers and little hit sparks. Everything is built in code, nothing to set up.
public class HitPopups : MonoBehaviour
{
    private static Sprite sparkSprite;

    public static void ShowText(Vector3 worldPos, string message, Color color, float scale = 1f)
    {
        GameObject go = new GameObject("Popup");
        go.transform.position = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0.3f, 0f);

        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.font = UIBuilder.DefaultFont;
        mesh.text = message;
        mesh.fontSize = 64;
        mesh.characterSize = 0.075f * scale;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontStyle = FontStyle.Bold;
        mesh.color = color;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mesh.font.material;
        renderer.sortingOrder = 30;

        go.AddComponent<HitPopups>().StartCoroutine(AnimateText(go.transform, mesh));
    }

    public static void SpawnSparks(Vector3 worldPos, Color color, int count)
    {
        EnsureSprite();
        for (int i = 0; i < count; i++)
        {
            GameObject spark = new GameObject("Spark");
            spark.transform.position = worldPos;
            float size = Random.Range(0.06f, 0.14f);
            spark.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
            sr.sprite = sparkSprite;
            sr.color = color;
            sr.sortingOrder = 29;

            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f);
            spark.AddComponent<HitPopups>().StartCoroutine(AnimateSpark(spark.transform, sr, dir));
        }
    }

    private static IEnumerator AnimateText(Transform t, TextMesh mesh)
    {
        const float duration = 0.7f;
        Color c = mesh.color;
        Vector3 start = t.position;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float k = time / duration;
            t.position = start + Vector3.up * (k * 1.1f);
            mesh.color = new Color(c.r, c.g, c.b, 1f - k * k);
            yield return null;
        }
        Destroy(t.gameObject);
    }

    private static IEnumerator AnimateSpark(Transform t, SpriteRenderer sr, Vector2 velocity)
    {
        const float duration = 0.4f;
        Color c = sr.color;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            velocity += Vector2.down * 6f * Time.deltaTime;
            t.position += (Vector3)(velocity * Time.deltaTime);
            sr.color = new Color(c.r, c.g, c.b, 1f - time / duration);
            yield return null;
        }
        Destroy(t.gameObject);
    }

    private static void EnsureSprite()
    {
        if (sparkSprite != null) return;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        sparkSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }
}
