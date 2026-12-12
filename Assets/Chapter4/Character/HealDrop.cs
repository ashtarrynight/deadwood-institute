using UnityEngine;

// Put on a minion: when it dies it may leave a HealKit where it fell.
// LuciaBoss adds this to the ghouls she summons.
public class HealDrop : MonoBehaviour
{
    public bool cancelled;

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        if (health != null) health.Died += OnDied;
    }

    private void OnDestroy()
    {
        if (health != null) health.Died -= OnDied;
    }

    private void OnDied()
    {
        if (cancelled) return;
        HealKit.Spawn(transform.position + Vector3.up * 0.9f);
    }
}
