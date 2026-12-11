using UnityEngine;

// Attach to each minion. Walks toward Tsareena, stops a short way in front of her and attacks.
// Bodies don't push each other, so Tsareena can walk through minions if she wants to.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Health))]
[RequireComponent(typeof(Collider2D))]
public class GhoulChase : MonoBehaviour
{
    [SerializeField] private float speed = 2f;
    [SerializeField] private float noticeDistance = 20f;

    [Header("Attack")]
    [SerializeField] private int damage = 1;
    // Time between the start of one attack and the start of the next.
    // Keep this longer than the attack animation, or it will chain attacks.
    [SerializeField] private float timeBetweenHits = 1.5f;
    [SerializeField] private float attackRange = 1.6f;   // how close it must be to hit her
    [SerializeField] private float attackHeight = 2.5f;  // she can jump over a minion to avoid hits

    // Stops turning when she is almost exactly on top of it. This prevents the left-right flipping.
    [SerializeField] private float turnDeadZone = 0.3f;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Collider2D myCollider;
    private MinionAnimator animator;
    private Health playerHealth;
    private Transform player;
    private float nextAttackTime;
    private float stopDistance;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        myCollider = GetComponent<Collider2D>();
        animator = GetComponent<MinionAnimator>();

        // Each minion stops at a slightly different distance, so a group doesn't stack in one spot.
        stopDistance = attackRange - Random.Range(0.1f, 0.7f);

        if (animator != null) animator.OnStrike += Strike;
    }

    private void OnDestroy()
    {
        if (animator != null) animator.OnStrike -= Strike;
    }

    private void Start()
    {
        PlayerMovement found = FindAnyObjectByType<PlayerMovement>();
        if (found != null)
        {
            player = found.transform;
            playerHealth = found.GetComponent<Health>();

            // Minions never block her, so she can walk through them.
            Physics2D.IgnoreCollision(myCollider, found.GetComponent<Collider2D>());
        }

        // Minions don't block each other either, so every one can reach her.
        foreach (GhoulChase other in FindObjectsByType<GhoulChase>(FindObjectsSortMode.None))
        {
            if (other != this) Physics2D.IgnoreCollision(myCollider, other.myCollider);
        }
    }

    private void FixedUpdate()
    {
        if (player == null) return;

        // Stand still while attacking, and when she is dead.
        bool attacking = animator != null && animator.IsAttacking;
        if (attacking || (playerHealth != null && playerHealth.IsDead))
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            if (animator != null) animator.IsMoving = false;
            return;
        }

        float gap = player.position.x - transform.position.x;
        float distance = Mathf.Abs(gap);

        // Walk toward her until we're in front of her.
        float move = 0f;
        if (distance < noticeDistance && distance > stopDistance) move = Mathf.Sign(gap);
        body.linearVelocity = new Vector2(move * speed, body.linearVelocity.y);
        if (animator != null) animator.IsMoving = move != 0f;

        // Face her, but not while she is almost directly on top of us.
        if (distance > turnDeadZone) sprite.flipX = gap < 0f;

        TryStartAttack();
    }

    private void TryStartAttack()
    {
        if (playerHealth == null || Time.time < nextAttackTime) return;
        if (!InRange()) return;

        nextAttackTime = Time.time + timeBetweenHits;

        if (animator != null && animator.HasAttack)
        {
            animator.PlayAttack();   // the damage comes later, on the strike frame
        }
        else
        {
            Strike();                // no attack animation, so hit straight away
        }
    }

    // Called on the strike frame. Only hurts her if she is still within reach.
    private void Strike()
    {
        if (playerHealth == null || playerHealth.IsDead) return;
        if (!InRange()) return;

        playerHealth.TakeDamage(damage);
    }

    private bool InRange()
    {
        float distance = Mathf.Abs(player.position.x - transform.position.x);
        float height = Mathf.Abs(player.position.y - transform.position.y);
        return distance <= attackRange && height <= attackHeight;
    }
}