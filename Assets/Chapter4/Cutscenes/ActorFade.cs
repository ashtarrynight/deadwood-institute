using System.Collections;
using UnityEngine;

// Put on Lucia (both forms). Lets her fade in and out, even while the game is frozen.
[RequireComponent(typeof(SpriteRenderer))]
public class ActorFade : MonoBehaviour
{
    [SerializeField] private float duration = 1f;
    [SerializeField] private bool startHidden = true;
    // Switch the object off after fading out.
    [SerializeField] private bool turnOffWhenHidden = true;

    private SpriteRenderer sprite;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        if (startHidden) SetAlpha(0f);
    }

    // Hook these up to the cutscene's events.
    public void FadeIn()
    {
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Fade(1f));
    }

    public void FadeOut()
    {
        if (!gameObject.activeInHierarchy) return;
        StopAllCoroutines();
        StartCoroutine(Fade(0f));
    }

    private IEnumerator Fade(float target)
    {
        float start = sprite.color.a;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }

        SetAlpha(target);
        if (target == 0f && turnOffWhenHidden) gameObject.SetActive(false);
    }

    private void SetAlpha(float alpha)
    {
        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }
}
