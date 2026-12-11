using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to the Player. Plays her death animation, then shows the Game Over screen (or restarts if there isn't one).
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerDeath : MonoBehaviour
{
    // Drag ALL 18 sprites from Tsareena_Sheet_Death here, in order.
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float framesPerSecond = 12f;
    // How long the last frame stays on screen before the level restarts.
    [SerializeField] private float restartDelay = 1.5f;

    public bool IsDying { get; private set; }

    public void Die()
    {
        if (IsDying) return;
        IsDying = true;

        // Stop controls, walking animation and the red flash.
        if (TryGetComponent(out PlayerMovement movement)) movement.enabled = false;
        if (TryGetComponent(out PlayerShooting shooting)) shooting.enabled = false;
        if (TryGetComponent(out PlayerAnimation walkAnimation)) walkAnimation.enabled = false;
        if (TryGetComponent(out Animator animator)) animator.enabled = false;
        if (TryGetComponent(out HurtFlash flash)) flash.Hide();

        // Hide the gun and anything else attached to her.
        SpriteRenderer own = GetComponent<SpriteRenderer>();
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            if (r != own) r.enabled = false;
        }

        if (TryGetComponent(out Rigidbody2D body))
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        StartCoroutine(PlayAndRestart());
    }

    private IEnumerator PlayAndRestart()
    {
        SpriteRenderer own = GetComponent<SpriteRenderer>();

        foreach (Sprite frame in deathFrames)
        {
            own.sprite = frame;
            yield return new WaitForSeconds(1f / framesPerSecond);
        }

        yield return new WaitForSeconds(restartDelay);

        if (GameOverScreen.Instance != null) GameOverScreen.Instance.Show();
        else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}