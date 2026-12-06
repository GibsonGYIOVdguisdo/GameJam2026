using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns BatAI prefabs every spawnInterval seconds.
/// </summary>
public class BatSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private BatAI batPrefab;
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private int batsPerSpawn = 1;
    [SerializeField] private float spawnSpread = 0.5f;
    [SerializeField] private bool spawnOnStart = true;
    [Tooltip("Maximum alive bats from this spawner at once (0 = unlimited).")]
    [SerializeField] private int maxAliveBats = 0;
    [SerializeField] private Vector2 spawnOffset = Vector2.zero;

    private readonly List<BatAI> spawnedBats = new List<BatAI>();
    private float nextSpawnTime;

    private void Start()
    {
        if (spawnOnStart)
        {
            TrySpawnBat();
        }
        nextSpawnTime = Time.time + Mathf.Max(0.1f, spawnInterval);
    }

    private void Update()
    {
        if (batPrefab == null) return;

        if (Time.time >= nextSpawnTime)
        {
            nextSpawnTime = Time.time + Mathf.Max(0.1f, spawnInterval);
            TrySpawnBat();
        }
    }

    private void TrySpawnBat()
    {
        if (batPrefab == null) return;

        bool spawnedAny = false;
        int count = Mathf.Max(1, batsPerSpawn);
        for (int n = 0; n < count; n++)
        {
            if (maxAliveBats > 0)
            {
                for (int i = spawnedBats.Count - 1; i >= 0; i--)
                {
                    if (spawnedBats[i] == null)
                        spawnedBats.RemoveAt(i);
                }

                if (spawnedBats.Count >= maxAliveBats) break;
            }

            Vector2 jitter = count > 1 && spawnSpread > 0f
                ? Random.insideUnitCircle * spawnSpread
                : Vector2.zero;
            Vector3 pos = transform.position + (Vector3)(spawnOffset + jitter);
            BatAI spawned = Instantiate(batPrefab, pos, Quaternion.identity);
            spawnedAny = true;
            if (maxAliveBats > 0)
            {
                spawnedBats.Add(spawned);
            }
        }

        if (spawnedAny)
        {
            SoundManager.PlayAt(SfxId.BatFlap, transform.position + (Vector3)spawnOffset, 0.55f, 0.9f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.75f, 0.25f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position + (Vector3)spawnOffset, 0.5f);
    }
}
