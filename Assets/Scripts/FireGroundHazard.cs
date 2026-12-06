using System.Collections;
using UnityEngine;

/// <summary>
/// Ground fire hazard spawned behind the player.
/// Phase 1 (Telegraph): The ground turns bright pulsing red as a warning.
/// Phase 2 (Ignite): Erupts into damaging flames before fading out.
/// </summary>
public class FireGroundHazard : MonoBehaviour
{
    enum Phase
    {
        Telegraph,
        Burning,
        Fading
    }

    CharacterActionHandler owner;
    float width = 4.2f;
    float telegraphDuration = 1.1f;
    float burnDuration = 2.4f;
    int damage = 1;
    Vector2 knockback = new Vector2(3.5f, 4.5f);
    float damageTickInterval = 0.6f;

    float flameHeight = 1.65f;
    float fadeDuration = 0.4f;

    Phase currentPhase = Phase.Telegraph;
    float phaseElapsed;
    float nextDamageTime;
    bool isExtinguishing;
    int burnLoopHandle;

    SpriteRenderer groundGlowSr;
    SpriteRenderer groundEdgeSr;
    ParticleSystem telegraphEmbers;
    ParticleSystem flameParticles;

    public void Initialize(
        CharacterActionHandler owner,
        float width,
        float telegraphDuration,
        float burnDuration,
        int damage,
        Vector2 knockback,
        float damageTickInterval)
    {
        this.owner = owner;
        this.width = Mathf.Max(1.2f, width);
        this.telegraphDuration = Mathf.Max(0.25f, telegraphDuration);
        this.burnDuration = Mathf.Max(0.3f, burnDuration);
        this.damage = damage;
        this.knockback = knockback;
        this.damageTickInterval = Mathf.Max(0.15f, damageTickInterval);

        BuildVisuals();
        currentPhase = Phase.Telegraph;
        phaseElapsed = 0f;

        SoundManager.PlayAt(SfxId.GroundFireTelegraph, transform.position, 0.85f, 1f, 0.6f);
    }

    public void ExtinguishEarly()
    {
        if (isExtinguishing) return;
        isExtinguishing = true;
        currentPhase = Phase.Fading;
        phaseElapsed = 0f;
        StopBurnLoop();

        if (telegraphEmbers != null)
        {
            telegraphEmbers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (flameParticles != null)
        {
            flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        StartCoroutine(FadeAndDestroyRoutine());
    }

    void Update()
    {
        if (isExtinguishing) return;

        phaseElapsed += Time.deltaTime;

        switch (currentPhase)
        {
            case Phase.Telegraph:
                UpdateTelegraph();
                break;

            case Phase.Burning:
                UpdateBurning();
                break;
        }
    }

    void UpdateTelegraph()
    {
        float p = Mathf.Clamp01(phaseElapsed / telegraphDuration);
        float pulseFreq = Mathf.Lerp(10f, 34f, p * p);
        float pulse = 0.5f + 0.5f * Mathf.Sin(phaseElapsed * pulseFreq);

        if (groundGlowSr != null)
        {
            float alpha = Mathf.Lerp(0.35f, 0.92f, p) * Mathf.Lerp(0.72f, 1f, pulse);
            groundGlowSr.color = new Color(1f, Mathf.Lerp(0.12f, 0.03f, p), 0.03f, alpha);
        }

        if (groundEdgeSr != null)
        {
            float edgeAlpha = Mathf.Lerp(0.45f, 1f, p) * Mathf.Lerp(0.65f, 1f, pulse);
            groundEdgeSr.color = new Color(1f, Mathf.Lerp(0.25f, 0.42f, p * pulse), 0.06f, edgeAlpha);
        }

        if (phaseElapsed >= telegraphDuration)
        {
            Ignite();
        }
    }

    void OnDisable()
    {
        StopBurnLoop();
    }

    void OnDestroy()
    {
        StopBurnLoop();
    }

    void StopBurnLoop()
    {
        if (burnLoopHandle > 0)
        {
            SoundManager.StopLoop(burnLoopHandle);
            burnLoopHandle = 0;
        }
    }

    void Ignite()
    {
        currentPhase = Phase.Burning;
        phaseElapsed = 0f;

        if (telegraphEmbers != null)
        {
            telegraphEmbers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (flameParticles != null)
        {
            flameParticles.Play();
        }

        SoundManager.PlayAt(SfxId.GroundFireErupt, transform.position, 0.95f, 1f, 0.55f);
        StopBurnLoop();
        burnLoopHandle = SoundManager.PlayLoop(SfxId.CampfireCrackle, transform.position, 0.72f, 0.82f, 0.7f, 3f, 22f);
    }

    void UpdateBurning()
    {
        float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 42f);
        if (groundGlowSr != null)
        {
            groundGlowSr.color = new Color(1f, Mathf.Lerp(0.22f, 0.42f, flicker), 0.04f, 0.95f);
        }
        if (groundEdgeSr != null)
        {
            groundEdgeSr.color = new Color(1f, Mathf.Lerp(0.7f, 0.95f, flicker), 0.22f, 1f);
        }

        TryDamagePlayer();

        if (phaseElapsed >= burnDuration)
        {
            ExtinguishEarly();
        }
    }

    void TryDamagePlayer()
    {
        if (Time.time < nextDamageTime) return;

        Vector2 boxCenter = (Vector2)transform.position + Vector2.up * (flameHeight * 0.5f);
        Vector2 boxSize = new Vector2(width * 0.9f, flameHeight);

        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.isTrigger) continue;

            PlayerController player = hit.GetComponentInParent<PlayerController>();
            if (player == null) continue;

            CharacterActionHandler playerHandler = player.GetComponent<CharacterActionHandler>();
            if (playerHandler == null) playerHandler = hit.GetComponentInParent<CharacterActionHandler>();
            if (playerHandler == null || playerHandler == owner || playerHandler.IsDead) continue;

            float dirX = player.transform.position.x >= transform.position.x ? 1f : -1f;
            Vector2 hitKnockback = new Vector2(dirX * knockback.x, knockback.y);
            playerHandler.Damage(damage, hitKnockback, player.transform.position);
            SoundManager.PlayAt(SfxId.FireImpact, player.transform.position, 0.9f, Random.Range(0.92f, 1.06f), 0.5f);
            nextDamageTime = Time.time + damageTickInterval;
            break;
        }
    }

    IEnumerator FadeAndDestroyRoutine()
    {
        Color glowStart = groundGlowSr != null ? groundGlowSr.color : Color.clear;
        Color edgeStart = groundEdgeSr != null ? groundEdgeSr.color : Color.clear;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float alphaScale = 1f - t;

            if (groundGlowSr != null)
            {
                groundGlowSr.color = new Color(glowStart.r, glowStart.g, glowStart.b, glowStart.a * alphaScale);
            }
            if (groundEdgeSr != null)
            {
                groundEdgeSr.color = new Color(edgeStart.r, edgeStart.g, edgeStart.b, edgeStart.a * alphaScale);
            }
            yield return null;
        }

        if (groundGlowSr != null) groundGlowSr.enabled = false;
        if (groundEdgeSr != null) groundEdgeSr.enabled = false;

        yield return new WaitForSeconds(0.6f);
        Destroy(gameObject);
    }

    void BuildVisuals()
    {
        Sprite whiteSprite = BossHealthBarUI.GetSharedWhiteSprite();
        Material spriteMat = WaterHandDrip.GetSharedMaterial();

        // Main red/molten ground patch sitting on top of the floor tile edge
        GameObject glowObj = new GameObject("GroundGlow");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = new Vector3(0f, -0.14f, 0f);
        glowObj.transform.localScale = new Vector3(width, 0.3f, 1f);
        groundGlowSr = glowObj.AddComponent<SpriteRenderer>();
        groundGlowSr.sprite = whiteSprite;
        groundGlowSr.sharedMaterial = spriteMat;
        groundGlowSr.color = new Color(1f, 0.1f, 0.04f, 0.45f);
        groundGlowSr.sortingOrder = 14;

        // Top glowing edge along the ground surface
        GameObject edgeObj = new GameObject("GroundEdge");
        edgeObj.transform.SetParent(transform, false);
        edgeObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        edgeObj.transform.localScale = new Vector3(width, 0.09f, 1f);
        groundEdgeSr = edgeObj.AddComponent<SpriteRenderer>();
        groundEdgeSr.sprite = whiteSprite;
        groundEdgeSr.sharedMaterial = spriteMat;
        groundEdgeSr.color = new Color(1f, 0.25f, 0.06f, 0.65f);
        groundEdgeSr.sortingOrder = 15;

        // Warning embers during telegraph phase
        GameObject emberObj = new GameObject("TelegraphEmbers");
        emberObj.transform.SetParent(transform, false);
        emberObj.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        telegraphEmbers = CreateParticleSystem(
            emberObj,
            rateOverTime: 24f,
            lifetimeMin: 0.35f,
            lifetimeMax: 0.7f,
            speedMin: 0.6f,
            speedMax: 1.6f,
            sizeMin: 0.07f,
            sizeMax: 0.14f,
            gravity: -0.55f,
            boxScale: new Vector3(width * 0.9f, 0.12f, 0.1f),
            startColorMin: new Color(1f, 0.25f, 0.08f, 0.9f),
            startColorMax: new Color(0.95f, 0.05f, 0.04f, 0.95f),
            sortingOrder: 16
        );
        telegraphEmbers.Play();

        // Main erupting flame column for burning phase
        GameObject flameObj = new GameObject("FlameParticles");
        flameObj.transform.SetParent(transform, false);
        flameObj.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        flameParticles = CreateParticleSystem(
            flameObj,
            rateOverTime: 85f,
            lifetimeMin: 0.28f,
            lifetimeMax: 0.56f,
            speedMin: 2.8f,
            speedMax: 5.4f,
            sizeMin: 0.14f,
            sizeMax: 0.3f,
            gravity: -0.9f,
            boxScale: new Vector3(width * 0.88f, 0.22f, 0.1f),
            startColorMin: new Color(1f, 0.92f, 0.36f, 0.98f),
            startColorMax: new Color(1f, 0.32f, 0.05f, 0.95f),
            sortingOrder: 18
        );
        flameParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    ParticleSystem CreateParticleSystem(
        GameObject target,
        float rateOverTime,
        float lifetimeMin,
        float lifetimeMax,
        float speedMin,
        float speedMax,
        float sizeMin,
        float sizeMax,
        float gravity,
        Vector3 boxScale,
        Color startColorMin,
        Color startColorMax,
        int sortingOrder)
    {
        ParticleSystem ps = target.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(startColorMin, startColorMax);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = rateOverTime;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxScale;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
        velocity.y = new ParticleSystem.MinMaxCurve(speedMin * 0.6f, speedMax * 0.8f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.94f, 0.45f), 0f),
                new GradientColorKey(new Color(1f, 0.38f, 0.06f), 0.45f),
                new GradientColorKey(new Color(0.55f, 0.1f, 0.04f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.85f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1f, 0.2f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer psRenderer = target.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = sortingOrder;

        return ps;
    }
}
