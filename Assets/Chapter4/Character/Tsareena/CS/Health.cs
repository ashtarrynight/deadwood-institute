using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to the Player and every enemy.
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;

    // Seconds of protection after a hit. Set about 1.2 on the Player, leave 0 on enemies.
    [SerializeField] private float invulnerableSeconds = 0f;

    private int current;
    private float safeUntil;

    public bool IsDead => current <= 0;
    public int CurrentHealth => current;
    public int MaxHealth => maxHealth;

    // The HUD listens to this to flash the screen. The number is how much damage was taken.
    public event Action<int> Damaged;

    // Fires once when health reaches zero.
    public event Action Died;

    // Set by the boss: when true, nothing here destroys or animates the object on death.
    // The boss script decides what happens instead.
    public bool CustomDeath { get; set; }

    private void Awake()
    {
        current = maxHealth;
    }

    public bool IsFull => current >= maxHealth;

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead || IsFull) return;
        current = Mathf.Min(maxHealth, current + amount);
        Chapter4Audio.Heal();
        HitPopups.ShowText(transform.position + Vector3.up * 5.2f, "+" + amount + " HP", new Color(0.35f, 1f, 0.55f), 1.1f);
        HitPopups.SpawnSparks(transform.position + Vector3.up * 2.5f, new Color(0.3f, 1f, 0.5f), 8);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        if (Time.time < safeUntil) return;
        if (invulnerableSeconds > 0f) safeUntil = Time.time + invulnerableSeconds;

        current = Mathf.Max(0, current - amount);

        // Only the player has HurtFlash, so only she flashes red.
        if (TryGetComponent(out HurtFlash flash)) flash.Flash();

        bool isPlayer = GetComponent<PlayerMovement>() != null;
        bool hasMinionAnimator = TryGetComponent(out MinionAnimator minion);

        // Sound, shake and a tiny freeze so hits feel heavy.
        if (isPlayer)
        {
            Chapter4Audio.PlayerHurt();
            CameraFollow.Shake(0.3f, 0.25f);
            Chapter4Audio.HitStop(0.06f);
        }
        else
        {
            if (current > 0) Chapter4Audio.EnemyHit(); else Chapter4Audio.EnemyDie();
            if (CustomDeath) Chapter4Audio.HitStop(0.035f);   // only the boss
        }

        // Floating number and sparks.
        if (isPlayer)
        {
            HitPopups.ShowText(transform.position + Vector3.up * 5.2f, "-" + amount, new Color(1f, 0.25f, 0.25f), 1.1f);
        }
        else
        {
            HitPopups.ShowText(transform.position + Vector3.up * 5f, "-" + amount, new Color(1f, 0.85f, 0.35f), 0.9f);
            HitPopups.SpawnSparks(transform.position + Vector3.up * 2.5f, new Color(0.75f, 0.15f, 0.2f), current > 0 ? 6 : 10);
        }

        Damaged?.Invoke(amount);

        if (current > 0)
        {
            if (hasMinionAnimator) minion.PlayHurt();
            return;
        }

        Died?.Invoke();
        if (CustomDeath) return;

        if (isPlayer)
        {
            // Tsareena died: play her death animation, or restart at once if she has none.
            if (TryGetComponent(out PlayerDeath death)) death.Die();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else if (hasMinionAnimator)
        {
            minion.PlayDeath();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
