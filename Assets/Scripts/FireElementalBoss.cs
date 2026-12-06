using System.Collections;
using System.Collections.Generic;
using SceneScript;
using UnityEngine;

/// <summary>
/// Fire Elemental boss controller for Map 8:
/// - Tints MonsterGirl sprite red/orange
/// - Flies smoothly around the arena
/// - Alternates between flying fireball volleys and ground-fire attacks behind the player
/// - Displays BossHealthBarUI and plays MonsterGirl attack/damage animations
/// - Explodes dramatically when defeated
/// </summary>
[RequireComponent(typeof(CharacterActionHandler), typeof(MonsterGirlAnimator))]
[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public class FireElementalBoss : MonoBehaviour
{
    [Header("Identity & Visuals")]
    [SerializeField] private string bossName = "FIRE ELEMENTAL";
    [SerializeField] private Color bossTint = new Color(1f, 0.42f, 0.14f, 1f);
    [SerializeField] private Color damageFlashColor = new Color(1f, 0.92f, 0.72f, 1f);
    [SerializeField] private float damageFlashDuration = 0.14f;

    [Header("Arena & Flying Movement")]
    [SerializeField] private float arenaMinX = -18.5f;
    [SerializeField] private float arenaMaxX = 18.5f;
    [SerializeField] private float flyMinY = -6.8f;
    [SerializeField] private float flyMaxY = -2.8f;
    [SerializeField] private float groundFallbackY = -10f;
    [SerializeField] private float flySpeed = 5.5f;
    [SerializeField] private float travelSpeed = 11.5f;
    [SerializeField] private float flyAcceleration = 24f;
    [SerializeField] private float hoverAmplitude = 0.45f;
    [SerializeField] private float hoverFrequency = 2.6f;
    [SerializeField] private float preferredHorizontalOffset = 7.5f;
    [SerializeField] private float maxTravelDuration = 2.0f;

    [Header("Attack Cycle")]
    [SerializeField] private float initialAttackDelay = 1.4f;
    [SerializeField] private float attackCooldown = 2.4f;
    [SerializeField] private LayerMask projectileObstacleLayers = ~0;

    [Header("Attack 1: Flying Fireball Volley")]
    [SerializeField] private int fireballCount = 3;
    [SerializeField] private float fireballInterval = 0.24f;
    [SerializeField] private float fireballSpeed = 11.5f;
    [SerializeField] private float fireballSpreadDegrees = 6f;
    [SerializeField] private int fireballDamage = 1;
    [SerializeField] private Vector2 fireballKnockback = new Vector2(4.5f, 2f);
    [SerializeField] private float fireballRadius = 0.28f;
    [SerializeField] private float fireballLifetime = 4.5f;

    [Header("Attack 2: Ground Fire Behind Player")]
    [SerializeField] private float groundFireBehindDistance = 2.2f;
    [SerializeField] private float groundFireWidth = 4.2f;
    [SerializeField] private float groundFireTelegraphDuration = 1.1f;
    [SerializeField] private float groundFireBurnDuration = 2.4f;
    [SerializeField] private int groundFireDamage = 1;
    [SerializeField] private Vector2 groundFireKnockback = new Vector2(3.5f, 4.5f);
    [SerializeField] private float groundFireDamageTickInterval = 0.6f;

    [Header("Death Explosion")]
    [SerializeField] private float deathBuildupDuration = 0.7f;
    [SerializeField] private float explosionShakeDuration = 0.6f;
    [SerializeField] private float explosionShakeMagnitude = 0.55f;

    [Header("Loot Drop")]
    [SerializeField] private Weapon dropWeapon;
    [SerializeField] private string dropDisplayName = "Fire Powers";
    [SerializeField] private bool autoEquipDrop = true;

    private CharacterActionHandler actionHandler;
    private MonsterGirlAnimator monsterAnimator;
    private BoxCollider2D bodyCollider;
    private Rigidbody2D rb;
    private SpriteRenderer sprMain;
    private PlayerController player;
    private BossHealthBarUI bossBarUI;

    private ParticleSystem moveFireballVFX;
    private SpriteRenderer moveFireballCoreSr;
    private Vector3 moveFireballCoreBaseScale;

    private readonly List<FireGroundHazard> activeHazards = new List<FireGroundHazard>();

    private Coroutine attackLoopCoroutine;
    private Coroutine flashCoroutine;

    private Vector3 baseScale;
    private float targetFlyX;
    private float targetFlyY;
    private float preferredSide = 1f;
    private float hoverTimeOffset;
    private bool isExploding;
    private bool isAttacking;
    private bool isFireballTravel;

    private int lastAttackType = -1;
    private int consecutiveSameAttackCount;
    private int fireAuraLoopHandle;

    private void Awake()
    {
        actionHandler = GetComponent<CharacterActionHandler>();
        monsterAnimator = GetComponent<MonsterGirlAnimator>();
        bodyCollider = GetComponent<BoxCollider2D>();
        rb = GetComponent<Rigidbody2D>();

        baseScale = transform.localScale;
        hoverTimeOffset = Random.Range(0f, Mathf.PI * 2f);

        if (actionHandler != null)
        {
            actionHandler.destroyOnDeath = false;
        }

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        ResolveMainSpriteRenderer();
        ApplyBossTint();
        BuildMoveFireballVisuals();
    }

    private void OnEnable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDamage += HandleDamage;
            actionHandler.OnDeath += HandleDeath;
        }
    }

    private void OnDisable()
    {
        StopFireAuraLoop();
        if (actionHandler != null)
        {
            actionHandler.OnDamage -= HandleDamage;
            actionHandler.OnDeath -= HandleDeath;
        }
    }

    private void OnDestroy()
    {
        StopFireAuraLoop();
    }

    private void StartFireAuraLoop()
    {
        if (fireAuraLoopHandle > 0 || isExploding) return;
        fireAuraLoopHandle = SoundManager.PlayLoop(SfxId.CampfireCrackle, transform.position, 0.42f, 0.85f, 0.72f, 3f, 24f);
    }

    private void StopFireAuraLoop()
    {
        if (fireAuraLoopHandle > 0)
        {
            SoundManager.StopLoop(fireAuraLoopHandle);
            fireAuraLoopHandle = 0;
        }
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController>();

        if (monsterAnimator != null)
        {
            monsterAnimator.SetLoopAnimation(MonsterGirlAnimation.Idle);
        }

        if (actionHandler != null)
        {
            bossBarUI = BossHealthBarUI.Show(bossName, actionHandler);
        }

        targetFlyX = Mathf.Clamp(transform.position.x, arenaMinX, arenaMaxX);
        targetFlyY = Mathf.Clamp(transform.position.y, flyMinY, flyMaxY);
        preferredSide = (player != null && transform.position.x < player.transform.position.x) ? -1f : 1f;

        if (!isExploding && (actionHandler == null || !actionHandler.IsDead))
        {
            StartFireAuraLoop();
            SoundManager.Play(SfxId.BossRoar, 0.90f, 0.95f);
            attackLoopCoroutine = StartCoroutine(AttackLoopRoutine());
        }
    }

    private void Update()
    {
        if (isExploding) return;
        if (actionHandler != null && actionHandler.IsDead) return;

        if (fireAuraLoopHandle > 0)
        {
            SoundManager.SetLoopPosition(fireAuraLoopHandle, transform.position);
        }

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
        }

        if (isFireballTravel)
        {
            if (moveFireballCoreSr != null && moveFireballCoreSr.enabled)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 26f) * 0.14f;
                moveFireballCoreSr.transform.localScale = moveFireballCoreBaseScale * pulse;
            }
        }
        else
        {
            UpdateFacingTowardPlayer();
        }
    }

    private void FixedUpdate()
    {
        if (isExploding || rb == null || !rb.simulated) return;
        if (actionHandler != null && actionHandler.IsDead) return;

        float hoverY = isFireballTravel
            ? 0f
            : Mathf.Sin((Time.time + hoverTimeOffset) * hoverFrequency) * hoverAmplitude;

        Vector2 targetPos = new Vector2(
            Mathf.Clamp(targetFlyX, arenaMinX, arenaMaxX),
            Mathf.Clamp(targetFlyY + hoverY, flyMinY - hoverAmplitude, flyMaxY + hoverAmplitude)
        );

        Vector2 currentPos = rb.position;
        Vector2 toTarget = targetPos - currentPos;
        float dist = toTarget.magnitude;

        Vector2 desiredVelocity = Vector2.zero;
        if (dist > 0.1f)
        {
            float activeSpeed = isFireballTravel ? travelSpeed : (isAttacking ? flySpeed * 0.4f : flySpeed);
            float arrivalSpeed = isFireballTravel
                ? Mathf.Min(activeSpeed, dist * 5f)
                : Mathf.Min(activeSpeed, dist * 3.5f);
            desiredVelocity = (toTarget / dist) * arrivalSpeed;
        }

        float accel = isFireballTravel ? flyAcceleration * 1.5f : flyAcceleration;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVelocity, accel * Time.fixedDeltaTime);
    }

    private void ResolveMainSpriteRenderer()
    {
        if (sprMain != null) return;

        Transform child = transform.Find("sprMain");
        if (child != null)
        {
            sprMain = child.GetComponent<SpriteRenderer>();
        }

        if (sprMain == null)
        {
            sprMain = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void ApplyBossTint()
    {
        if (sprMain != null)
        {
            sprMain.color = bossTint;
        }
    }

    private void UpdateFacingTowardPlayer()
    {
        if (monsterAnimator == null || player == null) return;

        Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
        if (toPlayer.sqrMagnitude > 0.001f)
        {
            monsterAnimator.SetDirection(toPlayer);
        }
    }

    private void ChooseNextFlightWaypoint()
    {
        if (player == null)
        {
            targetFlyX = Random.Range(arenaMinX + 2f, arenaMaxX - 2f);
            targetFlyY = Random.Range(flyMinY, flyMaxY);
            return;
        }

        // Occasionally flip to the opposite side of the player so the boss weaves across the arena
        if (Random.value < 0.65f)
        {
            preferredSide = -preferredSide;
        }

        float candidateX = player.transform.position.x + preferredSide * preferredHorizontalOffset + Random.Range(-2f, 2f);
        if (candidateX < arenaMinX + 1.5f || candidateX > arenaMaxX - 1.5f)
        {
            preferredSide = -preferredSide;
            candidateX = player.transform.position.x + preferredSide * preferredHorizontalOffset;
        }

        targetFlyX = Mathf.Clamp(candidateX, arenaMinX, arenaMaxX);
        targetFlyY = Random.Range(flyMinY, flyMaxY);
    }

    private IEnumerator AttackLoopRoutine()
    {
        yield return new WaitForSeconds(initialAttackDelay);

        while (!isExploding && (actionHandler == null || !actionHandler.IsDead))
        {
            SetFireballTravelForm(false, spawnBurst: false);

            if (player != null)
            {
                CharacterActionHandler playerHandler = player.GetComponent<CharacterActionHandler>();
                if (playerHandler == null || !playerHandler.IsDead)
                {
                    int attackType = SelectNextAttackType();
                    isAttacking = true;

                    if (attackType == 0)
                    {
                        yield return FireballVolleyRoutine();
                    }
                    else
                    {
                        yield return GroundFireBehindPlayerRoutine();
                    }

                    isAttacking = false;
                }
            }

            if (isExploding || (actionHandler != null && actionHandler.IsDead)) yield break;

            // Brief pause before turning into a ball of fire particles to relocate
            yield return new WaitForSeconds(Mathf.Max(0.25f, attackCooldown * 0.35f));

            if (isExploding || (actionHandler != null && actionHandler.IsDead)) yield break;

            yield return MoveAsFireballRoutine();

            if (isExploding || (actionHandler != null && actionHandler.IsDead)) yield break;

            yield return new WaitForSeconds(Mathf.Max(0.25f, attackCooldown * 0.4f));
        }
    }

    private IEnumerator MoveAsFireballRoutine()
    {
        ChooseNextFlightWaypoint();
        SetFireballTravelForm(true, spawnBurst: true);

        float elapsed = 0f;
        Vector2 destination = new Vector2(targetFlyX, targetFlyY);
        while (!isExploding && (actionHandler == null || !actionHandler.IsDead))
        {
            elapsed += Time.deltaTime;
            float dist = Vector2.Distance(transform.position, destination);
            if (dist <= 0.55f || elapsed >= maxTravelDuration)
            {
                break;
            }
            yield return null;
        }

        SetFireballTravelForm(false, spawnBurst: true);
        UpdateFacingTowardPlayer();
    }

    private void SetFireballTravelForm(bool travelActive, bool spawnBurst)
    {
        if (isFireballTravel == travelActive && !spawnBurst) return;

        bool changed = isFireballTravel != travelActive;
        isFireballTravel = travelActive;

        if (actionHandler != null)
        {
            actionHandler.isInvincible = travelActive;
        }

        ResolveMainSpriteRenderer();
        if (sprMain != null)
        {
            sprMain.enabled = !travelActive;
        }

        if (moveFireballCoreSr != null)
        {
            moveFireballCoreSr.enabled = travelActive;
        }

        if (moveFireballVFX != null)
        {
            if (travelActive)
            {
                moveFireballVFX.Play();
            }
            else
            {
                moveFireballVFX.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        if (fireAuraLoopHandle > 0)
        {
            SoundManager.SetLoopVolume(fireAuraLoopHandle, travelActive ? 0.85f : 0.42f);
        }

        if (changed && spawnBurst)
        {
            SoundManager.PlayAt(
                travelActive ? SfxId.FireBurst : SfxId.FireImpact,
                transform.position,
                travelActive ? 0.95f : 0.85f,
                travelActive ? 0.82f : 0.90f,
                0.6f
            );

            Vector3 center = bodyCollider != null ? bodyCollider.bounds.center : transform.position;
            for (int i = 0; i < 10; i++)
            {
                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(2f, 5.5f);
                SpawnExplosionParticle(
                    center + (Vector3)(Random.insideUnitCircle * 0.25f),
                    vel,
                    Random.Range(0.25f, 0.52f),
                    0.28f,
                    Random.value > 0.4f ? new Color(1f, 0.85f, 0.35f, 0.95f) : new Color(1f, 0.35f, 0.06f, 0.95f),
                    24
                );
            }
        }
    }

    private void BuildMoveFireballVisuals()
    {
        Vector3 localCenter = bodyCollider != null ? (Vector3)bodyCollider.offset : Vector3.zero;

        // Glowing fireball core sprite (separate child object so Renderers stay isolated)
        GameObject coreObj = new GameObject("MoveFireballCore");
        coreObj.transform.SetParent(transform, false);
        coreObj.transform.localPosition = localCenter;
        float coreScale = 0.85f / 0.3333f;
        moveFireballCoreBaseScale = new Vector3(coreScale, coreScale, 1f);
        coreObj.transform.localScale = moveFireballCoreBaseScale;

        moveFireballCoreSr = coreObj.AddComponent<SpriteRenderer>();
        moveFireballCoreSr.sprite = WaterProjectile.GetSharedWaterSprite();
        moveFireballCoreSr.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        moveFireballCoreSr.color = new Color(1f, 0.72f, 0.16f, 0.96f);
        moveFireballCoreSr.sortingOrder = 23;
        moveFireballCoreSr.enabled = false;

        // Dense ball-of-fire particle emitter on its own child
        GameObject vfxObj = new GameObject("MoveFireballVFX");
        vfxObj.transform.SetParent(transform, false);
        vfxObj.transform.localPosition = localCenter;

        moveFireballVFX = vfxObj.AddComponent<ParticleSystem>();
        moveFireballVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = moveFireballVFX.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.94f, 0.42f, 1f),
            new Color(1f, 0.28f, 0.04f, 0.95f)
        );
        main.gravityModifier = -0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = moveFireballVFX.emission;
        emission.enabled = true;
        emission.rateOverTime = 130f;

        var shape = moveFireballVFX.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.55f;

        var colorOverLifetime = moveFireballVFX.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f),
                new GradientColorKey(new Color(1f, 0.4f, 0.06f), 0.5f),
                new GradientColorKey(new Color(0.6f, 0.1f, 0.03f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.98f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLifetime = moveFireballVFX.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.9f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1f, 0.15f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer psRenderer = vfxObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = 24;
    }

    private int SelectNextAttackType()
    {
        int chosen = Random.value < 0.55f ? 0 : 1;
        if (chosen == lastAttackType)
        {
            consecutiveSameAttackCount++;
            if (consecutiveSameAttackCount >= 2)
            {
                chosen = chosen == 0 ? 1 : 0;
                consecutiveSameAttackCount = 0;
            }
        }
        else
        {
            consecutiveSameAttackCount = 0;
        }

        lastAttackType = chosen;
        return chosen;
    }

    private IEnumerator FireballVolleyRoutine()
    {
        int count = Mathf.Max(1, fireballCount);
        for (int i = 0; i < count; i++)
        {
            if (isExploding || (actionHandler != null && actionHandler.IsDead)) yield break;

            if (monsterAnimator != null)
            {
                UpdateFacingTowardPlayer();
                monsterAnimator.TriggerAttack();
            }

            SpawnSingleFireball(i, count);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(fireballInterval);
            }
        }
    }

    private void SpawnSingleFireball(int volleyIndex, int totalCount)
    {
        Vector3 spawnOrigin = bodyCollider != null
            ? bodyCollider.bounds.center
            : transform.position + Vector3.up * 0.5f;

        Vector2 aimTarget = (Vector2)spawnOrigin + Vector2.left * 5f;
        if (player != null)
        {
            Collider2D playerCol = player.GetComponent<Collider2D>();
            aimTarget = playerCol != null
                ? (Vector2)playerCol.bounds.center
                : (Vector2)player.transform.position + Vector2.up * 0.65f;
        }

        Vector2 baseDir = (aimTarget - (Vector2)spawnOrigin).normalized;
        if (baseDir.sqrMagnitude < 0.0001f)
        {
            baseDir = Vector2.left;
        }

        float centerOffset = (totalCount - 1) * 0.5f;
        float angleOffset = (volleyIndex - centerOffset) * fireballSpreadDegrees + Random.Range(-1.5f, 1.5f);
        Vector2 launchDir = RotateVector(baseDir, angleOffset);

        Vector3 spawnPos = spawnOrigin + (Vector3)(launchDir * 0.7f);
        GameObject fireballObj = new GameObject("BossFireball");
        fireballObj.transform.position = spawnPos;

        BossFireball fireball = fireballObj.AddComponent<BossFireball>();
        fireball.Initialize(
            actionHandler,
            launchDir,
            fireballSpeed,
            fireballLifetime,
            fireballRadius,
            fireballDamage,
            fireballKnockback,
            projectileObstacleLayers
        );
    }

    private IEnumerator GroundFireBehindPlayerRoutine()
    {
        if (player == null) yield break;

        if (monsterAnimator != null)
        {
            UpdateFacingTowardPlayer();
            monsterAnimator.TriggerAttack();
        }

        SoundManager.PlayAt(SfxId.BossRoar, transform.position, 0.48f, 1.18f, 0.65f);

        // Wait briefly into the attack animation windup before igniting the ground telegraph
        yield return new WaitForSeconds(0.18f);

        if (isExploding || player == null || (actionHandler != null && actionHandler.IsDead)) yield break;

        // SPUM player faces right when localScale.x < 0 and left when localScale.x > 0
        float playerFacingX = player.transform.localScale.x < 0f ? 1f : -1f;
        float behindDirX = -playerFacingX;

        float minGroundX = arenaMinX - 1.5f;
        float maxGroundX = arenaMaxX + 1.5f;
        float targetX = Mathf.Clamp(
            player.transform.position.x + behindDirX * groundFireBehindDistance,
            minGroundX,
            maxGroundX
        );

        float groundY = ResolveGroundY(targetX, player.transform.position.y + 1.5f);

        GameObject hazardObj = new GameObject("FireGroundHazard");
        hazardObj.transform.position = new Vector3(targetX, groundY, 0f);

        FireGroundHazard hazard = hazardObj.AddComponent<FireGroundHazard>();
        hazard.Initialize(
            actionHandler,
            groundFireWidth,
            groundFireTelegraphDuration,
            groundFireBurnDuration,
            groundFireDamage,
            groundFireKnockback,
            groundFireDamageTickInterval
        );

        CleanupNullHazards();
        activeHazards.Add(hazard);
    }

    private float ResolveGroundY(float worldX, float startY)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(worldX, startY), Vector2.down, 24f, ~0);
        float bestDist = float.MaxValue;
        float resolvedY = groundFallbackY;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit2D hit = hits[i];
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (player != null && hit.collider.transform.IsChildOf(player.transform)) continue;
            if (hit.collider.GetComponentInParent<BossFireball>() != null) continue;
            if (hit.collider.GetComponentInParent<FireGroundHazard>() != null) continue;

            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                resolvedY = hit.point.y;
                found = true;
            }
        }

        return found ? resolvedY : groundFallbackY;
    }

    private void CleanupNullHazards()
    {
        for (int i = activeHazards.Count - 1; i >= 0; i--)
        {
            if (activeHazards[i] == null)
            {
                activeHazards.RemoveAt(i);
            }
        }
    }

    private void HandleDamage(int amount, int remainingHealth)
    {
        if (isExploding) return;

        if (bossBarUI != null && actionHandler != null)
        {
            bossBarUI.UpdateHealth(remainingHealth, actionHandler.maxHealth);
        }

        if (actionHandler == null || !actionHandler.IsDead)
        {
            SoundManager.PlayAt(SfxId.EnemyHit, transform.position, 0.85f, 0.78f, 0.55f);
            SoundManager.PlayAt(SfxId.FireImpact, transform.position, 0.55f, 1.12f, 0.6f);

            if (monsterAnimator != null && !isFireballTravel)
            {
                monsterAnimator.TriggerDamage();
            }

            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
            }
            flashCoroutine = StartCoroutine(DamageFlashRoutine());
        }
    }

    private IEnumerator DamageFlashRoutine()
    {
        ResolveMainSpriteRenderer();
        if (sprMain != null)
        {
            sprMain.color = damageFlashColor;
        }

        yield return new WaitForSeconds(damageFlashDuration);

        if (!isExploding)
        {
            ApplyBossTint();
        }
        flashCoroutine = null;
    }

    private void HandleDeath()
    {
        if (isExploding) return;
        isExploding = true;

        StopFireAuraLoop();
        SoundManager.Play(SfxId.BossRoar, 0.95f, 0.82f);
        SoundManager.Play(SfxId.DeathLaserCharge, 0.78f, 0.95f);

        if (attackLoopCoroutine != null)
        {
            StopCoroutine(attackLoopCoroutine);
            attackLoopCoroutine = null;
        }
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        // Reappear visibly from fireball travel form for the death explosion
        SetFireballTravelForm(false, spawnBurst: false);

        // Stop any Cheeto rain spawners in the scene
        CheetoRain[] cheetoRains = FindObjectsByType<CheetoRain>(FindObjectsSortMode.None);
        for (int i = 0; i < cheetoRains.Length; i++)
        {
            if (cheetoRains[i] != null)
            {
                cheetoRains[i].enabled = false;
            }
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (bossBarUI != null)
        {
            bossBarUI.UpdateHealth(0, actionHandler != null ? actionHandler.maxHealth : 1);
            bossBarUI.Hide(0.4f);
        }
        else
        {
            BossHealthBarUI.HideActive();
        }

        for (int i = 0; i < activeHazards.Count; i++)
        {
            if (activeHazards[i] != null)
            {
                activeHazards[i].ExtinguishEarly();
            }
        }
        activeHazards.Clear();

        if (monsterAnimator != null)
        {
            monsterAnimator.StopLoop();
            monsterAnimator.TriggerDamage();
        }

        StartCoroutine(DeathExplosionRoutine());
    }

    private IEnumerator DeathExplosionRoutine()
    {
        ResolveMainSpriteRenderer();
        Vector3 startPos = transform.position;
        float elapsed = 0f;
        float nextSparkTime = 0f;
        float nextSparkSfxTime = 0f;

        while (elapsed < deathBuildupDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, deathBuildupDuration));

            // Escalating squish, swell, and tremor before detonation
            float wave = Mathf.Sin(elapsed * Mathf.Lerp(22f, 52f, p));
            float stretch = Mathf.Lerp(0.16f, 0.36f, p) * wave;
            float swell = Mathf.Lerp(1f, 1.38f, p * p);
            transform.localScale = new Vector3(
                baseScale.x * swell * (1f + stretch),
                baseScale.y * swell * (1f - stretch * 0.85f),
                baseScale.z
            );

            Vector2 jitter = Random.insideUnitCircle * Mathf.Lerp(0.04f, 0.16f, p);
            transform.position = startPos + (Vector3)jitter;

            if (sprMain != null)
            {
                bool whiteHot = Mathf.Sin(elapsed * 55f) > 0f;
                sprMain.color = whiteHot
                    ? new Color(1f, 0.96f, 0.72f, 1f)
                    : new Color(1f, 0.25f, 0.04f, 1f);
            }

            if (elapsed >= nextSparkTime)
            {
                nextSparkTime = elapsed + 0.045f;
                if (elapsed >= nextSparkSfxTime)
                {
                    nextSparkSfxTime = elapsed + 0.14f;
                    SoundManager.PlayAt(SfxId.FireImpact, transform.position, 0.55f, Mathf.Lerp(0.95f, 1.45f, p), 0.5f);
                }
                SpawnExplosionParticle(
                    transform.position + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.5f, 0.9f), 0f),
                    Random.insideUnitCircle * Random.Range(2.5f, 5.5f),
                    Random.Range(0.28f, 0.55f),
                    0.35f,
                    Random.value > 0.4f ? new Color(1f, 0.88f, 0.35f, 0.98f) : new Color(1f, 0.36f, 0.06f, 0.95f),
                    24
                );
            }

            yield return null;
        }

        Vector3 explosionCenter = bodyCollider != null ? bodyCollider.bounds.center : startPos + Vector3.up * 0.4f;
        SoundManager.Play(SfxId.BossDeathExplosion, 1f, 1f);
        SpawnBossExplosionVFX(explosionCenter);

        Camera cam = Camera.main;
        if (cam != null)
        {
            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow != null)
            {
                follow.Shake(explosionShakeDuration, explosionShakeMagnitude);
            }
        }

        if (dropWeapon != null)
        {
            float dropGroundY = ResolveGroundY(explosionCenter.x, explosionCenter.y);
            Vector3 dropPos = new Vector3(
                Mathf.Clamp(explosionCenter.x, arenaMinX, arenaMaxX),
                dropGroundY + 0.65f,
                0f
            );
            WeaponPickup.Spawn(dropWeapon, dropPos, autoEquipDrop, dropDisplayName);
            SoundManager.Play(SfxId.ChestOpen, 0.85f, 1.08f);
        }

        Destroy(gameObject);
    }

    private void SpawnBossExplosionVFX(Vector3 center)
    {
        // Primary white-hot flash core
        SpawnExplosionParticle(center, Vector2.zero, 4.2f, 0.22f, new Color(1f, 0.98f, 0.82f, 1f), 28);
        // Secondary fiery halo flash
        SpawnExplosionParticle(center, Vector2.zero, 5.6f, 0.3f, new Color(1f, 0.45f, 0.08f, 0.85f), 26);

        int burstCount = 44;
        for (int i = 0; i < burstCount; i++)
        {
            float angle = (i / (float)burstCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
            float speed = Random.Range(4.5f, 18.5f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            Color c;
            int order;
            int bucket = i % 4;
            if (bucket == 0)
            {
                c = new Color(1f, 0.95f, 0.45f, 1f);
                order = 27;
            }
            else if (bucket == 1)
            {
                c = new Color(1f, 0.42f, 0.08f, 0.96f);
                order = 26;
            }
            else if (bucket == 2)
            {
                c = new Color(0.92f, 0.14f, 0.05f, 0.95f);
                order = 25;
            }
            else
            {
                c = new Color(0.28f, 0.22f, 0.22f, 0.85f);
                order = 24;
            }

            SpawnExplosionParticle(
                center + (Vector3)(Random.insideUnitCircle * 0.45f),
                vel,
                Random.Range(0.45f, 1.25f),
                Random.Range(0.32f, 0.68f),
                c,
                order
            );
        }
    }

    private void SpawnExplosionParticle(Vector3 pos, Vector2 velocity, float worldSize, float life, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject("BossExplosionParticle");
        obj.transform.position = pos;
        float s = worldSize / 0.3333f;
        obj.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = WaterProjectile.GetSharedWaterSprite();
        sr.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        ExplosionParticleMotion motion = obj.AddComponent<ExplosionParticleMotion>();
        motion.velocity = velocity;
        motion.lifetime = life;
        motion.startScale = obj.transform.localScale;
        motion.startColor = color;
    }

    private static Vector2 RotateVector(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.6f);
        Vector3 minCorner = new Vector3(arenaMinX, flyMinY, 0f);
        Vector3 maxCorner = new Vector3(arenaMaxX, flyMaxY, 0f);
        Vector3 center = (minCorner + maxCorner) * 0.5f;
        Vector3 size = new Vector3(Mathf.Abs(arenaMaxX - arenaMinX), Mathf.Abs(flyMaxY - flyMinY), 0.1f);
        Gizmos.DrawWireCube(center, size);
    }

    private class ExplosionParticleMotion : MonoBehaviour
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
            float t = Mathf.Clamp01(age / Mathf.Max(0.01f, lifetime));

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= Mathf.Max(0f, 1f - 3.2f * Time.deltaTime);

            float scale = Mathf.Lerp(1f, 0.15f, t);
            transform.localScale = startScale * scale;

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
