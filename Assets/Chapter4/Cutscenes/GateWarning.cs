using UnityEngine;

// Put on an invisible trigger just before the gate. When she walks up to a closed gate,
// she says she needs to clear the area first. It plays again each time she comes back.
[RequireComponent(typeof(Collider2D))]
public class GateWarning : MonoBehaviour
{
    [SerializeField] private Gate gate;

    // Placeholder lines. Change them here or in the Inspector.
    [SerializeField] private DialogueLine[] lines =
    {
        new DialogueLine(Speaker.Tsareena, "The fountain is right there... but they're still everywhere."),
        new DialogueLine(Speaker.Tsareena, "I need to clear the area first before I go any closer.")
    };

    // Seconds before the warning can play again.
    [SerializeField] private float cooldown = 3f;

    private bool playing;
    private float nextTime;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerMovement>() == null) return;
        if (gate == null || gate.IsOpen || playing) return;
        if (Time.unscaledTime < nextTime || DialogueUI.Instance == null) return;

        StartCoroutine(Run());
    }

    private System.Collections.IEnumerator Run()
    {
        playing = true;
        yield return DialogueUI.Instance.Play(lines);
        playing = false;
        nextTime = Time.unscaledTime + cooldown;
    }
}
