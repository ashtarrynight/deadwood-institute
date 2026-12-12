using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Put this on ONE empty GameObject called "HUD". It also adds the Game Over screen,
// the Chapter Complete screen and the atmosphere, and builds all the UI in code:
//   top-left: Tsareena's health bar and the main objective,
//   top-centre: Lucia's health bar (only during the boss fight),
//   whole screen: red flash when she is hit and a pulsing red border at low health.
[RequireComponent(typeof(GameOverScreen))]
[RequireComponent(typeof(ChapterCompleteScreen))]
[RequireComponent(typeof(Chapter4Atmosphere))]
public class Chapter4HUD : MonoBehaviour
{
    [Header("Leave empty to find them automatically")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private MinionSpawner spawner;

    [Header("Memory flash")]
    [Tooltip("When someone says a line containing one of these, the screen flashes white and sepia.")]
    [SerializeField] private string[] memoryPhrases = { "I remember every second" };

    [Header("Fill in when Lucia exists")]
    [SerializeField] private Health bossHealth;
    [SerializeField] private string bossName = "LUCIA";

    private static readonly Color PanelColor = new Color(0.06f, 0.06f, 0.09f, 0.78f);
    private static readonly Color PanelOutline = new Color(0.55f, 0.14f, 0.16f, 0.65f);

    private Text hpText;
    private RectTransform hpFill;
    private Text objectiveText;
    private GameObject bossPanel;
    private Text bossNameText;
    private RectTransform bossFill;
    private Image flash;
    private Text kitCount;
    private HealKitBag bag;
    private Image screenFlash;
    private Coroutine flashRoutine;

    private float flashTimer;
    private float shownPlayer = 1f;
    private float shownBoss = 1f;
    private string objectiveOverride;
    private bool bossBarVisible;

    private void Awake()
    {
        // The chapter banner and its opening dialogue start with the HUD, nothing to add by hand.
        if (GetComponent<ChapterBanner>() == null) gameObject.AddComponent<ChapterBanner>();
        if (FindAnyObjectByType<Chapter4Audio>() == null) gameObject.AddComponent<Chapter4Audio>();

        Canvas canvas = UIBuilder.CreateCanvas("HUDCanvas", 90);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;

        // Screen flash goes first so it sits behind the panels.
        flash = UIBuilder.CreateImage("DamageFlash", root, new Color(0f, 0f, 0f, 0f));
        UIBuilder.Stretch(flash.rectTransform, Vector2.zero, Vector2.zero);

        // A second overlay for memory and boss flashes.
        screenFlash = UIBuilder.CreateImage("ScreenFlash", root, new Color(1f, 1f, 1f, 0f));
        UIBuilder.Stretch(screenFlash.rectTransform, Vector2.zero, Vector2.zero);
        screenFlash.raycastTarget = false;

        // Player status panel
        Image status = Panel("PlayerStatusPanel", root, new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(440f, 100f));
        hpText = UIBuilder.CreateText("HPText", status.transform, 30, TextAnchor.MiddleLeft, Color.white);
        hpText.fontStyle = FontStyle.Bold;
        Anchored(hpText.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(400f, 44f));
        hpFill = Bar(status.transform, new Vector2(18f, 16f), new Vector2(404f, 26f), new Color(0.85f, 0.18f, 0.22f));

        // Objective panel
        Image objective = Panel("ObjectivePanel", root, new Vector2(0f, 1f), new Vector2(20f, -130f), new Vector2(440f, 104f));
        Text header = UIBuilder.CreateText("Header", objective.transform, 22, TextAnchor.MiddleLeft, new Color(0.95f, 0.3f, 0.3f));
        header.text = "MAIN OBJECTIVE";
        header.fontStyle = FontStyle.Bold;
        Anchored(header.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(400f, 32f));
        objectiveText = UIBuilder.CreateText("ObjectiveText", objective.transform, 28, TextAnchor.UpperLeft, Color.white);
        Anchored(objectiveText.rectTransform, new Vector2(0f, 1f), new Vector2(18f, -42f), new Vector2(404f, 56f));

        // Boss panel (top centre, hidden until the fight)
        Image boss = Panel("BossHPPanel", root, new Vector2(0.5f, 1f), new Vector2(-320f, -20f), new Vector2(640f, 90f));
        bossPanel = boss.gameObject;
        bossNameText = UIBuilder.CreateText("BossName", boss.transform, 30, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.4f));
        bossNameText.fontStyle = FontStyle.Bold;
        Anchored(bossNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -6f), new Vector2(640f, 40f));
        bossFill = Bar(boss.transform, new Vector2(20f, 14f), new Vector2(600f, 24f), new Color(0.7f, 0.15f, 0.8f));
        bossPanel.SetActive(false);

        // Health kit counter, top right: [cross] 2  [H] HEAL
        Image kitPanel = UIBuilder.CreateImage("KitPanel", root, PanelColor);
        RectTransform kp = kitPanel.rectTransform;
        kp.anchorMin = kp.anchorMax = kp.pivot = new Vector2(1f, 1f);
        kp.anchoredPosition = new Vector2(-20f, -20f);
        kp.sizeDelta = new Vector2(190f, 100f);
        Outline kitOutline = kitPanel.gameObject.AddComponent<Outline>();
        kitOutline.effectColor = PanelOutline;
        kitOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Image icon = UIBuilder.CreateImage("KitIcon", kitPanel.transform, Color.white);
        icon.sprite = HealKit.CrossSprite;
        icon.preserveAspect = true;
        Anchored(icon.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(60f, 60f));

        kitCount = UIBuilder.CreateText("KitCount", kitPanel.transform, 44, TextAnchor.MiddleLeft, new Color(0.35f, 1f, 0.55f));
        kitCount.fontStyle = FontStyle.Bold;
        Anchored(kitCount.rectTransform, new Vector2(0f, 1f), new Vector2(90f, -14f), new Vector2(90f, 64f));

        Text kitHint = UIBuilder.CreateText("KitHint", kitPanel.transform, 22, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.4f));
        kitHint.text = "[H] HEAL";
        Anchored(kitHint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -72f), new Vector2(190f, 26f));

        // Controls hint, bottom right.
        Image controls = UIBuilder.CreateImage("ControlsHintPanel", root, PanelColor);
        RectTransform cr = controls.rectTransform;
        cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(1f, 0f);
        cr.anchoredPosition = new Vector2(-20f, 20f);
        cr.sizeDelta = new Vector2(620f, 84f);
        Outline controlsOutline = controls.gameObject.AddComponent<Outline>();
        controlsOutline.effectColor = PanelOutline;
        controlsOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Text controlsText = UIBuilder.CreateText("ControlsText", controls.transform, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
        controlsText.text = "[A / D] Move    [Space] Jump    [J] Shoot\n[H] Heal    [Space] Next line";
        UIBuilder.Stretch(controlsText.rectTransform, new Vector2(10f, 6f), new Vector2(-10f, -6f));
    }

    private void Start()
    {
        if (playerHealth == null)
        {
            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) playerHealth = movement.GetComponent<Health>();
        }
        if (spawner == null) spawner = FindAnyObjectByType<MinionSpawner>();

        if (playerHealth != null)
        {
            playerHealth.Damaged += OnPlayerDamaged;
            bag = playerHealth.GetComponent<HealKitBag>();
            if (bag == null) bag = playerHealth.gameObject.AddComponent<HealKitBag>();
        }
        if (bossHealth != null) ShowBossBar();

        if (DialogueUI.Instance != null) DialogueUI.Instance.LineShown += OnLineShown;

        if (FindAnyObjectByType<FountainAmbience>() == null)
        {
            new GameObject("FountainAmbience").AddComponent<FountainAmbience>();
        }
    }

    private void OnDestroy()
    {
        if (DialogueUI.Instance != null) DialogueUI.Instance.LineShown -= OnLineShown;
        if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
    }

    private void OnPlayerDamaged(int amount)
    {
        flashTimer = 0.28f;
    }

    private void OnLineShown(DialogueLine line)
    {
        if (line.text == null) return;
        foreach (string phrase in memoryPhrases)
        {
            if (!string.IsNullOrEmpty(phrase) && line.text.Contains(phrase))
            {
                MemoryFlash();
                return;
            }
        }
    }

    // White flash that fades through sepia, like a memory coming back.
    public void MemoryFlash()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(MemoryFlashRoutine());
    }

    // A quick coloured flash, e.g. red when Lucia reaches half health.
    public void FlashScreen(Color color, float seconds)
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(SimpleFlashRoutine(color, seconds));
    }

    private IEnumerator MemoryFlashRoutine()
    {
        Color sepia = new Color(0.62f, 0.46f, 0.3f);
        for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
        {
            float k = t / 1.1f;
            float alpha = k < 0.1f ? k / 0.1f * 0.9f : 0.9f * Mathf.Pow(1f - (k - 0.1f) / 0.9f, 2f);
            Color c = Color.Lerp(Color.white, sepia, Mathf.Clamp01(k * 2.5f));
            screenFlash.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }
        screenFlash.color = new Color(1f, 1f, 1f, 0f);
    }

    private IEnumerator SimpleFlashRoutine(Color color, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / seconds;
            screenFlash.color = new Color(color.r, color.g, color.b, 0.7f * k * k);
            yield return null;
        }
        screenFlash.color = new Color(1f, 1f, 1f, 0f);
    }

    // ---------- Things you can call from UnityEvents ----------

    // Replaces the automatic objective, e.g. SetObjective("Defeat Lucia").
    public void SetObjective(string text) { objectiveOverride = text; }

    // Tells the bar whose health to show. LuciaBoss calls this for you.
    public void SetBoss(Health boss)
    {
        bossHealth = boss;
        shownBoss = 1f;
    }

    public void ShowBossBar()
    {
        bossBarVisible = true;
        bossNameText.text = bossName;
        bossPanel.SetActive(true);
    }

    public void HideBossBar()
    {
        bossBarVisible = false;
        bossPanel.SetActive(false);
    }

    // ---------- Updating ----------

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (playerHealth != null)
        {
            float target = playerHealth.MaxHealth > 0 ? (float)playerHealth.CurrentHealth / playerHealth.MaxHealth : 0f;
            shownPlayer = Mathf.MoveTowards(shownPlayer, target, dt * 2f);
            SetFill(hpFill, shownPlayer);
            hpText.text = "HP " + playerHealth.CurrentHealth + " / " + playerHealth.MaxHealth;
        }

        if (bossBarVisible && bossHealth != null)
        {
            float target = bossHealth.MaxHealth > 0 ? (float)bossHealth.CurrentHealth / bossHealth.MaxHealth : 0f;
            shownBoss = Mathf.MoveTowards(shownBoss, target, dt * 2f);
            SetFill(bossFill, shownBoss);
        }

        Chapter4Audio.SetHeartbeat(playerHealth != null && playerHealth.CurrentHealth > 0 && playerHealth.CurrentHealth <= 3);
        if (bag != null) kitCount.text = bag.Count.ToString();
        objectiveText.text = ObjectiveLine();
        UpdateFlash(dt);
    }

    private string ObjectiveLine()
    {
        if (!string.IsNullOrEmpty(objectiveOverride)) return objectiveOverride;
        if (spawner == null) return "Clear the area";
        if (spawner.EnemiesLeft > 0) return "Clear the area\nEnemies left: " + spawner.EnemiesLeft;
        return "Head to the water fountain";
    }

    private void UpdateFlash(float dt)
    {
        if (flashTimer > 0f)
        {
            flashTimer = Mathf.Max(0f, flashTimer - dt);
            flash.color = new Color(0.85f, 0.08f, 0.1f, 0.42f * (flashTimer / 0.28f));
        }
        else if (playerHealth != null && playerHealth.CurrentHealth > 0 && playerHealth.CurrentHealth <= 3)
        {
            // Low health: slow red heartbeat.
            float pulse = 0.12f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f);
            flash.color = new Color(0.75f, 0.05f, 0.08f, pulse);
        }
        else
        {
            flash.color = new Color(0f, 0f, 0f, 0f);
        }
    }

    // ---------- Building pieces ----------

    private static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image img = UIBuilder.CreateImage(name, parent, PanelColor);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Outline outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = PanelOutline;
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        return img;
    }

    // Positions something from the top-left corner of its parent.
    private static void Anchored(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    // A dark track with a coloured fill that shrinks from the right.
    private static RectTransform Bar(Transform parent, Vector2 bottomLeft, Vector2 size, Color color)
    {
        Image track = UIBuilder.CreateImage("BarTrack", parent, new Color(0.15f, 0.15f, 0.2f, 0.95f));
        RectTransform trackRt = track.rectTransform;
        trackRt.anchorMin = trackRt.anchorMax = Vector2.zero;
        trackRt.pivot = Vector2.zero;
        trackRt.anchoredPosition = bottomLeft;
        trackRt.sizeDelta = size;

        Image fill = UIBuilder.CreateImage("BarFill", track.transform, color);
        UIBuilder.Stretch(fill.rectTransform, Vector2.zero, Vector2.zero);
        return fill.rectTransform;
    }

    private static void SetFill(RectTransform fill, float amount)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
    }
}
