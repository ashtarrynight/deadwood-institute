using UnityEngine;

// Plays Lucia's ghoul pictures: walk, swipe and rush. Put it on the same object as LuciaBoss.
// Drag the frames of each sheet (in order) into the three lists.
// Select all frames in the Project window, then drag them onto the list's name.
[RequireComponent(typeof(SpriteRenderer))]
public class LuciaAnimator : MonoBehaviour
{
    [Header("Frames, in order")]
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] swipeFrames;
    [SerializeField] private Sprite[] rushFrames;

    [Header("Speed (frames per second)")]
    [SerializeField] private float walkFps = 9f;
    [SerializeField] private float swipeFps = 10f;
    [SerializeField] private float rushFps = 12f;

    [Header("Swipe")]
    [Tooltip("Which swipe frame has the claws out. The hit lands here (counting from 0).")]
    [SerializeField] private int strikeFrame = 4;

    private enum Mode { Idle, Walk, Swipe, Rush, Pose }

    private SpriteRenderer sprite;
    private Mode mode = Mode.Idle;
    private float clock;

    // LuciaBoss raises this when she is enraged.
    public float SpeedScale { get; set; } = 1f;

    public int StrikeFrame => strikeFrame;
    // Which frame the swipe or rush is on right now.
    public int Frame { get; private set; }
    // True once a swipe or rush has played its last frame.
    public bool Finished { get; private set; }

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        mode = Mode.Pose;   // so PlayIdle below really runs
        PlayIdle();
    }

    public void PlayIdle()
    {
        if (mode == Mode.Idle) return;
        mode = Mode.Idle;
        Show(walkFrames, 0);
    }

    public void PlayWalk()
    {
        if (mode == Mode.Walk) return;
        mode = Mode.Walk;
        clock = 0f;
    }

    public void PlaySwipe()
    {
        mode = Mode.Swipe;
        clock = 0f;
        Frame = 0;
        Finished = false;
        Show(swipeFrames, 0);
    }

    public void PlayRush()
    {
        mode = Mode.Rush;
        clock = 0f;
        Frame = 0;
        Finished = false;
        Show(rushFrames, 0);
    }

    // Holds one picture from the swipe sheet: 1 = ready to pounce, 2 = arm raised,
    // 4 = claws out, 6 = hunched over (tired, or beaten).
    public void PoseSwipe(int index)
    {
        mode = Mode.Pose;
        Show(swipeFrames, index);
    }

    private void Update()
    {
        switch (mode)
        {
            case Mode.Walk:
                clock += Time.deltaTime * walkFps * SpeedScale;
                Show(walkFrames, (int)clock % Mathf.Max(1, walkFrames.Length));
                break;

            case Mode.Swipe:
                Step(swipeFrames, swipeFps);
                break;

            case Mode.Rush:
                Step(rushFrames, rushFps);
                break;
        }
    }

    // Plays through once and then stays on the last frame.
    private void Step(Sprite[] frames, float fps)
    {
        if (frames == null || frames.Length == 0) return;

        clock += Time.deltaTime * fps * SpeedScale;
        int index = (int)clock;

        if (index >= frames.Length)
        {
            index = frames.Length - 1;
            Finished = true;
        }

        Frame = index;
        Show(frames, index);
    }

    private void Show(Sprite[] frames, int index)
    {
        if (frames == null || frames.Length == 0) return;
        sprite.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }
}
