using UnityEngine;
using UnityEngine.UI;

// Put on any object. Shows "Enemies left: 15" in the top left corner of the screen.
public class EnemyCounterUI : MonoBehaviour
{
    [SerializeField] private MinionSpawner spawner;
    [SerializeField] private int fontSize = 44;

    private Text label;
    private int lastShown = -1;

    private void Awake()
    {
        Canvas canvas = UIBuilder.CreateCanvas("EnemyCounterCanvas", 90);
        canvas.transform.SetParent(transform, false);

        label = UIBuilder.CreateText("Label", canvas.transform, fontSize, TextAnchor.UpperLeft,
            new Color(0.96f, 0.94f, 0.9f));

        // Dark outline so it can be read on any background.
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40f, -30f);
        rt.sizeDelta = new Vector2(800f, 80f);
    }

    private void Update()
    {
        if (spawner == null) return;

        int left = spawner.EnemiesLeft;
        if (left == lastShown) return;

        lastShown = left;
        label.text = "Enemies left: " + left;
    }
}
