using System.Collections;
using UnityEngine;

// Placeholder sounds made in code: no audio files needed. Swap in real ones whenever you have them.
// Chapter4HUD adds this automatically. Everything is safe to call even if it isn't in the scene.
public class Chapter4Audio : MonoBehaviour
{
    public static Chapter4Audio Instance { get; private set; }

    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float droneVolume = 0.35f;

    private const int Rate = 22050;

    private AudioSource sfx, drone, bossLayer, heart;
    private AudioClip shot, hurt, hit, die, heal, orb, whoosh, roar, droneClip, bossClip, heartClip;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;

        BuildClips();

        sfx = NewSource(false, 1f);
        drone = NewSource(true, droneVolume);
        bossLayer = NewSource(true, 0f);
        heart = NewSource(true, 0f);

        drone.clip = droneClip; drone.Play();
        bossLayer.clip = bossClip; bossLayer.Play();
        heart.clip = heartClip; heart.Play();

        // Sounds keep going while the game is paused for dialogue.
        drone.ignoreListenerPause = bossLayer.ignoreListenerPause = heart.ignoreListenerPause = true;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private AudioSource NewSource(bool loop, float volume)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.volume = volume;
        s.spatialBlend = 0f;
        return s;
    }

    // ---------- Things to call ----------

    public static void Shot()    { Play(i => i.shot, 0.5f); }
    public static void PlayerHurt() { Play(i => i.hurt, 0.9f); }
    public static void EnemyHit()   { Play(i => i.hit, 0.6f); }
    public static void EnemyDie()   { Play(i => i.die, 0.7f); }
    public static void Heal()    { Play(i => i.heal, 0.7f); }
    public static void Orb()     { Play(i => i.orb, 0.6f); }
    public static void Whoosh()  { Play(i => i.whoosh, 0.8f); }
    public static void Roar()    { Play(i => i.roar, 1f); }

    // Low thumping heartbeat when Tsareena is nearly dead.
    public static void SetHeartbeat(bool on)
    {
        if (Instance == null) return;
        Instance.heart.volume = Mathf.MoveTowards(Instance.heart.volume, on ? 0.7f : 0f, Time.unscaledDeltaTime * 2f);
    }

    // The extra dark layer for the boss fight.
    public static void BossFight(bool on)
    {
        if (Instance != null) Instance.StartCoroutine(Instance.FadeBoss(on));
    }

    // A tiny freeze when something hits hard.
    public static void HitStop(float seconds)
    {
        if (Instance == null || Time.timeScale < 0.99f) return;
        Instance.StartCoroutine(Instance.Freeze(seconds));
    }

    private static void Play(System.Func<Chapter4Audio, AudioClip> pick, float volume)
    {
        if (Instance == null) return;
        Instance.sfx.pitch = Random.Range(0.94f, 1.06f);
        Instance.sfx.PlayOneShot(pick(Instance), volume * Instance.sfxVolume);
    }

    private IEnumerator FadeBoss(bool on)
    {
        float target = on ? 0.4f : 0f;
        while (!Mathf.Approximately(bossLayer.volume, target))
        {
            bossLayer.volume = Mathf.MoveTowards(bossLayer.volume, target, Time.unscaledDeltaTime * 0.3f);
            yield return null;
        }
    }

    private IEnumerator Freeze(float seconds)
    {
        Time.timeScale = 0.02f;
        yield return new WaitForSecondsRealtime(seconds);
        // If a dialogue froze the game in the meantime, leave it alone.
        if (Mathf.Abs(Time.timeScale - 0.02f) < 0.001f) Time.timeScale = 1f;
    }

    // ---------- Making the sounds ----------

    private void BuildClips()
    {
        shot = Make(0.18f, (t, n) => (n * Mathf.Exp(-t * 35f) * 0.6f + Mathf.Sin(6.2832f * 140f * t) * Mathf.Exp(-t * 25f) * 0.5f));
        hurt = Make(0.35f, (t, n) => (Mathf.Sin(6.2832f * 85f * t) * Mathf.Exp(-t * 9f) * 0.8f + n * Mathf.Exp(-t * 20f) * 0.4f));
        hit = Make(0.12f, (t, n) => (n * Mathf.Exp(-t * 45f) * 0.5f + Mathf.Sin(6.2832f * 260f * t) * Mathf.Exp(-t * 40f) * 0.4f));
        die = Make(0.6f, (t, n) => (Mathf.Sin(6.2832f * Mathf.Lerp(240f, 55f, t / 0.6f) * t) * Mathf.Exp(-t * 4f) * 0.6f + n * Mathf.Exp(-t * 8f) * 0.25f));
        heal = Make(0.6f, (t, n) =>
        {
            float a = Mathf.Sin(6.2832f * 660f * t) * Mathf.Exp(-t * 6f);
            float b = t > 0.12f ? Mathf.Sin(6.2832f * 880f * (t - 0.12f)) * Mathf.Exp(-(t - 0.12f) * 6f) : 0f;
            return (a + b) * 0.4f;
        });
        orb = Make(0.4f, (t, n) => Mathf.Sin(6.2832f * Mathf.Lerp(180f, 420f, t / 0.4f) * t) * Mathf.Sin(3.1416f * t / 0.4f) * 0.5f + n * Mathf.Sin(3.1416f * t / 0.4f) * 0.12f);
        whoosh = Make(0.7f, (t, n) => n * Mathf.Sin(3.1416f * Mathf.Pow(t / 0.7f, 0.7f)) * 0.55f);
        roar = Make(1.3f, (t, n) =>
        {
            float vib = 1f + 0.05f * Mathf.Sin(6.2832f * 7f * t);
            float saw = ((t * 75f * vib) % 1f) * 2f - 1f;
            return (saw * 0.45f + n * 0.35f) * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t * 20f);
        });

        // Loops: whole numbers of cycles so they join without a click.
        droneClip = Make(4f, (t, n) =>
            (Mathf.Sin(6.2832f * 55f * t) * 0.5f + Mathf.Sin(6.2832f * 82.5f * t) * 0.25f + Mathf.Sin(6.2832f * 110.25f * t) * 0.18f)
            * (0.75f + 0.25f * Mathf.Sin(6.2832f * 0.5f * t)) + n * 0.02f);
        bossClip = Make(4f, (t, n) =>
            (Mathf.Sin(6.2832f * 41f * t) * 0.5f + Mathf.Sin(6.2832f * 61.5f * t) * 0.3f)
            * (0.6f + 0.4f * Mathf.Sin(6.2832f * 2f * t)) + n * 0.03f);
        heartClip = Make(1f, (t, n) =>
        {
            float a = Mathf.Sin(6.2832f * 60f * t) * Mathf.Exp(-t * 25f);
            float t2 = t - 0.28f;
            float b = t2 > 0f ? Mathf.Sin(6.2832f * 55f * t2) * Mathf.Exp(-t2 * 25f) * 0.8f : 0f;
            return (a + b) * 0.9f;
        });
    }

    // Builds a mono clip. The function gets the time in seconds and a bit of random noise.
    private static AudioClip Make(float seconds, System.Func<float, float, float> sample)
    {
        int count = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[count];
        System.Random rng = new System.Random(count);
        for (int i = 0; i < count; i++)
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[i] = Mathf.Clamp(sample(i / (float)Rate, noise), -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("Ch4Sound", count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
