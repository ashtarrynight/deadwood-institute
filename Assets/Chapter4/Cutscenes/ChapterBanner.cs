using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Shows the "CHAPTER 4" title card when the scene starts, in the same style as the group's chapters.
// Put this on any empty GameObject (for example one named "ChapterBanner"). Edit the title in the Inspector.
public class ChapterBanner : MonoBehaviour
{
    [SerializeField] private string title = "CHAPTER 4 — THE WATER FOUNTAIN";
    [SerializeField] private float fadeIn = 0.6f;
    [SerializeField] private float stay = 1.8f;
    [SerializeField] private float fadeOut = 0.8f;

    private void Start()
    {
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        Canvas canvas = UIBuilder.CreateCanvas("ChapterBannerCanvas", 90);
        canvas.transform.SetParent(transform, false);

        CanvasGroup group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Image box = UIBuilder.CreateImage("Banner", canvas.transform, new Color(0.03f, 0.03f, 0.05f, 0.86f));
        RectTransform rt = box.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.65f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(980f, 150f);
        rt.anchoredPosition = Vector2.zero;

        Outline outline = box.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.14f, 0.16f, 0.65f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Text text = UIBuilder.CreateText("BannerTitle", box.transform, 52, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f, 1f));
        text.fontStyle = FontStyle.Bold;
        text.text = title;
        UIBuilder.Stretch(text.rectTransform, Vector2.zero, Vector2.zero);

        // Unscaled time, so it still plays if the game is frozen.
        for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Clamp01(t / fadeIn);
            yield return null;
        }
        group.alpha = 1f;

        yield return new WaitForSecondsRealtime(stay);

        for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - Mathf.Clamp01(t / fadeOut);
            yield return null;
        }

        Destroy(canvas.gameObject);
    }
}
