using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically spawns dodging-oriented horizontal asteroids between y = 0 and y = 200 in map10.
/// </summary>
public class AsteroidFieldSpawner : MonoBehaviour
{
    [Header("Field Bounds")]
    [SerializeField] private float minY = 0f;
    [SerializeField] private float maxY = 200f;
    [SerializeField] private float bandSpacing = 4.2f;
    [SerializeField] private float bandYJitter = 1.2f;
    [SerializeField] private float horizontalHalfSpan = 22f;

    [Header("Asteroid Variation")]
    [SerializeField] private float minSpeed = 4.5f;
    [SerializeField] private float maxSpeed = 10.5f;
    [SerializeField] private float minScale = 0.7f;
    [SerializeField] private float maxScale = 1.85f;
    [SerializeField] private int damage = 999;

    private readonly List<AsteroidInstance> asteroids = new List<AsteroidInstance>();
    private static Sprite[] cachedAsteroidSprites;
    private static bool hookRegistered;
    private Transform playerTransform;
    private Material cachedSpriteMaterial;
    private GameObject asteroidPrefab;
    private float nextWhooshTime;

    private struct AsteroidInstance
    {
        public Transform transform;
        public float dir;
        public float speed;
        public float spin;
        public float baseY;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterHook()
    {
        if (hookRegistered) return;
        hookRegistered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInActiveScene()
    {
        EnsureSpawnerForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureSpawnerForScene(scene);
    }

    private static void EnsureSpawnerForScene(Scene scene)
    {
        if (!scene.name.Equals("map10", System.StringComparison.OrdinalIgnoreCase)) return;

        if (FindFirstObjectByType<AsteroidFieldSpawner>() == null)
        {
            GameObject spawnerObj = new GameObject("AsteroidFieldSpawner");
            spawnerObj.AddComponent<AsteroidFieldSpawner>();
        }
    }

    private void Start()
    {
        asteroidPrefab = Resources.Load<GameObject>("asteroid");
        EnsureSprites();
        FindPlayer();
        ResolveSpriteMaterial();
        float centerX = GetCorridorCenterX();

        // Stratified bands from minY to maxY so the player always has dodgeable gaps
        for (float y = minY; y <= maxY; y += Mathf.Max(1.5f, bandSpacing))
        {
            float clampedY = Mathf.Clamp(y + Random.Range(-bandYJitter, bandYJitter), minY, maxY);
            SpawnAsteroid(centerX, clampedY);
        }

        nextWhooshTime = Time.time + 0.8f;
        SoundManager.Play(SfxId.AsteroidWhoosh, 0.45f);
    }

    private void Update()
    {
        float centerX = GetCorridorCenterX();
        float leftBound = centerX - horizontalHalfSpan;
        float rightBound = centerX + horizontalHalfSpan;
        float dt = Time.deltaTime;
        Vector3? closestNearPlayer = null;
        float closestDistSq = 64f; // 8 units radius

        for (int i = 0; i < asteroids.Count; i++)
        {
            AsteroidInstance a = asteroids[i];
            if (a.transform == null) continue;

            Vector3 pos = a.transform.position;
            pos.x += a.dir * a.speed * dt;

            if (a.dir > 0f && pos.x > rightBound)
            {
                pos.x = leftBound;
                pos.y = Mathf.Clamp(a.baseY + Random.Range(-bandYJitter, bandYJitter), minY, maxY);
            }
            else if (a.dir < 0f && pos.x < leftBound)
            {
                pos.x = rightBound;
                pos.y = Mathf.Clamp(a.baseY + Random.Range(-bandYJitter, bandYJitter), minY, maxY);
            }

            a.transform.position = pos;
            a.transform.Rotate(0f, 0f, a.spin * dt);

            if (playerTransform != null)
            {
                float dSq = ((Vector2)(pos - playerTransform.position)).sqrMagnitude;
                if (dSq < closestDistSq)
                {
                    closestDistSq = dSq;
                    closestNearPlayer = pos;
                }
            }
        }

        if (closestNearPlayer.HasValue && Time.time >= nextWhooshTime)
        {
            nextWhooshTime = Time.time + Random.Range(1.2f, 2.2f);
            SoundManager.PlayAt(SfxId.AsteroidWhoosh, closestNearPlayer.Value, 0.55f, Random.Range(0.85f, 1.15f));
        }
    }

    private void SpawnAsteroid(float centerX, float y)
    {
        float x = Random.Range(centerX - horizontalHalfSpan, centerX + horizontalHalfSpan);
        float scale = Random.Range(minScale, maxScale);

        GameObject obj;
        if (asteroidPrefab != null)
        {
            obj = Instantiate(asteroidPrefab, new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), transform);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            DamageOnTouch existingDmg = obj.GetComponent<DamageOnTouch>();
            if (existingDmg != null)
            {
                existingDmg.damage = damage;
                existingDmg.playerOnly = true;
            }
        }
        else
        {
            obj = new GameObject("Asteroid");
            obj.transform.SetParent(transform, false);
            obj.transform.position = new Vector3(x, y, 0f);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            obj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = cachedAsteroidSprites[Random.Range(0, cachedAsteroidSprites.Length)];
            if (cachedSpriteMaterial != null)
                sr.sharedMaterial = cachedSpriteMaterial;
            sr.sortingOrder = 10;

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            DamageOnTouch dmg = obj.AddComponent<DamageOnTouch>();
            dmg.damage = damage;
            dmg.playerOnly = true;
        }

        if (obj.GetComponent<AsteroidImpactSfx>() == null)
        {
            obj.AddComponent<AsteroidImpactSfx>();
        }

        asteroids.Add(new AsteroidInstance
        {
            transform = obj.transform,
            dir = Random.value > 0.5f ? 1f : -1f,
            speed = Random.Range(minSpeed, maxSpeed),
            spin = Random.Range(-110f, 110f),
            baseY = y
        });
    }

    private float GetCorridorCenterX()
    {
        if (playerTransform != null) return playerTransform.position.x;
        Camera cam = Camera.main;
        if (cam != null) return cam.transform.position.x;
        return 0f;
    }

    private void FindPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    private void ResolveSpriteMaterial()
    {
        if (playerTransform != null)
        {
            SpriteRenderer playerSr = playerTransform.GetComponentInChildren<SpriteRenderer>();
            if (playerSr != null && playerSr.sharedMaterial != null)
            {
                cachedSpriteMaterial = playerSr.sharedMaterial;
                return;
            }
        }

        Shader urp2d = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (urp2d == null) urp2d = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (urp2d != null)
            cachedSpriteMaterial = new Material(urp2d);
    }

    private static void EnsureSprites()
    {
        if (cachedAsteroidSprites != null) return;

        cachedAsteroidSprites = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            cachedAsteroidSprites[i] = CreateAsteroidSprite(16, 100 + i * 37);
        }
    }

    private static Sprite CreateAsteroidSprite(int size, int seed)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color dark = new Color(0.28f, 0.26f, 0.28f, 1f);
        Color mid = new Color(0.48f, 0.45f, 0.46f, 1f);
        Color light = new Color(0.66f, 0.62f, 0.60f, 1f);

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float baseR = size * 0.4f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float angle = Mathf.Atan2(p.y, p.x);
                float wobble = Mathf.Sin(angle * 3f + seed) * 0.9f + Mathf.Cos(angle * 5f - seed * 0.5f) * 0.6f;
                float r = baseR + wobble;
                float d = p.magnitude;

                if (d <= r)
                {
                    if (d > r - 1.1f)
                        tex.SetPixel(x, y, dark);
                    else if (p.y > 1.2f && p.x < 1.5f)
                        tex.SetPixel(x, y, light);
                    else
                        tex.SetPixel(x, y, mid);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }

    private sealed class AsteroidImpactSfx : MonoBehaviour
    {
        private static float nextExplosionTime;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            if (Time.time >= nextExplosionTime)
            {
                nextExplosionTime = Time.time + 0.35f;
                SoundManager.PlayAt(SfxId.Explosion, transform.position, 0.85f);
            }
        }
    }
}
