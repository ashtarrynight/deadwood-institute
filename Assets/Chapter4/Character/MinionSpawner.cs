using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Put on an empty GameObject. Spawns a fixed group of minions just off screen, one at a time.
// Fires an event when every minion has been defeated.
public class MinionSpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] minionPrefabs;   // girl, boy, and so on
    [SerializeField] private Transform player;

    [Header("How many")]
    [SerializeField] private int totalToSpawn = 15;
    [SerializeField] private int maxAliveAtOnce = 3;

    [Header("When")]
    [SerializeField] private float minDelay = 2f;
    [SerializeField] private float maxDelay = 5f;

    [Header("Where")]
    [SerializeField] private float spawnMargin = 1.5f;     // how far outside the screen they appear
    [SerializeField] private float levelLeft = -9.6f;      // left end of the hallway
    [SerializeField] private float levelRight = 28.8f;     // the fountain room gate: minions never spawn past it
    [SerializeField] private float rightSideChance = 0.7f; // most come from the front, some from behind

    [Header("When all are defeated")]
    public UnityEvent onAllDefeated;

    private readonly List<GameObject> alive = new List<GameObject>();
    private Camera cam;
    private int spawned;
    private int defeated;
    private bool stopped;

    // For the on-screen counter.
    public int TotalEnemies => totalToSpawn;
    public int EnemiesLeft => Mathf.Max(0, totalToSpawn - defeated);

    private void Start()
    {
        cam = Camera.main;
        StartCoroutine(SpawnLoop());
    }

    // Count a minion as defeated the moment it starts dying, not when its body disappears.
    private void Update()
    {
        defeated += alive.RemoveAll(IsGone);
    }

    // Call this when the fountain room is entered. No more minions appear after it.
    public void StopSpawning()
    {
        stopped = true;
    }

    private IEnumerator SpawnLoop()
    {
        while (spawned < totalToSpawn && !stopped)
        {
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));
            if (stopped) break;

            if (alive.Count >= maxAliveAtOnce) continue;

            if (TryGetSpawnX(out float x))
            {
                GameObject prefab = minionPrefabs[Random.Range(0, minionPrefabs.Length)];
                // The player's Y is at her feet, so minions land on the same floor.
                Vector3 position = new Vector3(x, player.position.y + 0.2f, 0f);
                alive.Add(Instantiate(prefab, position, Quaternion.identity));
                spawned++;
            }
        }

        // Wait until the last one is gone, but only if the whole group was spawned.
        if (spawned < totalToSpawn) yield break;

        while (alive.Count > 0) yield return null;

        onAllDefeated.Invoke();
    }

    private static bool IsGone(GameObject minion)
    {
        return minion == null || (minion.TryGetComponent(out Health health) && health.IsDead);
    }

    // Finds a spot just outside the camera, on either side of the screen.
    private bool TryGetSpawnX(out float x)
    {
        float reach = cam.orthographicSize * cam.aspect + spawnMargin;
        float side = Random.value < rightSideChance ? 1f : -1f;

        x = cam.transform.position.x + side * reach;
        if (x > levelLeft + 1f && x < levelRight - 1f) return true;

        // That side is out of bounds, so try the other side.
        x = cam.transform.position.x - side * reach;
        return x > levelLeft + 1f && x < levelRight - 1f;
    }
}