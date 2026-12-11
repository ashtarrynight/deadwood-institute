using UnityEngine;
using UnityEngine.SceneManagement;

// Attach to the Player and every enemy.
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;

    private int current;

    public bool IsDead => current <= 0;

    private void Awake()
    {
        current = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;

        current -= amount;
        Debug.Log(name + " health: " + current);

        // Only the player has HurtFlash, so only she flashes red.
        if (TryGetComponent(out HurtFlash flash)) flash.Flash();

        bool isPlayer = GetComponent<PlayerMovement>() != null;
        bool hasMinionAnimator = TryGetComponent(out MinionAnimator minion);

        if (current > 0)
        {
            if (hasMinionAnimator) minion.PlayHurt();
            return;
        }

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