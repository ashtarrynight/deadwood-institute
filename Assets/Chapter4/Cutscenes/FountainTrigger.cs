using UnityEngine;
using UnityEngine.Events;

// Put on an invisible trigger inside the fountain room. Fires once when Tsareena walks in.
[RequireComponent(typeof(Collider2D))]
public class FountainTrigger : MonoBehaviour
{
    // Hook up: spawner > StopSpawning now. Later: the water dialogue, then the boss.
    public UnityEvent onPlayerEntered;

    private bool used;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (used || other.GetComponent<PlayerMovement>() == null) return;

        used = true;
        onPlayerEntered.Invoke();
    }
}
