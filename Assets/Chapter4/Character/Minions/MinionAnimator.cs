using System;
using UnityEngine;

// Attach to each minion INSTEAD of an Animator. Plays walk, hurt, attack and death pictures.
[RequireComponent(typeof(SpriteRenderer))]
public class MinionAnimator : MonoBehaviour
{
    // Drag the sprites from each sheet in here (click the arrow on the sheet, select all, drag).
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] hurtFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] deathFrames;

    [SerializeField] private float walkFps = 10f;
    [SerializeField] private float hurtFps = 16f;
    [SerializeField] private float attackFps = 12f;
    [SerializeField] private float deathFps = 8f;

    // Which attack frame is the moment the hit connects. Counting starts at 0.
    [SerializeField] private int strikeFrame = 3;

    // How long the body stays after the death animation ends.
    [SerializeField] private float lingerTime = 0.4f;

    // Fires once per attack, on the strike frame.
    public event Action OnStrike;

    public bool HasAttack => attackFrames != null && attackFrames.Length > 0;
    public bool IsAttacking => state == State.Attack;

    // GhoulChase sets this. When false, the walk animation rests on its first frame.
    public bool IsMoving { get; set; } = true;

    private enum State { Walk, Hurt, Attack, Death }

    private SpriteRenderer sprite;
    private State state = State.Walk;
    private float timer;
    private bool struck;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    public void PlayAttack()
    {
        if (state == State.Death || !HasAttack) return;
        state = State.Attack;
        timer = 0f;
        struck = false;
    }

    // A hit interrupts an attack, so the attack never lands.
    public void PlayHurt()
    {
        if (state == State.Death || hurtFrames.Length == 0) return;
        state = State.Hurt;
        timer = 0f;
    }

    public void PlayDeath()
    {
        if (state == State.Death) return;
        state = State.Death;
        timer = 0f;

        // Stop chasing, stop being hit by bullets, stop being hurtable.
        if (TryGetComponent(out GhoulChase chase)) chase.enabled = false;
        if (TryGetComponent(out Collider2D col)) col.enabled = false;
        if (TryGetComponent(out Rigidbody2D body))
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        float length = deathFrames.Length / deathFps;
        Destroy(gameObject, length + lingerTime);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        switch (state)
        {
            case State.Walk:
                if (IsMoving) Show(walkFrames, walkFps, true);
                else if (walkFrames.Length > 0) sprite.sprite = walkFrames[0];
                break;

            case State.Hurt:
                if (timer * hurtFps >= hurtFrames.Length)
                {
                    state = State.Walk;
                    timer = 0f;
                }
                else Show(hurtFrames, hurtFps, false);
                break;

            case State.Attack:
                UpdateAttack();
                break;

            case State.Death:
                Show(deathFrames, deathFps, false);
                break;
        }
    }

    private void UpdateAttack()
    {
        int index = (int)(timer * attackFps);

        if (index >= attackFrames.Length)
        {
            state = State.Walk;
            timer = 0f;
            return;
        }

        sprite.sprite = attackFrames[index];

        if (!struck && index >= strikeFrame)
        {
            struck = true;
            OnStrike?.Invoke();
        }
    }

    private void Show(Sprite[] frames, float fps, bool loop)
    {
        if (frames.Length == 0) return;

        int index = (int)(timer * fps);
        index = loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
        sprite.sprite = frames[index];
    }
}