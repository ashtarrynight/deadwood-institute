using System.Collections.Generic;
using UnityEngine;

// Attach to the Player. Shows the red "hurt" picture on top of her for a moment when she takes damage.
[RequireComponent(typeof(SpriteRenderer))]
public class HurtFlash : MonoBehaviour
{
    // Drag ALL the sprites from Tsareena_Sheet_Hurt here (click the arrow on the picture, select them all).
    [SerializeField] private Sprite[] hurtSprites;
    [SerializeField] private float flashTime = 0.3f;

    private SpriteRenderer main;
    private SpriteRenderer overlay;
    private readonly Dictionary<string, Sprite> lookup = new Dictionary<string, Sprite>();
    private float flashEnd;

    private void Awake()
    {
        main = GetComponent<SpriteRenderer>();

        // Match frames by the number at the end of their names (..._0, ..._1, and so on).
        foreach (Sprite s in hurtSprites) lookup[Suffix(s.name)] = s;

        GameObject child = new GameObject("HurtOverlay");
        child.transform.SetParent(transform, false);
        overlay = child.AddComponent<SpriteRenderer>();
        overlay.sortingLayerID = main.sortingLayerID;
        overlay.sortingOrder = main.sortingOrder + 1;
        overlay.enabled = false;
    }

    public void Flash()
    {
        flashEnd = Time.time + flashTime;
    }

    // Used when she dies, so the red picture doesn't sit on top of the death animation.
    public void Hide()
    {
        overlay.enabled = false;
        enabled = false;
    }

    // Runs after the Animator has picked this frame's sprite.
    private void LateUpdate()
    {
        float left = flashEnd - Time.time;
        if (left <= 0f || main.sprite == null)
        {
            overlay.enabled = false;
            return;
        }

        if (!lookup.TryGetValue(Suffix(main.sprite.name), out Sprite hurt))
        {
            overlay.enabled = false;
            return;
        }

        overlay.enabled = true;
        overlay.sprite = hurt;
        overlay.flipX = main.flipX;
        overlay.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / flashTime * 1.5f));
    }

    private static string Suffix(string spriteName)
    {
        return spriteName.Substring(spriteName.LastIndexOf('_') + 1);
    }
}