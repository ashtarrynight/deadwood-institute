using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. Press J or the left mouse button to shoot.
[RequireComponent(typeof(PlayerMovement))]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private Bullet bulletPrefab;
    // An empty object at the tip of the gun barrel. Bullets appear here.
    [SerializeField] private Transform muzzle;
    [SerializeField] private float timeBetweenShots = 0.3f;

    private PlayerMovement movement;
    private float nextShotTime;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        bool pressed =
            (Keyboard.current != null && Keyboard.current.jKey.isPressed) ||
            (Mouse.current != null && Mouse.current.leftButton.isPressed);

        if (!pressed || Time.time < nextShotTime) return;
        nextShotTime = Time.time + timeBetweenShots;

        Chapter4Audio.Shot();
        Bullet bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.identity);
        bullet.Launch(movement.FacingDirection);

        // Flip the bullet picture when she faces left.
        Vector3 scale = bullet.transform.localScale;
        scale.x = Mathf.Abs(scale.x) * movement.FacingDirection;
        bullet.transform.localScale = scale;
    }
}
