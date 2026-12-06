using SceneScript;
using UnityEngine;

/// <summary>
/// Fireball projectile fired by the Fire Elemental boss while flying.
/// Damages the player and bursts against solid walls/obstacles.
/// </summary>
public class BossFireball : MonoBehaviour
{
    CharacterActionHandler owner;
    Vector2 direction = Vector2.left;
    float speed = 11f;
    float radius = 0.28f;
    int damage = 1;
    Vector2 knockback = new Vector2(4.5f, 2f);
    LayerMask obstacleLayers = ~0;
    float destroyAtTime;

    Vector3 baseScale;
    ParticleSystem trailSystem;
    bool hasDetonated;

    public void Initialize(
        CharacterActionHandler owner,
        Vector2 direction,
        float speed,
        float lifetime,
        float radius,
        int damage,
        Vector2 knockback,
        LayerMask obstacleLayers)
    {
        this.owner = owner;
        this.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.left;
        this.speed = speed;
        this.radius = Mathf.Max(0.05f, radius);
        this.damage = damage;
        this.knockback = knockback;
        this.obstacleLayers = obstacleLayers;
        this.destroyAtTime = Time.time + Mathf.Max(0.1f, lifetime);

        float angle = Mathf.Atan2(this.direction.y, this.direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        float diameterScale = (this.radius * 2f) / 0.3333f;
        baseScale = new Vector3(diameterScale * 1.15f, diameterScale * 0.95f, 1f);
        transform.localScale = baseScale;

        SpriteRenderer outerSr = GetComponent<SpriteRenderer>();
        if (outerSr == null) outerSr = gameObject.AddComponent<SpriteRenderer>();
        outerSr.sprite = WaterProjectile.GetSharedWaterSprite();
        outerSr.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        outerSr.color = new Color(1f, 0.38f, 0.06f, 0.96f);
        outerSr.sortingOrder = 22;

        // Inner bright white-yellow flame core on child so each GameObject keeps one Renderer
        GameObject coreObj = new GameObject("Core");
        coreObj.transform.SetParent(transform, false);
        coreObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
        SpriteRenderer coreSr = coreObj.AddComponent<SpriteRenderer>();
        coreSr.sprite = WaterProjectile.GetSharedWaterSprite();
        coreSr.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        coreSr.color = new Color(1f, 0.94f, 0.48f, 1f);
        coreSr.sortingOrder = 23;

        SetupTrail();

        SoundManager.PlayAt(SfxId.BossFireballLaunch, transform.position, 0.85f, Random.Range(0.95f, 1.08f), 0.65f);
    }

    void Update()
    {
        if (hasDetonated) return;

        if (Time.time >= destroyAtTime)
        {
            Detonate(transform.position, false);
            return;
        }

        // Subtle flame pulse
        float pulse = 1f + Mathf.Sin(Time.time * 28f) * 0.1f;
        transform.localScale = baseScale * pulse;

        Vector2 currentPos = transform.position;
        Vector2 step = direction * (speed * Time.deltaTime);
        float stepDist = step.magnitude;

        if (stepDist > 0.0001f)
        {
            RaycastHit2D[] hits = Physics2D.CircleCastAll(currentPos, radius, direction, stepDist, ~0);
            RaycastHit2D? closestHit = null;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit2D hit = hits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (owner != null && hit.collider.transform.IsChildOf(owner.transform)) continue;
                if (hit.collider.GetComponentInParent<BossFireball>() != null) continue;
                if (hit.collider.GetComponentInParent<FireGroundHazard>() != null) continue;

                // Check if this hit is either the player or an obstacle wall/floor
                bool isPlayer = hit.collider.GetComponentInParent<PlayerController>() != null;
                bool isObstacle = (obstacleLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
                if (!isPlayer && !isObstacle) continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    closestHit = hit;
                }
            }

            if (closestHit.HasValue)
            {
                Collider2D hitCol = closestHit.Value.collider;
                Vector2 hitPoint = closestHit.Value.point;
                if (hitPoint == Vector2.zero && closestHit.Value.distance <= 0.001f)
                {
                    hitPoint = currentPos;
                }

                PlayerController player = hitCol.GetComponentInParent<PlayerController>();
                if (player != null)
                {
                    CharacterActionHandler target = player.GetComponent<CharacterActionHandler>();
                    if (target == null) target = hitCol.GetComponentInParent<CharacterActionHandler>();
                    if (target != null && target != owner && !target.IsDead)
                    {
                        float dirX = Mathf.Abs(direction.x) > 0.01f
                            ? Mathf.Sign(direction.x)
                            : (player.transform.position.x >= transform.position.x ? 1f : -1f);
                        Vector2 hitKnockback = new Vector2(dirX * knockback.x, knockback.y);
                        target.Damage(damage, hitKnockback, hitPoint);
                    }
                }

                Detonate(hitPoint, true);
                return;
            }
        }

        transform.position = currentPos + step;
    }

    void SetupTrail()
    {
        GameObject trailObj = new GameObject("FireballTrail");
        trailObj.transform.SetParent(transform, false);

        trailSystem = trailObj.AddComponent<ParticleSystem>();
        trailSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = trailSystem.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.35f, 0.95f),
            new Color(1f, 0.28f, 0.05f, 0.95f)
        );
        main.gravityModifier = -0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = trailSystem.emission;
        emission.enabled = true;
        emission.rateOverTime = 42f;

        var shape = trailSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * 0.65f;

        var colorOverLifetime = trailSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.92f, 0.45f), 0f),
                new GradientColorKey(new Color(1f, 0.42f, 0.06f), 0.5f),
                new GradientColorKey(new Color(0.55f, 0.1f, 0.04f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.8f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer psRenderer = trailObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = 21;

        trailSystem.Play();
    }

    void Detonate(Vector2 impactPoint, bool spawnBurst)
    {
        if (hasDetonated) return;
        hasDetonated = true;

        if (trailSystem != null)
        {
            trailSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            trailSystem.transform.SetParent(null, true);
            Destroy(trailSystem.gameObject, 0.6f);
        }

        if (spawnBurst)
        {
            SoundManager.PlayAt(SfxId.BossFireballHit, impactPoint, 0.90f, Random.Range(0.92f, 1.08f), 0.65f);
            SpawnImpactBurst(impactPoint);
        }
        else
        {
            SoundManager.PlayAt(SfxId.FireBurst, impactPoint, 0.28f, 1.15f, 0.7f);
        }

        Destroy(gameObject);
    }

    static void SpawnImpactBurst(Vector2 position)
    {
        // Bright white-yellow explosion core + orange shockwave halo
        SpawnBlastSphere(position, Vector2.zero, 2.1f, 0.18f, new Color(1f, 0.96f, 0.72f, 1f), 26);
        SpawnBlastSphere(position, Vector2.zero, 3.0f, 0.24f, new Color(1f, 0.45f, 0.08f, 0.88f), 25);

        // Expanding fiery / ember / smoke ring spheres
        int burstCount = 24;
        for (int i = 0; i < burstCount; i++)
        {
            float angle = (i / (float)burstCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
            float burstSpeed = Random.Range(3.5f, 12.5f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * burstSpeed;

            Color c;
            int order;
            int bucket = i % 3;
            if (bucket == 0)
            {
                c = new Color(1f, 0.92f, 0.4f, 1f);
                order = 25;
            }
            else if (bucket == 1)
            {
                c = new Color(1f, 0.38f, 0.06f, 0.96f);
                order = 24;
            }
            else
            {
                c = new Color(0.28f, 0.22f, 0.22f, 0.84f);
                order = 23;
            }

            SpawnBlastSphere(
                position + Random.insideUnitCircle * 0.25f,
                vel,
                Random.Range(0.32f, 0.85f),
                Random.Range(0.24f, 0.52f),
                c,
                order
            );
        }

        // Fast fiery sparks particle burst
        GameObject burstObj = new GameObject("FireballImpactBurst");
        burstObj.transform.position = position;

        ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.28f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.24f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.94f, 0.42f, 1f),
            new Color(1f, 0.28f, 0.04f, 1f)
        );
        main.gravityModifier = 0.45f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.14f;

        ParticleSystemRenderer psRenderer = burstObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = 27;

        ps.Play();
        ps.Emit(28);
        Destroy(burstObj, 0.75f);

        // Proximity screenshake when exploding near the player/camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow != null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                Vector2 listenerPos = player != null ? (Vector2)player.transform.position : (Vector2)cam.transform.position;
                float dist = Vector2.Distance(position, listenerPos);
                const float shakeRadius = 13f;
                if (dist <= shakeRadius)
                {
                    float falloff = 1f - Mathf.Clamp01(dist / shakeRadius);
                    float duration = Mathf.Lerp(0.12f, 0.28f, falloff);
                    float magnitude = Mathf.Lerp(0.08f, 0.36f, falloff * falloff);
                    follow.Shake(duration, magnitude);
                }
            }
        }
    }

    static void SpawnBlastSphere(Vector2 pos, Vector2 velocity, float worldSize, float life, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject("FireballBlastSphere");
        obj.transform.position = pos;
        float s = worldSize / 0.3333f;
        obj.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = WaterProjectile.GetSharedWaterSprite();
        sr.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        FireballBlastParticle motion = obj.AddComponent<FireballBlastParticle>();
        motion.velocity = velocity;
        motion.lifetime = life;
        motion.startScale = obj.transform.localScale;
        motion.startColor = color;
    }

    class FireballBlastParticle : MonoBehaviour
    {
        public Vector2 velocity;
        public float lifetime = 0.35f;
        public Vector3 startScale;
        public Color startColor;

        float age;
        SpriteRenderer sr;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Mathf.Max(0.01f, lifetime));

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= Mathf.Max(0f, 1f - 3.6f * Time.deltaTime);

            transform.localScale = startScale * Mathf.Lerp(1f, 0.15f, t);

            if (sr != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - t);
                sr.color = c;
            }

            if (age >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
