using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shown after Tsareena's death animation. Built by Chapter4HUD, nothing to set up.
public class GameOverScreen : MonoBehaviour
{
    public static GameOverScreen Instance { get; private set; }

    private GameObject root;
    private CanvasGroup group;
    private RectTransform button;
    private bool shown;

    private void Awake()
    {
        Instance = this;

        Canvas canvas = UIBuilder.CreateCanvas("GameOverCanvas", 120);
        canvas.transform.SetParent(transform, false);
        root = canvas.gameObject;
        group = root.AddComponent<CanvasGroup>();

        Image dim = UIBuilder.CreateImage("Dim", root.transform, new Color(0.02f, 0.01f, 0.02f, 0.85f));
        UIBuilder.Stretch(dim.rectTransform, Vector2.zero, Vector2.zero);

        Text title = UIBuilder.CreateText("Title", root.transform, 96, TextAnchor.MiddleCenter, new Color(0.85f, 0.15f, 0.2f));
        title.text = "GAME OVER";
        title.fontStyle = FontStyle.Bold;
        Place(title.rectTransform, new Vector2(0f, 90f), new Vector2(1400f, 160f));

        Image btn = UIBuilder.CreateImage("TryAgain", root.transform, new Color(0.7f, 0.18f, 0.22f));
        button = btn.rectTransform;
        Place(button, new Vector2(0f, -60f), new Vector2(380f, 84f));
        Outline outline = btn.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.14f, 0.16f, 0.65f);

        Text label = UIBuilder.CreateText("Label", btn.transform, 36, TextAnchor.MiddleCenter, Color.white);
        label.text = "TRY AGAIN";
        label.fontStyle = FontStyle.Bold;
        UIBuilder.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);

        Text hint = UIBuilder.CreateText("Hint", root.transform, 26, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.8f));
        hint.text = "[Press R or ENTER]";
        Place(hint.rectTransform, new Vector2(0f, -160f), new Vector2(800f, 50f));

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
        group.alpha = 0f;
        root.SetActive(true);
    }

    private void Update()
    {
        if (!shown) return;

        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 1.5f);

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool key = keyboard != null && (keyboard.rKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame &&
                     RectTransformUtility.RectangleContainsScreenPoint(button, mouse.position.ReadValue(), null);

        if (key || click)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
