using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// One part of a cutscene: some dialogue, with events that run before and after it.
[System.Serializable]
public class CutsceneStep
{
    public string label;
    public DialogueLine[] lines;
    // Runs before the dialogue starts. Use it to make someone appear.
    public UnityEvent onStart = new UnityEvent();
    // Runs after the dialogue ends.
    public UnityEvent onEnd = new UnityEvent();
    // A quiet moment after the step, in seconds.
    public float pauseAfter = 0.4f;
}

// Plays a list of steps in order while the game is frozen. Call Begin() to start it.
// The steps below are placeholder lines for the fountain scene. Edit them in the Inspector.
public class CutsceneDirector : MonoBehaviour
{
    [SerializeField] private CutsceneStep[] steps =
    {
        new CutsceneStep
        {
            label = "Drinking at the fountain",
            lines = new[]
            {
                new DialogueLine(Speaker.Narrator, "Tsareena bends over the fountain and drinks. The water is cold, and it tastes like metal."),
                new DialogueLine(Speaker.Tsareena, "Better... a little better. Just a bit further.")
            }
        },
        new CutsceneStep
        {
            label = "Lucia appears",
            lines = new[]
            {
                new DialogueLine(Speaker.LuciaHuman, "Tsareena... is that really you?"),
                new DialogueLine(Speaker.Tsareena, "Lucia? You were my best friend... why can't I remember you?"),
                new DialogueLine(Speaker.LuciaHuman, "Of course you can't. You never wanted to remember.")
            }
        },
        new CutsceneStep
        {
            label = "Lucia turns",
            lines = new[]
            {
                new DialogueLine(Speaker.LuciaGhoul, "Everyone knew what you were. Everyone watched!"),
                new DialogueLine(Speaker.Tsareena, "Lucia, wait... I don't understand!"),
                new DialogueLine(Speaker.LuciaGhoul, "Then I'll make you remember.")
            }
        }
    };

    // Runs when the last step ends. Hook up the start of the boss fight here.
    public UnityEvent onFinished;

    private bool started;

    // Hook this up to the fountain trigger.
    public void Begin()
    {
        if (started || DialogueUI.Instance == null) return;
        started = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // Hold the whole time, so the game doesn't unfreeze between steps.
        DialogueUI.Instance.Hold();

        foreach (CutsceneStep step in steps)
        {
            step.onStart.Invoke();

            if (step.lines != null && step.lines.Length > 0)
            {
                yield return DialogueUI.Instance.Play(step.lines);
            }

            step.onEnd.Invoke();

            if (step.pauseAfter > 0f) yield return new WaitForSecondsRealtime(step.pauseAfter);
        }

        onFinished.Invoke();
        DialogueUI.Instance.Release();
    }
}
