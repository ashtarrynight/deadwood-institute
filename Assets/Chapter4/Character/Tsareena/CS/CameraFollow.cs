using UnityEngine;

// Attach to Main Camera. Follows the player sideways and never shows past the ends of the hallway.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;

    // World X of the far left and far right edges of the whole hallway.
    [SerializeField] private float levelLeft = -10.6f;
    [SerializeField] private float levelRight = 40f;

    // Higher = the camera lags behind more. 0.1 to 0.2 feels smooth.
    [SerializeField] private float smoothTime = 0.15f;

    private Camera cam;
    private float velocityX;

    public static CameraFollow Instance { get; private set; }

    private Vector3 lastShake;
    private float shakeLeft, shakeDuration, shakeStrength;

    // Shakes the screen. Strength is in world units (0.2 small, 0.5 big).
    public static void Shake(float strength, float seconds)
    {
        if (Instance == null) return;
        if (strength < Instance.shakeStrength * (Instance.shakeLeft / Mathf.Max(0.01f, Instance.shakeDuration))) return;
        Instance.shakeStrength = strength;
        Instance.shakeDuration = Instance.shakeLeft = seconds;
    }

    // The opening scene switches the camera off while Tsareena walks in.
    public bool Paused { get; set; }

    // Puts the camera exactly where it would be for a player standing at this X.
    public void SnapTo(float playerX)
    {
        if (cam == null) cam = GetComponent<Camera>();

        float halfWidth = cam.orthographicSize * cam.aspect;
        float minX = levelLeft + halfWidth;
        float maxX = levelRight - halfWidth;
        float goalX = minX > maxX ? (levelLeft + levelRight) / 2f : Mathf.Clamp(playerX, minX, maxX);

        transform.position = new Vector3(goalX, transform.position.y, transform.position.z);
        velocityX = 0f;
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        Instance = this;
    }

    // LateUpdate runs after the player has moved, which avoids jitter.
    private void LateUpdate()
    {
        // Take last frame's shake off first, so it never builds up.
        transform.position -= lastShake;
        lastShake = Vector3.zero;

        if (target != null && !Paused) Follow();

        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(shakeLeft / shakeDuration);
            lastShake = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * shakeStrength * k;
            transform.position += lastShake;
        }
    }

    private void Follow()
    {

        float halfWidth = cam.orthographicSize * cam.aspect;
        float minX = levelLeft + halfWidth;
        float maxX = levelRight - halfWidth;

        float goalX = minX > maxX
            ? (levelLeft + levelRight) / 2f
            : Mathf.Clamp(target.position.x, minX, maxX);

        float newX = Mathf.SmoothDamp(transform.position.x, goalX, ref velocityX, smoothTime);
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);
    }
}
