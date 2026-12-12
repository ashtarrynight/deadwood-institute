using System;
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

    // Fires as each line starts, so effects (like the memory flash) can react to what is said.
    public event Action<DialogueLine> LineShown;

    [Header("Portraits (drag the pictures here)")]
    [SerializeField] private Sprite tsareenaPortrait;
    [SerializeField] private Sprite luciaHumanPortrait;
    [SerializeField] private Sprite luciaGhoulPortrait;

    [Header("Look")]
    [SerializeField] private float charactersPerSecond = 45f;   // 0 = show the whole line at once
    [SerializeField] private string hintText = "[Press SPACE]";

    private static readonly Color PanelColor = new Color(0.05f, 0.05f, 0.08f, 0.93f);
    private static readonly Color PanelOutline = new Color(0.55f, 0.14f, 0.16f, 0.65f);
    private static readonly Color SpeakerGold = new Color(1f, 0.82f, 0.4f, 1f);

    private GameObject root;
    private Image portrait;
    private Text nameText;
    private Text bodyText;
    private Text hint;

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

    // canContinue (optional): the player can only move on while it returns true.
    // The opening uses it so the first line stays up until Tsareena has finished walking in.
    public IEnumerator Play(DialogueLine[] lines, Func<bool> canContinue = null)
    {
        if (lines == null || lines.Length == 0) yield break;

        Hold();
        root.SetActive(true);

        foreach (DialogueLine line in lines)
        {
            LineShown?.Invoke(line);

            // One portrait inside the box, always the person who is talking.
            Sprite face = PortraitFor(line.speaker);
            portrait.gameObject.SetActive(face != null);
            portrait.sprite = face;

            nameText.text = NameOf(line.speaker).ToUpperInvariant();
            bodyText.color = line.speaker == Speaker.Narrator
                ? new Color(0.78f, 0.8f, 0.86f)
                : Color.white;
            bodyText.text = "";
            hint.enabled = false;

            string text = line.text ?? "";
            if (charactersPerSecond > 0f)
            {
                float shown = 0f;
                while ((int)shown < text.Length)
                {
                    shown += charactersPerSecond * Time.unscaledDeltaTime;
                    bodyText.text = text.Substring(0, Mathf.Min(text.Length, (int)shown));

                    if (AdvancePressed()) break;   // pressing during typing shows the whole line
                    yield return null;
                }
            }

            bodyText.text = text;
            yield return null;   // so the same key press doesn't also skip to the next line

            while (true)
            {
                bool allowed = canContinue == null || canContinue();
                hint.enabled = allowed;
                if (allowed && AdvancePressed()) break;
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

    // ---------- Building the box (same look as the group's dialogue panel) ----------

    private void Build()
    {
        Canvas canvas = UIBuilder.CreateCanvas("DialogueCanvas", 100);
        canvas.transform.SetParent(transform, false);
        root = canvas.gameObject;

        // The panel: dark box along the bottom, 8% to 92% across, 4% to 32% up.
        Image panel = UIBuilder.CreateImage("DialoguePanel", root.transform, PanelColor);
        RectTransform panelRt = panel.rectTransform;
        panelRt.anchorMin = new Vector2(0.08f, 0.04f);
        panelRt.anchorMax = new Vector2(0.92f, 0.32f);
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = PanelOutline;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Speaker portrait on the left, inside the box.
        portrait = UIBuilder.CreateImage("DialoguePortrait", panel.transform, Color.white);
        portrait.preserveAspect = true;
        SetAnchors(portrait.rectTransform, new Vector2(0.02f, 0.1f), new Vector2(0.16f, 0.9f), Vector2.zero, Vector2.zero);

        // Speaker name (gold, bold, capitals).
        nameText = UIBuilder.CreateText("SpeakerText", panel.transform, 36, TextAnchor.UpperLeft, SpeakerGold);
        nameText.fontStyle = FontStyle.Bold;
        SetAnchors(nameText.rectTransform, new Vector2(0.18f, 0.70f), new Vector2(0.98f, 1f), Vector2.zero, new Vector2(0f, -12f));

        // The line being spoken.
        bodyText = UIBuilder.CreateText("BodyText", panel.transform, 34, TextAnchor.UpperLeft, Color.white);
        SetAnchors(bodyText.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.98f, 0.70f), Vector2.zero, Vector2.zero);

        // "[Press SPACE]" in the bottom right once the line is finished.
        hint = UIBuilder.CreateText("ContinueHint", panel.transform, 24, TextAnchor.MiddleRight, new Color(0.75f, 0.75f, 0.8f, 0.9f));
        hint.text = hintText;
        SetAnchors(hint.rectTransform, new Vector2(0.18f, 0f), new Vector2(0.98f, 0.18f), Vector2.zero, new Vector2(-12f, 0f));

        root.SetActive(false);
    }

    private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }
}
