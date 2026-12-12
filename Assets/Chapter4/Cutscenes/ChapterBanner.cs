using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Shows the "CHAPTER 4" title card when the scene starts, in the same style as the group's chapters.
// Put this on any empty GameObject (for example one named "ChapterBanner"). Edit the title in the Inspector.
public class ChapterBanner : MonoBehaviour
{
    [SerializeField] private string title = "CHAPTER 4 — WATER FOUNTAIN";
    [SerializeField] private float fadeIn = 0.6f;
    [SerializeField] private float stay = 1.8f;
    [SerializeField] private float fadeOut = 0.8f;

    [Header("Tsareena walks in from the left during the first line")]
    [SerializeField] private bool walkIn = true;
    [SerializeField] private float walkSeconds = 5f;
    [Tooltip("How far past the left edge of the screen she starts, so she is hidden.")]
    [SerializeField] private float startMargin = 3f;

    [Header("Plays once the banner has faded out")]
    [SerializeField] private DialogueLine[] openingLines =
    {
        new DialogueLine(Speaker.Narrator, "Tsareena slowly walks down the hallway, still tired and thirsty."),
        new DialogueLine(Speaker.Tsareena, "I'm so thirsty... Wait. The water fountain. I remember where it is."),
        new DialogueLine(Speaker.Narrator, "Suddenly, she remembers. She heads toward the fountain.")
    };

    private void Start()
    {
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        // The game waits: no walking, shooting, spawning or timers until the banner and the
        // opening dialogue are done.
        DialogueUI ui = DialogueUI.Instance;
        if (ui != null) ui.Hold();

        // Tsareena starts out of sight, off the left edge of the screen.
        Transform player = null;
        Vector3 finalPosition = Vector3.zero;
        float startX = 0f;
        CameraFollow follow = null;
        Rigidbody2D body = null;
        Animator animator = null;
        PlayerAnimation playerAnimation = null;

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        follow = FindAnyObjectByType<CameraFollow>();
        if (walkIn && movement != null && follow != null && Camera.main != null)
        {
            player = movement.transform;
            finalPosition = player.position;

            // The camera stays where it will be at the end, so she can walk into the picture.
            follow.SnapTo(finalPosition.x);
            follow.Paused = true;

            Camera cam = Camera.main;
            startX = cam.transform.position.x - cam.orthographicSize * cam.aspect - startMargin;

            body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;   // no physics while she is moved by hand
            }

            animator = player.GetComponent<Animator>();
            playerAnimation = player.GetComponent<PlayerAnimation>();
            if (playerAnimation != null) playerAnimation.enabled = false;   // it would force the idle pose

            Vector3 scale = player.localScale;
            player.localScale = new Vector3(Mathf.Abs(scale.x), scale.y, scale.z);   // facing right
            player.position = new Vector3(startX, finalPosition.y, finalPosition.z);
            if (animator != null) animator.SetFloat("Speed", 0f);
        }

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

        // Then the opening dialogue.
        yield return new WaitForSecondsRealtime(0.3f);
        bool walking = player != null;
        if (walking) StartCoroutine(Walk(player, startX, finalPosition, animator, () => walking = false));

        if (ui != null && openingLines != null && openingLines.Length > 0)
        {
            // The first line plays while she walks. The rest wait until she has arrived.
            DialogueLine[] first = { openingLines[0] };
            // The line stays up until she has arrived, so nobody waits on a blank screen.
            yield return ui.Play(first, () => !walking);

            while (walking) yield return null;

            if (openingLines.Length > 1)
            {
                DialogueLine[] rest = new DialogueLine[openingLines.Length - 1];
                System.Array.Copy(openingLines, 1, rest, 0, rest.Length);
                yield return ui.Play(rest);
            }
        }
        else
        {
            while (walking) yield return null;
        }

        // Give her back to the game.
        if (player != null)
        {
            player.position = finalPosition;
            if (body != null)
            {
                body.position = finalPosition;
                body.linearVelocity = Vector2.zero;
                body.simulated = true;
            }
            if (playerAnimation != null) playerAnimation.enabled = true;
            follow.Paused = false;
        }

        // Now the chapter starts.
        if (ui != null) ui.Release();
    }

    // Walks her in on a fixed timer. Uses real time, because the game is frozen.
    private IEnumerator Walk(Transform player, float fromX, Vector3 to, Animator animator, System.Action done)
    {
        for (float t = 0f; t < walkSeconds; t += Time.unscaledDeltaTime)
        {
            float k = t / walkSeconds;   // steady, slow walk
            player.position = new Vector3(Mathf.Lerp(fromX, to.x, k), to.y, to.z);
            if (animator != null) animator.SetFloat("Speed", 4f);
            yield return null;
        }

        player.position = to;
        if (animator != null) animator.SetFloat("Speed", 0f);
        done();
    }
}
