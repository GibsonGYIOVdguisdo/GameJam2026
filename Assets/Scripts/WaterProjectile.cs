using UnityEngine;

public class WaterProjectile : MonoBehaviour
{
    CharacterActionHandler attacker;
    Vector2 direction;
    Vector2 velocity;
    float speed;
    float gravity;
    float radius;
    int damage;
    Vector2 knockback;
    LayerMask targetLayers;
    LayerMask obstacleLayers;
    Color color;
    float dripPixelSize;
    float destroyAtTime;

    ParticleSystem dripSystem;

    static Sprite sharedWaterSprite;

    public void Initialize(
        CharacterActionHandler attacker,
        Vector2 direction,
        float speed,
        float lifetime,
        float radius,
        int damage,
        Vector2 knockback,
        LayerMask targetLayers,
        LayerMask obstacleLayers,
        Color color,
        bool dripWhileTraveling,
        float dripPixelSize,
        float gravity = 0f)
    {
        this.attacker = attacker;
        this.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        this.speed = speed;
        this.gravity = gravity;
        this.velocity = this.direction * speed;
        this.radius = radius;
        this.damage = damage;
        this.knockback = knockback;
        this.targetLayers = targetLayers;
        this.obstacleLayers = obstacleLayers;
        this.color = color;
        this.dripPixelSize = dripPixelSize;
        this.destroyAtTime = Time.time + Mathf.Max(0.1f, lifetime);

        float angle = Mathf.Atan2(this.direction.y, this.direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = GetSharedWaterSprite();
        sr.color = color;
        sr.sortingOrder = 15;

        if (dripWhileTraveling)
        {
            SetupTravelDrip();
        }
    }

    void Update()
    {
        if (Time.time >= destroyAtTime)
        {
            FinishAndDestroy();
            return;
        }

        velocity.y -= gravity * Time.deltaTime;

        Vector2 currentPos = transform.position;
        Vector2 step = velocity * Time.deltaTime;
        float stepDist = step.magnitude;
        Vector2 moveDir = stepDist > 0.0001f ? step / stepDist : direction;

        if (velocity.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        int hitMask = targetLayers.value | obstacleLayers.value;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(currentPos, radius, moveDir, stepDist, hitMask);
        RaycastHit2D? closestHit = null;
        float closestDist = float.MaxValue;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (attacker != null && hit.collider.transform.IsChildOf(attacker.transform)) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestHit = hit;
            }
        }

        if (closestHit.HasValue)
        {
            HandleImpact(closestHit.Value);
            return;
        }

        transform.position = currentPos + step;
    }

    void HandleImpact(RaycastHit2D hit)
    {
        Collider2D hitCol = hit.collider;

        if (hitCol.GetComponentInParent<Fridge>() != null || hitCol.GetComponentInParent<IceBall>() != null)
        {
            float iceRadius = Mathf.Max(0.35f, radius * 2f);
            Vector2 spawnPos = hit.point + hit.normal * iceRadius;
            IceBall.Spawn(spawnPos, iceRadius);
            SpawnImpactSplash(hit.point);
            FinishAndDestroy();
            return;
        }

        bool inTargetLayers = (targetLayers.value & (1 << hitCol.gameObject.layer)) != 0;

        if (inTargetLayers)
        {
            CharacterActionHandler target = hitCol.GetComponentInParent<CharacterActionHandler>();
            if (target != null && target != attacker)
            {
                float velX = Mathf.Abs(velocity.x) > 0.01f ? velocity.x : direction.x;
                float dirX = Mathf.Abs(velX) > 0.01f ? Mathf.Sign(velX) : 1f;
                Vector2 hitKnockback = new Vector2(dirX * knockback.x, knockback.y);

                bool isFireBoss = target.GetComponentInParent<FireElementalBoss>() != null;
                int appliedDamage = isFireBoss ? Mathf.Max(damage, 3) : damage;

                if (appliedDamage > 0)
                {
                    target.Damage(appliedDamage, hitKnockback, hit.point);
                }
                else
                {
                    target.ApplyKnockback(hitKnockback, hit.point);
                }
            }
        }

        SpawnImpactSplash(hit.point);
        FinishAndDestroy();
    }

    void SetupTravelDrip()
    {
        GameObject dripObj = new GameObject("TravelDrip");
        dripObj.transform.SetParent(transform, false);

        dripSystem = dripObj.AddComponent<ParticleSystem>();
        dripSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = dripSystem.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(dripPixelSize * 0.8f, dripPixelSize * 1.3f);
        main.startColor = color;
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = dripSystem.emission;
        emission.enabled = true;
        emission.rateOverTime = 28f;

        var shape = dripSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.06f;

        var colorOverLifetime = dripSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer psRenderer = dripObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = 14;

        dripSystem.Play();
    }

    void SpawnImpactSplash(Vector2 point)
    {
        SoundManager.PlayAt(SfxId.WaterSplash, point, 0.8f);

        GameObject splashObj = new GameObject("WaterSplash");
        splashObj.transform.position = new Vector3(point.x, point.y, transform.position.z);

        ParticleSystem ps = splashObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(dripPixelSize * 0.8f, dripPixelSize * 1.5f);
        main.startColor = color;
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.08f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer psRenderer = splashObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = 15;

        ps.Play();
        ps.Emit(12);
    }

    void FinishAndDestroy()
    {
        if (dripSystem != null)
        {
            dripSystem.transform.SetParent(null, true);
            var main = dripSystem.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            dripSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            dripSystem = null;
        }

        Destroy(gameObject);
    }

    public static Sprite GetSharedWaterSprite()
    {
        if (sharedWaterSprite != null) return sharedWaterSprite;

        const int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color solid = Color.white;
        Color highlight = new Color(0.85f, 0.96f, 1f, 1f);

        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= 3.6f)
                {
                    bool isHighlight = (x == 2 || x == 3) && (y == 4 || y == 5);
                    tex.SetPixel(x, y, isHighlight ? highlight : solid);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }
        tex.Apply();

        sharedWaterSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        return sharedWaterSprite;
    }
}
