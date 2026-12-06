using System.Collections;
using System.Collections.Generic;
using SceneScript;
using UnityEngine;

/// <summary>
/// Explosive barrel that squishes and catches fire when hit by flames, then explodes
/// with a punchy launch blast (0 damage) that sends nearby entities shooting.
/// </summary>
public class ExplosiveBarrel : MonoBehaviour
{
    [Header("Fuse & Squish Animation")]
    [SerializeField] private float fuseDuration = 0.55f;
    [SerializeField] private float squishFrequency = 18f;

    [Header("Explosion Blast (No Damage)")]
    [SerializeField] private float explosionRadius = 6f;
    [SerializeField] private float launchSpeed = 22f;
    [SerializeField] private float upwardLift = 10f;
    [SerializeField] private bool verticalOnlyForPlayer = false;
    [SerializeField] private bool disablePlayerGravityOnExplode = false;
    [SerializeField] private float shakeDuration = 0.4f;
    [SerializeField] private float shakeMagnitude = 0.45f;

    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;
    private Color baseColor;
    private bool isIgnited;
    private int fuseLoopHandle;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;
    }

    private void OnDisable()
    {
        StopFuseLoop();
    }

    private void OnDestroy()
    {
        StopFuseLoop();
    }

    private void StopFuseLoop()
    {
        if (fuseLoopHandle <= 0) return;
        SoundManager.StopLoop(fuseLoopHandle);
        fuseLoopHandle = 0;
    }

    public void Ignite()
    {
        if (isIgnited) return;
        isIgnited = true;
        if (fuseLoopHandle <= 0)
            fuseLoopHandle = SoundManager.PlayLoop(SfxId.BarrelFuse, transform.position, spatialBlend: 0.75f);
        StartCoroutine(IgniteAndExplodeRoutine());
    }

    private IEnumerator IgniteAndExplodeRoutine()
    {
        float elapsed = 0f;
        float nextFlameTime = 0f;

        while (elapsed < fuseDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / fuseDuration);

            // Escalating squish & stretch animation
            float freq = squishFrequency * Mathf.Lerp(1f, 2.2f, p);
            float wave = Mathf.Sin(elapsed * freq);
            float stretch = Mathf.Lerp(0.22f, 0.42f, p) * wave;
            float swell = Mathf.Lerp(1f, 1.25f, p * p);
            transform.localScale = new Vector3(
                baseScale.x * swell * (1f + stretch),
                baseScale.y * swell * (1f - stretch * 0.85f),
                baseScale.z
            );

            // Flicker between base color and hot white-orange
            if (spriteRenderer != null)
            {
                bool hotFlash = Mathf.Sin(elapsed * 45f) > 0f;
                spriteRenderer.color = hotFlash
                    ? Color.Lerp(baseColor, new Color(1f, 0.92f, 0.5f, 1f), 0.75f)
                    : Color.Lerp(baseColor, new Color(1f, 0.35f, 0.05f, 1f), 0.85f);
            }

            // Spawn rising fire spheres on the barrel while burning
            if (elapsed >= nextFlameTime)
            {
                nextFlameTime = elapsed + 0.045f;
                SpawnBurstParticle(
                    transform.position + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.1f, 0.5f), 0f),
                    new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(2.5f, 4.8f)),
                    Random.Range(0.22f, 0.42f),
                    0.35f,
                    Random.value > 0.4f ? new Color(1f, 0.55f, 0.1f, 0.95f) : new Color(1f, 0.92f, 0.35f, 0.95f),
                    15
                );
            }

            yield return null;
        }

        Explode();
    }

    private void Explode()
    {
        StopFuseLoop();

        Collider2D selfCol = GetComponent<Collider2D>();
        Vector3 center = selfCol != null ? selfCol.bounds.center : transform.position;
        SoundManager.PlayAt(SfxId.Explosion, center);

        // Launch all nearby entities with Rigidbody2D (0 damage!)
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, explosionRadius);
        HashSet<Rigidbody2D> launchedBodies = new HashSet<Rigidbody2D>();

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.transform.IsChildOf(transform)) continue;

            // Chain-ignite nearby explosive barrels
            ExplosiveBarrel otherBarrel = hit.GetComponentInParent<ExplosiveBarrel>();
            if (otherBarrel != null && otherBarrel != this)
            {
                otherBarrel.Ignite();
            }

            Rigidbody2D targetRb = hit.attachedRigidbody;
            if (targetRb == null || targetRb.bodyType == RigidbodyType2D.Static || launchedBodies.Contains(targetRb))
                continue;

            launchedBodies.Add(targetRb);

            Vector2 toTarget = (Vector2)hit.bounds.center - (Vector2)center;
            float dist = toTarget.magnitude;
            Vector2 dir = dist > 0.01f ? toTarget / dist : Vector2.up;
            if (Mathf.Abs(toTarget.x) < 0.2f && toTarget.y > 0f)
            {
                dir.x = 0f;
                dir.y = 1f;
            }

            float falloff = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(dist / explosionRadius));
            Vector2 launchVel = dir * (launchSpeed * falloff) + Vector2.up * (upwardLift * falloff);

            PlayerController player = targetRb.GetComponent<PlayerController>();
            if (player != null)
            {
                if (verticalOnlyForPlayer)
                {
                    launchVel = new Vector2(0f, upwardLift);
                }
                if (disablePlayerGravityOnExplode)
                {
                    player.DisableGravity(upwardLift);
                }
                player.ApplyLaunchVelocity(launchVel, 0.3f);
            }
            else
            {
                targetRb.linearVelocity = launchVel;
            }
        }

        // Satisfying explosion VFX + camera shake
        SpawnExplosionVFX(center);

        Camera cam = Camera.main;
        if (cam != null)
        {
            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow != null)
            {
                follow.Shake(shakeDuration, shakeMagnitude);
            }
        }

        Destroy(gameObject);
    }

    private void SpawnExplosionVFX(Vector3 center)
    {
        // Bright flash core
        SpawnBurstParticle(center, Vector2.zero, 2.4f, 0.18f, new Color(1f, 0.96f, 0.75f, 1f), 20);

        // Expanding fire & smoke spheres
        for (int i = 0; i < 24; i++)
        {
            float angle = (i / 24f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            float speed = Random.Range(5f, 16f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            Color c;
            int order;
            if (i % 3 == 0)
            {
                c = new Color(1f, 0.9f, 0.35f, 1f);
                order = 19;
            }
            else if (i % 3 == 1)
            {
                c = new Color(1f, 0.38f, 0.08f, 0.95f);
                order = 18;
            }
            else
            {
                c = new Color(0.28f, 0.25f, 0.25f, 0.85f);
                order = 17;
            }

            SpawnBurstParticle(
                center + (Vector3)(Random.insideUnitCircle * 0.35f),
                vel,
                Random.Range(0.4f, 0.95f),
                Random.Range(0.28f, 0.55f),
                c,
                order
            );
        }
    }

    private void SpawnBurstParticle(Vector3 pos, Vector2 velocity, float worldSize, float life, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject("BarrelBlastParticle");
        obj.transform.position = pos;
        float s = worldSize / 0.3333f;
        obj.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = WaterProjectile.GetSharedWaterSprite();
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        BlastParticleMotion motion = obj.AddComponent<BlastParticleMotion>();
        motion.velocity = velocity;
        motion.lifetime = life;
        motion.startScale = obj.transform.localScale;
        motion.startColor = color;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }

    private class BlastParticleMotion : MonoBehaviour
    {
        public Vector2 velocity;
        public float lifetime = 0.4f;
        public Vector3 startScale;
        public Color startColor;
        private float age;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            float t = age / lifetime;
            velocity *= Mathf.Max(0f, 1f - 3.5f * Time.deltaTime);
            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.localScale = startScale * Mathf.Lerp(1f, 1.45f, t);

            if (sr != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - t);
                sr.color = c;
            }
        }
    }
}
