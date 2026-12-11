using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// "CHAPTER 4 COMPLETE" panel. Call Show() from Lucia's defeat (or after her last dialogue).
public class ChapterCompleteScreen : MonoBehaviour
{
    public static ChapterCompleteScreen Instance { get; private set; }

    [SerializeField] private string title = "CHAPTER 4 COMPLETE";
    [SerializeField] private string subtitle = "Deadwood Institute — The Water Fountain Cleared!";

    private GameObject root;
    private RectTransform button;
    private bool shown;

    private void Awake()
    {
        Instance = this;

        Canvas canvas = UIBuilder.CreateCanvas("ChapterCompleteCanvas", 110);
        canvas.transform.SetParent(transform, false);
        root = canvas.gameObject;

        Image panel = UIBuilder.CreateImage("Panel", root.transform, new Color(0.04f, 0.04f, 0.07f, 0.94f));
        Place(panel.rectTransform, Vector2.zero, new Vector2(1000f, 500f));
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.14f, 0.16f, 0.65f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Text titleText = UIBuilder.CreateText("Title", panel.transform, 62, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.4f));
        titleText.text = title;
        titleText.fontStyle = FontStyle.Bold;
        Place(titleText.rectTransform, new Vector2(0f, 120f), new Vector2(940f, 110f));

        Text sub = UIBuilder.CreateText("Sub", panel.transform, 34, TextAnchor.MiddleCenter, Color.white);
        sub.text = subtitle;
        Place(sub.rectTransform, new Vector2(0f, 20f), new Vector2(940f, 80f));

        Image btn = UIBuilder.CreateImage("Replay", panel.transform, new Color(0.7f, 0.18f, 0.22f));
        button = btn.rectTransform;
        Place(button, new Vector2(0f, -140f), new Vector2(420f, 88f));

        Text label = UIBuilder.CreateText("Label", btn.transform, 34, TextAnchor.MiddleCenter, Color.white);
        label.text = "REPLAY CHAPTER 4";
        label.fontStyle = FontStyle.Bold;
        UIBuilder.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);

        root.SetActive(false);
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public void Show()
    {
        if (shown) return;
        shown = true;
        root.SetActive(true);

        // Stop her from walking around behind the panel.
        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.enabled = false;
            if (movement.TryGetComponent(out PlayerShooting shooting)) shooting.enabled = false;
        }
    }

    private void Update()
    {
        if (!shown) return;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
            RectTransformUtility.RectangleContainsScreenPoint(button, mouse.position.ReadValue(), null))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
