using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Tsareena's health kits. Press H to use one (heals 2 HP, like your groupmates' game).
// Chapter4HUD adds this to her automatically.
public class HealKitBag : MonoBehaviour
{
    [SerializeField] private int kits = 2;
    [SerializeField] private int healAmountPerKit = 2;

    private Health health;

    public int Count => kits;
    public event Action Changed;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    public void Add(int count)
    {
        kits += count;
        Changed?.Invoke();
    }

    public bool TryUse()
    {
        if (kits <= 0 || health == null || health.IsDead || health.IsFull) return false;

        kits--;
        health.Heal(healAmountPerKit);
        Changed?.Invoke();
        return true;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;   // not during dialogue

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame) TryUse();
    }
}
