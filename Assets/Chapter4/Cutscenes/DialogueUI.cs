using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum Speaker { Tsareena, LuciaHuman, LuciaGhoul, Narrator }

// One line of dialogue. You can edit these in the Inspector.
[System.Serializable]
public class DialogueLine
{
    public Speaker speaker;
    [TextArea(2, 4)] public string text;

    public DialogueLine() { }

    public DialogueLine(Speaker speaker, string text)
    {
        this.speaker = speaker;
        this.text = text;
    }
}

// Put ONE of these on an empty GameObject named "DialogueUI". It builds the dialogue box in code.
// While a dialogue plays, the game is paused and Tsareena can't move or shoot.
public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [Header("Portraits (drag the pictures here)")]
    [SerializeField] private Sprite tsareenaPortrait;
    [SerializeField] private Sprite luciaHumanPortrait;
    [SerializeField] private Sprite luciaGhoulPortrait;

    [Header("Look")]
    [SerializeField] private float charactersPerSecond = 45f;
    [SerializeField] private float portraitHeight = 0.8f;        // fraction of the screen height
    [SerializeField] private float portraitBottom = 0.12f;       // how far up from the bottom they stand
    [SerializeField] private float portraitSideMargin = 0.05f;   // gap from the screen edge

    private static readonly Color Dim = new Color(0.4f, 0.4f, 0.45f, 1f);

    private GameObject root;
    private Image leftPortrait;
    private Image rightPortrait;
    private Image arrow;
    private GameObject nameTag;
    private Text nameText;
    private Text bodyText;

    // The game stays frozen while anything holds it. Dialogues and cutscenes both hold.
    private int holds;
    private bool frozen;
    private PlayerMovement movement;
    private PlayerShooting shooting;
    private Animator playerAnimator;
    private bool movementWasOn;
    private bool shootingWasOn;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;
        Build();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    // ---------- Freezing the game ----------

    public void Hold()
    {
        holds++;
        if (holds == 1) Freeze(true);
    }

    public void Release()
    {
        holds = Mathf.Max(0, holds - 1);
        if (holds == 0) StartCoroutine(UnfreezeNextFrame());
    }

    // Waits a frame so the click that closed the box can't also fire a bullet.
    private IEnumerator UnfreezeNextFrame()
    {
        yield return null;
        if (holds == 0) Freeze(false);
    }

    private void Freeze(bool on)
    {
        if (frozen == on) return;
        frozen = on;

        if (on)
        {
            Time.timeScale = 0f;

            movement = FindAnyObjectByType<PlayerMovement>();
            if (movement == null) return;

            shooting = movement.GetComponent<PlayerShooting>();
            playerAnimator = movement.GetComponent<Animator>();

            movementWasOn = movement.enabled;
            movement.enabled = false;

            if (shooting != null)
            {
                shootingWasOn = shooting.enabled;
                shooting.enabled = false;
            }

            // Let her settle into the idle pose even though time is stopped.
            if (playerAnimator != null) playerAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;

            if (movement.TryGetComponent(out Rigidbody2D body))
            {
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }
        }
        else
        {
            Time.timeScale = 1f;

            if (playerAnimator != null) playerAnimator.updateMode = AnimatorUpdateMode.Normal;
            if (movement == null) return;

            // If she died while this was happening, leave her controls off.
            PlayerDeath death = movement.GetComponent<PlayerDeath>();
            if (death != null && death.IsDying) return;

            movement.enabled = movementWasOn;
            if (shooting != null) shooting.enabled = shootingWasOn;
        }
    }

    // ---------- Playing a dialogue ----------

    public IEnumerator Play(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0) yield break;

        Hold();
        root.SetActive(true);

        // Work out who is in this conversation so only their portraits show.
        bool useLeft = false;
        Sprite firstRight = null;
        foreach (DialogueLine line in lines)
        {
            if (line.speaker == Speaker.Tsareena) useLeft = true;
            if (IsLucia(line.speaker) && firstRight == null) firstRight = PortraitFor(line.speaker);
        }

        ShowPortrait(leftPortrait, useLeft ? tsareenaPortrait : null, true);
        ShowPortrait(rightPortrait, firstRight, false);

        foreach (DialogueLine line in lines)
        {
            // Left side is Tsareena, right side is Lucia in whichever form is speaking.
            bool leftTalks = line.speaker == Speaker.Tsareena;
            bool rightTalks = IsLucia(line.speaker);

            if (rightTalks) ShowPortrait(rightPortrait, PortraitFor(line.speaker), false);
            leftPortrait.color = leftTalks ? Color.white : Dim;
            rightPortrait.color = rightTalks ? Color.white : Dim;

            nameTag.SetActive(line.speaker != Speaker.Narrator);
            nameText.text = NameOf(line.speaker);
            bodyText.color = line.speaker == Speaker.Narrator
                ? new Color(0.72f, 0.74f, 0.8f)
                : new Color(0.96f, 0.94f, 0.9f);
            bodyText.text = "";
            arrow.enabled = false;

            string text = line.text ?? "";
            float shown = 0f;
            while ((int)shown < text.Length)
            {
                shown += charactersPerSecond * Time.unscaledDeltaTime;
                bodyText.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));

                if (AdvancePressed()) break;   // pressing during typing shows the whole line
                yield return null;
            }

            bodyText.text = text;
            yield return null;   // so the same key press doesn't also skip to the next line

            // Wait for the player, with a little bobbing arrow.
            arrow.enabled = true;
            float t = 0f;
            while (!AdvancePressed())
            {
                t += Time.unscaledDeltaTime;
                arrow.rectTransform.anchoredPosition = new Vector2(-50f, 44f + Mathf.Sin(t * 6f) * 6f);
                yield return null;
            }
            yield return null;
        }

        root.SetActive(false);
        Release();
    }

    private static bool AdvancePressed()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        return (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.eKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    private static bool IsLucia(Speaker speaker)
    {
        return speaker == Speaker.LuciaHuman || speaker == Speaker.LuciaGhoul;
    }

    private static string NameOf(Speaker speaker)
    {
        switch (speaker)
        {
            case Speaker.Tsareena: return "Tsareena";
            case Speaker.LuciaHuman:
            case Speaker.LuciaGhoul: return "Lucia";
            default: return "";
        }
    }

    private Sprite PortraitFor(Speaker speaker)
    {
        switch (speaker)
        {
            case Speaker.Tsareena: return tsareenaPortrait;
            case Speaker.LuciaHuman: return luciaHumanPortrait;
            case Speaker.LuciaGhoul: return luciaGhoulPortrait;
            default: return null;
        }
    }

    // ---------- Building the box ----------

    private void ShowPortrait(Image image, Sprite sprite, bool left)
    {
        if (sprite == null)
        {
            image.gameObject.SetActive(false);
            return;
        }

        image.gameObject.SetActive(true);
        image.sprite = sprite;

        // The screen is laid out as 1920 x 1080 units.
        float height = 1080f * portraitHeight;
        float width = height * sprite.rect.width / sprite.rect.height;
        RectTransform rt = image.rectTransform;
        rt.sizeDelta = new Vector2(width, height);

        float x = 1920f * portraitSideMargin;
        float y = 1080f * portraitBottom;
        rt.anchorMin = rt.anchorMax = new Vector2(left ? 0f : 1f, 0f);
        rt.pivot = new Vector2(left ? 0f : 1f, 0f);
        rt.anchoredPosition = new Vector2(left ? x : -x, y);
    }

    private void Build()
    {
        Canvas canvas = UIBuilder.CreateCanvas("DialogueCanvas", 100);
        canvas.transform.SetParent(transform, false);
        root = canvas.gameObject;

        // Portraits are made first so the box draws in front of them.
        leftPortrait = UIBuilder.CreateImage("LeftPortrait", root.transform, Color.white);
        rightPortrait = UIBuilder.CreateImage("RightPortrait", root.transform, Color.white);
        leftPortrait.preserveAspect = true;
        rightPortrait.preserveAspect = true;

        Color accent = new Color(0.5f, 0.08f, 0.1f, 1f);

        Image border = UIBuilder.CreateImage("BoxBorder", root.transform, accent);
        RectTransform borderRt = border.rectTransform;
        borderRt.anchorMin = borderRt.anchorMax = new Vector2(0.5f, 0f);
        borderRt.pivot = new Vector2(0.5f, 0f);
        borderRt.sizeDelta = new Vector2(1560f, 276f);
        borderRt.anchoredPosition = new Vector2(0f, 34f);

        Image box = UIBuilder.CreateImage("Box", border.transform, new Color(0.07f, 0.07f, 0.09f, 0.95f));
        UIBuilder.Stretch(box.rectTransform, new Vector2(6f, 6f), new Vector2(-6f, -6f));

        Image tag = UIBuilder.CreateImage("NameTag", border.transform, accent);
        RectTransform tagRt = tag.rectTransform;
        tagRt.anchorMin = tagRt.anchorMax = new Vector2(0f, 1f);
        tagRt.pivot = new Vector2(0f, 0f);
        tagRt.sizeDelta = new Vector2(340f, 64f);
        tagRt.anchoredPosition = new Vector2(40f, -6f);
        nameTag = tag.gameObject;

        nameText = UIBuilder.CreateText("Name", tag.transform, 36, TextAnchor.MiddleCenter, Color.white);
        UIBuilder.Stretch(nameText.rectTransform, Vector2.zero, Vector2.zero);

        bodyText = UIBuilder.CreateText("Body", box.transform, 40, TextAnchor.UpperLeft, Color.white);
        UIBuilder.Stretch(bodyText.rectTransform, new Vector2(60f, 34f), new Vector2(-60f, -34f));

        // A small diamond that bobs when the line is finished.
        arrow = UIBuilder.CreateImage("Arrow", box.transform, new Color(0.9f, 0.85f, 0.8f, 1f));
        RectTransform arrowRt = arrow.rectTransform;
        arrowRt.anchorMin = arrowRt.anchorMax = new Vector2(1f, 0f);
        arrowRt.pivot = new Vector2(0.5f, 0.5f);
        arrowRt.sizeDelta = new Vector2(26f, 26f);
        arrowRt.anchoredPosition = new Vector2(-50f, 44f);
        arrowRt.localRotation = Quaternion.Euler(0f, 0f, 45f);

        root.SetActive(false);
    }
}
