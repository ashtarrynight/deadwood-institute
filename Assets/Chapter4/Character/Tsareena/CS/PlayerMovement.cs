using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. Moves with A/D or the arrow keys, jumps with Space.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    // These show up in the Inspector, so you can tune them without editing code.
    [SerializeField] private float speed = 6f;
    [SerializeField] private float jumpSpeed = 10f;

    // 1 = facing right, -1 = facing left. The shooting script will use this.
    public int FacingDirection { get; private set; } = 1;

    private Rigidbody2D body;
    private ContactFilter2D groundFilter;
    private float moveInput;
    private bool jumpRequested;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        // Only count contacts from underneath as "ground", not walls.
        groundFilter.SetNormalAngle(45f, 135f);
        groundFilter.useTriggers = false;
    }

    // Read the keyboard every frame so no key press gets missed.
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        moveInput = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveInput -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveInput += 1f;

        if (keyboard.spaceKey.wasPressedThisFrame) jumpRequested = true;

        if (moveInput != 0f) Face(moveInput > 0f ? 1 : -1);
    }

    // Physics changes go here.
    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        velocity.x = moveInput * speed;

        if (jumpRequested && body.IsTouching(groundFilter))
        {
            velocity.y = jumpSpeed;
        }

        jumpRequested = false;
        body.linearVelocity = velocity;
    }

    // Mirror the sprite to match the direction of movement.
    private void Face(int direction)
    {
        FacingDirection = direction;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }
}