using UnityEngine;

/// <summary>
/// Spawns a continuous rain of cheeto prefabs above the camera view.
/// </summary>
public class CheetoRain : MonoBehaviour
{
    [SerializeField] private GameObject cheetoPrefab;
    [SerializeField] private float spawnInterval = 0.45f;
    [SerializeField] private float spawnWidthPadding = 4f;
    [SerializeField] private float spawnHeightAboveCamera = 2f;
    [SerializeField] private float minScaleMultiplier = 0.8f;
    [SerializeField] private float maxScaleMultiplier = 1.25f;
    [SerializeField] private float cheetoLifetime = 20f;

    private float nextSpawnTime;
    private float nextSplatSfxTime;

    private void Update()
    {
        if (cheetoPrefab == null) return;

        if (Time.time >= nextSpawnTime)
        {
            nextSpawnTime = Time.time + Mathf.Max(0.02f, spawnInterval);
            SpawnCheeto();
        }
    }

    private void SpawnCheeto()
    {
        Camera cam = Camera.main;
        float centerX = transform.position.x;
        float topY = transform.position.y + 8f;
        float halfWidth = 10f;

        if (cam != null && cam.orthographic)
        {
            float camHeight = cam.orthographicSize * 2f;
            float camWidth = camHeight * cam.aspect;
            centerX = cam.transform.position.x;
            topY = cam.transform.position.y + cam.orthographicSize + spawnHeightAboveCamera;
            halfWidth = camWidth * 0.5f + spawnWidthPadding;
        }
        else
        {
            halfWidth += spawnWidthPadding;
        }

        Vector3 spawnPos = new Vector3(
            Random.Range(centerX - halfWidth, centerX + halfWidth),
            topY,
            0f
        );

        Quaternion rot = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        GameObject cheeto = Instantiate(cheetoPrefab, spawnPos, rot);

        float scaleMult = Random.Range(minScaleMultiplier, maxScaleMultiplier);
        cheeto.transform.localScale *= scaleMult;

        Rigidbody2D rb = cheeto.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-3.5f, -2.2f));
            rb.angularVelocity = Random.Range(-120f, 120f);
        }

        if (cheetoLifetime > 0f)
        {
            Destroy(cheeto, cheetoLifetime);
        }

        if (Time.time >= nextSplatSfxTime)
        {
            nextSplatSfxTime = Time.time + Random.Range(0.85f, 1.45f);
            SoundManager.PlayAt(SfxId.CheetoSplat, spawnPos, 0.35f, Random.Range(0.85f, 1.15f), 0.35f);
        }
    }
}
