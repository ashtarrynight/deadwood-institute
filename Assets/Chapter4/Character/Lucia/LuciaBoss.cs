using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Put this on the Lucia GHOUL object (the one with Health, a Collider2D and ActorFade).
// Call BeginFight() when the fountain cutscene ends. It does the rest:
//   - shows her health bar and the objective,
//   - she walks up, then picks between a rush, a melee swipe and spitting orbs,
//   - every 15-20 seconds she turns more ghouls on Tsareena,
//   - below half health she gets faster,
//   - when she falls she turns human, says her last lines and the chapter complete panel shows.
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Collider2D))]
public class LuciaBoss : MonoBehaviour
{
    [Header("Who is who")]
    [Tooltip("The human Lucia object. She appears here when the ghoul falls.")]
    [SerializeField] private ActorFade humanForm;
    [Tooltip("Tick if the ghoul picture faces RIGHT, like the minions do.")]
    [SerializeField] private bool artFacesRight = true;
    [Tooltip("Sets the hit box to fit the new ghoul pictures (feet at the object's position). Only works with a BoxCollider2D.")]
    [SerializeField] private bool autoSizeCollider = true;
    [SerializeField] private Vector2 colliderSize = new Vector2(2.2f, 5.8f);
    [SerializeField] private Vector2 colliderOffset = new Vector2(0f, 2.9f);

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float levelLeft = -9.6f;
    [SerializeField] private float levelRight = 48f;
    [Tooltip("Random wait between attacks (seconds).")]
    [SerializeField] private Vector2 pauseBetweenAttacks = new Vector2(0.8f, 1.6f);

    [Header("Melee swipe")]
    [SerializeField] private float meleeRange = 2.5f;
    [SerializeField] private float meleeWindup = 0.45f;
    [SerializeField] private int meleeDamage = 2;

    [Header("Rush")]
    [SerializeField] private float rushWindup = 0.8f;
    [SerializeField] private float rushSpeed = 16f;
    [SerializeField] private float rushMaxTime = 1.4f;
    [SerializeField] private int rushDamage = 2;
    [Tooltip("Only this much of her body (from her feet up) hurts during a rush, so Tsareena can jump over it.")]
    [SerializeField] private float rushHitHeight = 3f;
    [SerializeField] private float rushRecovery = 1.2f;

    [Header("Orbs")]
    [SerializeField] private int orbsPerVolley = 3;
    [SerializeField] private float orbInterval = 0.4f;
    [SerializeField] private float orbSpeed = 9f;
    [SerializeField] private int orbDamage = 1;
    [SerializeField] private float orbWindup = 0.4f;

    [Header("Turning others on you")]
    [SerializeField] private GameObject[] minionPrefabs;
    [SerializeField] private Vector2 summonEvery = new Vector2(15f, 20f);
    [Tooltip("How many groups appear each time she summons.")]
    [SerializeField] private int groupsPerSummon = 3;
    [SerializeField] private int minionsPerGroup = 3;
    [Tooltip("She won't summon while this many of her ghouls are still alive.")]
    [SerializeField] private int maxMinionsAlive = 9;
    [Tooltip("She stops and raises her arm for this long while the ghouls rise.")]
    [SerializeField] private float summonPause = 1.5f;
    [Tooltip("Exactly 1 out of every this many summoned ghouls drops a health kit.")]
    [SerializeField] private int healDropEvery = 4;

    [Header("Difficulty")]
    [Tooltip("Everything she does is this much faster: walking, winding up, attacking, pauses. 1 = the old speed.")]
    [SerializeField] private float aggression = 1.3f;
    [Tooltip("Extra orbs per volley once she is below half health.")]
    [SerializeField] private int extraOrbsWhenEnraged = 2;
    [Tooltip("Chance of a second rush straight after the first, below half health.")]
    [Range(0f, 1f)] [SerializeField] private float doubleRushChance = 0.35f;

    [Header("When she is below half health")]
    [SerializeField] private float enrageSpeedUp = 1.3f;
    [Tooltip("What she screams when she reaches half health.")]
    [SerializeField] private DialogueLine[] phaseTwoLines =
    {
        new DialogueLine(Speaker.LuciaGhoul, "You left me on the floor! And now you'll feel it too!")
    };

    [Header("After she falls")]
    [SerializeField] private DialogueLine[] defeatedLines =
    {
        new DialogueLine(Speaker.LuciaHuman, "I was always the one in pain. Why couldn't you ever see that? Why did it have to end like this?")
    };
    [SerializeField] private bool showChapterComplete = true;
    public UnityEvent onDefeated;

    private Health health;
    private LuciaAnimator anim;
    private SpriteRenderer sprite;
    private Collider2D body;
    private Transform player;
    private Collider2D playerBody;
    private Health playerHealth;
    private Chapter4HUD hud;
    private readonly List<GameObject> minions = new List<GameObject>();

    private bool fighting;
    private bool defeated;
    private float startY;
    private int facing = 1;
    private float nextSummon;
    private bool summonDue;
    private bool phaseTwoDone;
    private GameObject rushLine;
    private SpriteRenderer rushLineRenderer;
    private static Sprite whiteSprite;
    private int dropCounter;
    private int dropLucky;
    private bool Enraged => health.CurrentHealth * 2 <= health.MaxHealth;
    private float Speed => aggression * (Enraged ? enrageSpeedUp : 1f);
    private bool PlayerAlive => playerHealth != null && !playerHealth.IsDead;

    private void Awake()
    {
        health = GetComponent<Health>();
        sprite = GetComponent<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        anim = GetComponent<LuciaAnimator>();   // optional
        health.CustomDeath = true;

        if (autoSizeCollider && body is BoxCollider2D box)
        {
            box.size = colliderSize;
            box.offset = colliderOffset;
        }

        // Bullets can't touch her until the fight starts, even if she is standing there invisible.
        body.enabled = false;

        health.Damaged += OnDamaged;
        health.Died += OnDied;
    }

    private void OnDestroy()
    {
        if (health == null) return;
        health.Damaged -= OnDamaged;
        health.Died -= OnDied;
    }

    private void Start()
    {
        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) player = movement.transform;
    }

    // ---------- Starting ----------

    // Hook this to the fountain cutscene's "On Finished".
    public void BeginFight()
    {
        if (fighting || defeated) return;

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement == null) return;
        player = movement.transform;
        playerBody = movement.GetComponent<Collider2D>();
        playerHealth = movement.GetComponent<Health>();

        startY = transform.position.y;
        body.enabled = true;   // now she can be hit
        fighting = true;
        nextSummon = Time.time + 8f;

        hud = FindAnyObjectByType<Chapter4HUD>();

        // She turns: roar, shake, red flash, and the music gets darker.
        Chapter4Audio.Roar();
        Chapter4Audio.BossFight(true);
        CameraFollow.Shake(0.5f, 0.7f);
        if (hud != null) hud.FlashScreen(new Color(0.7f, 0.03f, 0.06f), 0.9f);
        Chapter4Atmosphere atmosphere = FindAnyObjectByType<Chapter4Atmosphere>();
        if (atmosphere != null) atmosphere.Intensify();

        if (hud != null)
        {
            hud.SetBoss(health);
            hud.ShowBossBar();
            hud.SetObjective("Defeat Lucia");
        }

        StartCoroutine(FightLoop());
    }

    // ---------- The fight ----------

    private IEnumerator FightLoop()
    {
        yield return Wait(0.6f);

        while (fighting && !defeated && PlayerAlive)
        {
            FacePlayer();

            // Summoning happens between attacks, never in the middle of one.
            if (summonDue && AliveMinions() < maxMinionsAlive)
            {
                summonDue = false;
                yield return Summon();
                if (defeated || !PlayerAlive) yield break;
                FacePlayer();
            }

            // Half health: she stops, screams, and the ghouls come for Tsareena.
            if (!phaseTwoDone && Enraged)
            {
                phaseTwoDone = true;
                yield return PhaseTwo();
                if (defeated || !PlayerAlive) yield break;
                FacePlayer();
            }

            float gap = Gap();

            if (gap <= meleeRange) yield return Melee();
            else
            {
                float roll = Random.value;
                if (gap > 4f && roll < 0.4f)
                {
                    yield return Rush();
                    // Below half health she sometimes turns around and charges again.
                    if (Enraged && !defeated && PlayerAlive && Random.value < doubleRushChance)
                    {
                        FacePlayer();
                        yield return Rush();
                    }
                }
                else if (roll < 0.7f) yield return Orbs();
                else yield return Approach(Random.Range(1f, 2f));
            }

            if (anim != null) anim.PlayIdle();
            yield return Wait(Random.Range(pauseBetweenAttacks.x, pauseBetweenAttacks.y) / Speed);
        }
    }

    private void Update()
    {
        // The red warning strip on the floor pulses while it is showing.
        if (rushLine != null && rushLine.activeSelf)
        {
            rushLineRenderer.color = new Color(1f, 0.1f, 0.1f, 0.3f + 0.2f * Mathf.Sin(Time.time * 20f));
        }

        // Before the fight she stands on the same ground as Tsareena (her pictures have feet at the bottom).
        if (!fighting && !defeated && player != null)
        {
            Vector3 p = transform.position;
            p.y = player.position.y;
            transform.position = p;
        }

        if (!fighting || defeated || !PlayerAlive) return;

        if (Time.time >= nextSummon)
        {
            nextSummon = Time.time + Random.Range(summonEvery.x, summonEvery.y) * (Enraged ? 0.7f : 1f);
            summonDue = true;
        }
    }

    // ---------- Attacks ----------

    private IEnumerator Approach(float seconds)
    {
        for (float t = 0f; t < seconds && !defeated && PlayerAlive; t += Time.deltaTime)
        {
            FacePlayer();
            if (Gap() <= meleeRange * 0.8f) yield break;
            if (anim != null) { anim.SpeedScale = Speed; anim.PlayWalk(); }
            MoveX(facing * walkSpeed * Speed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator Melee()
    {
        Warn();

        if (anim != null)
        {
            // The swipe animation is the wind-up. The hit lands on the claws-out frame.
            anim.SpeedScale = Speed;
            anim.PlaySwipe();
            while (!defeated && anim.Frame < anim.StrikeFrame && !anim.Finished) yield return null;
        }
        else
        {
            yield return Telegraph(meleeWindup / Speed);
        }
        if (defeated) yield break;

        // A zone in front of her. If Tsareena is still in it, she is hit.
        Bounds b = body.bounds;
        Vector3 center = b.center + Vector3.right * (facing * meleeRange * 0.5f);
        Bounds zone = new Bounds(center, new Vector3(b.size.x + meleeRange, b.size.y, 10f));
        if (PlayerAlive && playerBody.bounds.Intersects(zone)) playerHealth.TakeDamage(meleeDamage);

        if (anim != null) while (!defeated && !anim.Finished) yield return null;
        yield return Wait(0.3f);
    }

    private IEnumerator Rush()
    {
        FacePlayer();
        Warn();
        if (anim != null) anim.PoseSwipe(1);   // crouched, ready to pounce
        ShowRushLine();
        yield return Telegraph(rushWindup / Speed);
        HideRushLine();
        if (defeated) yield break;

        Chapter4Audio.Whoosh();
        CameraFollow.Shake(0.25f, 0.3f);
        if (anim != null) { anim.SpeedScale = Speed; anim.PlayRush(); }
        bool hit = false;
        float startX = transform.position.x;

        for (float t = 0f; t < rushMaxTime && !defeated && PlayerAlive; t += Time.deltaTime)
        {
            float before = transform.position.x;
            MoveX(facing * rushSpeed * Speed * Time.deltaTime);
            if (Mathf.Approximately(before, transform.position.x)) break;   // hit the end of the hallway

            // Only her lower body hurts, so jumping over her works.
            Bounds b = body.bounds;
            Bounds low = new Bounds(
                new Vector3(b.center.x, b.min.y + rushHitHeight * 0.5f, 0f),
                new Vector3(b.size.x, rushHitHeight, 10f));
            if (!hit && playerBody.bounds.Intersects(low))
            {
                hit = true;
                playerHealth.TakeDamage(rushDamage);
            }

            // Stop once she has run well past Tsareena.
            float passed = (player.position.x - transform.position.x) * facing;
            if (passed < -4f) break;
            yield return null;
        }

        // Out of breath: this is the moment to shoot her.
        if (anim != null) anim.PoseSwipe(6);   // hunched over
        yield return Wait(rushRecovery / Speed);
    }

    private IEnumerator Orbs()
    {
        Warn();
        if (anim != null) anim.PoseSwipe(2);   // arm raised
        yield return Telegraph(orbWindup / Speed);

        int orbCount = orbsPerVolley + (Enraged ? extraOrbsWhenEnraged : 0);
        for (int i = 0; i < orbCount && !defeated && PlayerAlive; i++)
        {
            FacePlayer();
            if (anim != null) anim.PoseSwipe(4);   // claws out as the orb leaves
            Vector3 from = new Vector3(
                transform.position.x + facing * body.bounds.extents.x,
                playerBody.bounds.center.y,
                0f);
            LuciaProjectile.Spawn(from, facing, orbSpeed, orbDamage);
            yield return Wait(0.15f);
            if (anim != null) anim.PoseSwipe(2);
            yield return Wait(Mathf.Max(0.05f, orbInterval / Speed - 0.15f));
        }
    }

    // ---------- Half health ----------

    private IEnumerator PhaseTwo()
    {
        if (anim != null) anim.PoseSwipe(2);   // arm raised
        HitPopups.SpawnSparks(transform.position + Vector3.up * 3f, new Color(0.8f, 0.05f, 0.1f), 24);
        if (hud != null) hud.FlashScreen(new Color(0.8f, 0.05f, 0.08f), 0.9f);
        Chapter4Audio.Roar();
        CameraFollow.Shake(0.6f, 0.8f);

        for (float t = 0f; t < 1.2f && !defeated; t += Time.deltaTime)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 25f);
            Tint(Color.Lerp(Color.white, new Color(1f, 0.25f, 0.25f), pulse));
            yield return null;
        }
        if (!defeated) Tint(Color.white);

        if (DialogueUI.Instance != null && phaseTwoLines != null && phaseTwoLines.Length > 0)
        {
            yield return DialogueUI.Instance.Play(phaseTwoLines);
        }

        summonDue = true;   // and she turns the ghouls on Tsareena straight away
        if (anim != null) anim.PlayIdle();
    }

    // ---------- Rush warning ----------

    // A red strip on the floor showing how far she will charge.
    private void ShowRushLine()
    {
        if (rushLine == null)
        {
            if (whiteSprite == null)
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                for (int i = 0; i < 16; i++) tex.SetPixel(i % 4, i / 4, Color.white);
                tex.Apply();
                whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            rushLine = new GameObject("RushWarning");
            rushLineRenderer = rushLine.AddComponent<SpriteRenderer>();
            rushLineRenderer.sprite = whiteSprite;
            rushLineRenderer.sortingOrder = 1;
        }

        float x = transform.position.x;
        float room = facing > 0 ? levelRight - x : x - levelLeft;
        float length = Mathf.Max(0.5f, Mathf.Min(rushSpeed * Speed * rushMaxTime, room));

        rushLine.transform.position = new Vector3(x + facing * length * 0.5f, body.bounds.min.y + 0.2f, 0f);
        rushLine.transform.localScale = new Vector3(length, 0.35f, 1f);
        rushLine.SetActive(true);
    }

    private void HideRushLine()
    {
        if (rushLine != null) rushLine.SetActive(false);
    }

    private int AliveMinions()
    {
        int count = 0;
        foreach (GameObject m in minions)
        {
            if (m != null && (!m.TryGetComponent(out Health h) || !h.IsDead)) count++;
        }
        return count;
    }

    // She stops, raises her arm, and the ghouls rise in groups while she does.
    private IEnumerator Summon()
    {
        if (minionPrefabs == null || minionPrefabs.Length == 0) yield break;

        Warn();
        if (anim != null) anim.PoseSwipe(2);   // arm raised

        float groupGap = summonPause / (groupsPerSummon + 1);
        float elapsed = 0f;
        int group = 0;

        while (elapsed < summonPause && !defeated && PlayerAlive)
        {
            // Dark red glow while she calls them.
            float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 14f);
            Tint(Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), pulse));

            if (group < groupsPerSummon && elapsed >= groupGap * (group + 1))
            {
                SpawnGroup(group);
                group++;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        // In case the pause was shorter than the groups needed.
        while (group < groupsPerSummon && !defeated) SpawnGroup(group++);

        if (!defeated) Tint(Color.white);
        if (anim != null) anim.PlayIdle();
    }

    private void SpawnGroup(int group)
    {
        // Groups appear alternately on her left and right, further out each time.
        minions.RemoveAll(m => m == null);
        float side = group % 2 == 0 ? -1f : 1f;
        float centre = transform.position.x + side * (3.5f + group * 1.6f);

        for (int i = 0; i < minionsPerGroup && AliveMinions() < maxMinionsAlive; i++)
        {
            float x = Mathf.Clamp(centre + (i - (minionsPerGroup - 1) * 0.5f) * 1.1f, levelLeft, levelRight);
            GameObject prefab = minionPrefabs[Random.Range(0, minionPrefabs.Length)];
            Vector3 at = new Vector3(x, player.position.y + 0.2f, 0f);
            GameObject minion = Instantiate(prefab, at, Quaternion.identity);
            minions.Add(minion);

            // One in every four drops a health kit (in a random spot of each four).
            if (healDropEvery > 0)
            {
                if (dropCounter % healDropEvery == 0) dropLucky = Random.Range(0, healDropEvery);
                if (dropCounter % healDropEvery == dropLucky) minion.AddComponent<HealDrop>();
                dropCounter++;
            }
            HitPopups.SpawnSparks(at + Vector3.up * 0.3f, new Color(0.6f, 0.05f, 0.1f), 8);
        }
    }

    // ---------- Taking damage and dying ----------

    private void OnDamaged(int amount)
    {
        if (!defeated) StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        Tint(new Color(1f, 0.45f, 0.45f));
        yield return new WaitForSeconds(0.08f);
        if (!defeated) Tint(Color.white);
    }

    private void OnDied()
    {
        if (defeated) return;
        defeated = true;
        fighting = false;
        StopAllCoroutines();
        HideRushLine();

        // The ending runs on its own object, because fading her out can switch this one off.
        new GameObject("LuciaDefeat").AddComponent<Runner>().StartCoroutine(DefeatSequence());
    }

    private class Runner : MonoBehaviour { }

    private IEnumerator DefeatSequence()
    {
        // Every ghoul she turned collapses with her.
        foreach (GameObject m in minions)
        {
            if (m == null) continue;
            if (m.TryGetComponent(out HealDrop drop)) drop.cancelled = true;   // no kits when she falls
            if (m.TryGetComponent(out Health h)) h.TakeDamage(999);
        }

        Chapter4Audio.BossFight(false);
        CameraFollow.Shake(0.5f, 0.6f);

        // Stagger and fade.
        if (anim != null) anim.PoseSwipe(6);   // hunched over
        Tint(new Color(1f, 0.4f, 0.4f));
        HitPopups.SpawnSparks(transform.position + Vector3.up * 2.5f, new Color(0.75f, 0.25f, 0.95f), 20);
        yield return new WaitForSeconds(1f);

        Vector3 here = transform.position;
        if (TryGetComponent(out ActorFade fade)) fade.FadeOut();
        else sprite.enabled = false;
        body.enabled = false;

        // She turns back human.
        if (humanForm != null)
        {
            Vector3 p = humanForm.transform.position;
            humanForm.transform.position = new Vector3(here.x, p.y, p.z);
            humanForm.FadeIn();
        }
        yield return new WaitForSeconds(1.2f);

        if (DialogueUI.Instance != null && defeatedLines != null && defeatedLines.Length > 0)
        {
            yield return DialogueUI.Instance.Play(defeatedLines);
        }

        if (hud != null)
        {
            hud.HideBossBar();
            hud.SetObjective("");
        }

        onDefeated.Invoke();
        if (showChapterComplete && ChapterCompleteScreen.Instance != null) ChapterCompleteScreen.Instance.Show();
    }

    // ---------- Helpers ----------

    // Horizontal space between her body and Tsareena's.
    private float Gap()
    {
        float centres = Mathf.Abs(player.position.x - transform.position.x);
        return Mathf.Max(0f, centres - body.bounds.extents.x - playerBody.bounds.extents.x);
    }

    private void FacePlayer()
    {
        float dx = player.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.3f) return;
        facing = dx > 0f ? 1 : -1;
        sprite.flipX = artFacesRight ? facing < 0 : facing > 0;
    }

    private void MoveX(float dx)
    {
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x + dx, levelLeft, levelRight);
        p.y = startY;
        transform.position = p;
    }

    private void Warn()
    {
        HitPopups.ShowText(new Vector3(transform.position.x, body.bounds.max.y + 0.4f, 0f), "!", new Color(1f, 0.25f, 0.25f), 1.6f);
    }

    // She glows red while winding up.
    private IEnumerator Telegraph(float seconds)
    {
        for (float t = 0f; t < seconds && !defeated; t += Time.deltaTime)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 30f);
            Tint(Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), pulse));
            yield return null;
        }
        if (!defeated) Tint(Color.white);
    }

    private static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
    }

    // Changes the colour but keeps ActorFade's transparency.
    private void Tint(Color c)
    {
        c.a = sprite.color.a;
        sprite.color = c;
    }
}
