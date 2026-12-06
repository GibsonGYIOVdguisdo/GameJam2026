using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CharacterActionHandler : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 3;
    public int health = 3;
    public float invulnerabilityDuration = 0.25f;
    public bool isInvincible = false;

    [Header("Weapons")]
    public List<Weapon> weapons = new List<Weapon>();
    public int startingWeaponIndex = 0;
    public Transform weaponHandSlot;
    public Transform attackPoint;
    public LayerMask targetLayers = ~0;

    [Header("Death")]
    public bool destroyOnDeath = false;
    public float destroyDelay = 2f;

    [Header("Pixel Blood")]
    public bool spawnBloodOnDamage = true;
    public bool spawnBloodOnDeath = true;
    public Color bloodColor = new Color(0.8f, 0.08f, 0.08f, 1f);
    public Vector2 bloodSpawnOffset = new Vector2(0f, 0.5f);
    public int damageBloodCount = 12;
    public int deathBloodCount = 28;
    public float bloodPixelSize = 0.06f;
    public bool bleedAfterDeath = false;
    public float postDeathBleedInterval = 0.25f;
    public int postDeathBleedCount = 6;
    public bool bleedWhenHitWhileDead = true;
    public int deadHitBloodCount = 16;

    static Material sharedBloodMaterial;

    [Header("Contact Damage")]
    public bool damageOnContact = false;
    public bool onlyDamagePlayer = true;
    public int contactDamage = 1;
    public Vector2 contactKnockback = new Vector2(4f, 2f);
    public float contactDamageCooldown = 0.5f;

    [Header("Non-SPUM Settings")]
    public bool defaultFacingLeft = false;
    public Vector3 fallbackHandOffset = new Vector3(0.35f, 0.2f, 0f);
    public string attackTrigger = "Attack";
    public string damageTrigger = "Damage";
    public string deathTrigger = "Death";

    [Header("Inspector Events")]
    public UnityEvent onAttackEvent;
    public UnityEvent<int> onDamageEvent;
    public UnityEvent onDeathEvent;

    public event Action<Weapon> OnAttack;
    public event Action<Weapon> OnWeaponChanged;
    public event Action<int, int> OnDamage;
    public event Action<Vector2?, Vector2> OnDeadHit;
    public event Action OnDeath;

    public Weapon CurrentWeapon { get; private set; }
    public int CurrentWeaponIndex { get; private set; } = -1;
    public bool IsDead { get; private set; }
    public bool CanAttack => !IsDead && Time.time >= nextAttackTime;
    public Vector2 LastKnockback { get; private set; }

    SPUM_Prefabs spumPrefabs;
    Animator genericAnimator;
    MonsterGirlAnimator monsterGirlAnimator;
    SpriteRenderer characterSpriteRenderer;
    Rigidbody2D rb;
    SPUMMoveAnimationHandler moveAnimHandler;

    SpriteRenderer handSpriteRenderer;
    Vector3 defaultHandLocalPos;
    Quaternion defaultHandLocalRot;
    Vector3 defaultHandLocalScale;
    int defaultHandSortingOrder;
    GameObject activeWeaponVisual;
    Vector3 activePrefabOriginalScale;
    float activePrefabMaxDim;

    float nextAttackTime;
    float invulnerableUntil;
    float nextContactDamageTime;
    Vector2? lastHitPoint;
    bool hasInitializedWeapons;

    void Awake()
    {
        spumPrefabs = GetComponent<SPUM_Prefabs>();
        genericAnimator = GetComponent<Animator>();
        if (genericAnimator == null)
        {
            genericAnimator = GetComponentInChildren<Animator>();
        }
        monsterGirlAnimator = GetComponent<MonsterGirlAnimator>();
        characterSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        moveAnimHandler = GetComponent<SPUMMoveAnimationHandler>();
        health = Mathf.Clamp(health, 0, maxHealth);

        ResolveWeaponHandSlot();
    }

    void Start()
    {
        if (spumPrefabs != null && spumPrefabs.OverrideController == null)
        {
            if (!spumPrefabs.allListsHaveItemsExist() && spumPrefabs.spumPackages.Count > 0)
            {
                spumPrefabs.PopulateAnimationLists();
            }
            spumPrefabs.OverrideControllerInit();
        }

        if (weapons != null && weapons.Count > 0)
        {
            int index = Mathf.Clamp(startingWeaponIndex, 0, weapons.Count - 1);
            EquipWeapon(index);
        }
        else
        {
            UnequipWeapon();
        }
        hasInitializedWeapons = true;
    }

    void OnDestroy()
    {
        if (CurrentWeapon != null)
        {
            CurrentWeapon.OnVisualChanged -= HandleCurrentWeaponVisualChanged;
        }
    }

    public void EquipWeapon(int weaponIndex)
    {
        if (weapons == null || weaponIndex < 0 || weaponIndex >= weapons.Count) return;

        CurrentWeaponIndex = weaponIndex;
        SetCurrentWeapon(weapons[weaponIndex]);
    }

    public void EquipWeapon(string weaponName)
    {
        if (weapons == null || string.IsNullOrEmpty(weaponName)) return;

        int index = weapons.FindIndex(w => w != null && w.weaponName == weaponName);
        if (index >= 0)
        {
            EquipWeapon(index);
        }
    }

    public void EquipWeapon(Weapon weapon)
    {
        if (weapon == null)
        {
            UnequipWeapon();
            return;
        }

        CurrentWeaponIndex = weapons != null ? weapons.IndexOf(weapon) : -1;
        SetCurrentWeapon(weapon);
    }

    public void NextWeapon()
    {
        if (weapons == null || weapons.Count == 0) return;
        int nextIndex = (CurrentWeaponIndex + 1) % weapons.Count;
        EquipWeapon(nextIndex);
    }

    public void PreviousWeapon()
    {
        if (weapons == null || weapons.Count == 0) return;
        int prevIndex = CurrentWeaponIndex <= 0 ? weapons.Count - 1 : CurrentWeaponIndex - 1;
        EquipWeapon(prevIndex);
    }

    public void UnequipWeapon()
    {
        if (CurrentWeapon != null)
        {
            CurrentWeapon.OnVisualChanged -= HandleCurrentWeaponVisualChanged;
        }

        CurrentWeaponIndex = -1;
        CurrentWeapon = null;
        ClearWeaponVisual();
        OnWeaponChanged?.Invoke(null);
    }

    public void Attack()
    {
        Attack(CurrentWeapon);
    }

    public void Attack(int weaponIndex)
    {
        if (weapons == null || weaponIndex < 0 || weaponIndex >= weapons.Count) return;
        Attack(weapons[weaponIndex]);
    }

    public void Attack(string weaponName)
    {
        if (weapons == null || string.IsNullOrEmpty(weaponName)) return;

        Weapon weapon = weapons.Find(w => w != null && w.weaponName == weaponName);
        if (weapon != null)
        {
            Attack(weapon);
        }
    }

    public void Attack(Weapon weapon)
    {
        if (weapon == null || !CanAttack) return;

        nextAttackTime = Time.time + weapon.cooldown;

        PlayAttackAnimation(weapon);

        Vector2 origin = GetAttackOrigin(weapon);
        float facingDir = GetFacingDirection();

        weapon.ExecuteAttack(this, origin, facingDir, targetLayers);

        OnAttack?.Invoke(weapon);
        onAttackEvent?.Invoke();
    }

    public void Damage(int amount = 1, Vector2 knockback = default, Vector2? hitPoint = null)
    {
        if (IsDead)
        {
            if (amount > 0 && Time.time >= invulnerableUntil)
            {
                invulnerableUntil = Time.time + 0.05f;
                if (bleedWhenHitWhileDead)
                {
                    SpawnPixelBlood(deadHitBloodCount, 1.15f, hitPoint);
                }
                OnDeadHit?.Invoke(hitPoint, knockback);
            }
            return;
        }

        if (amount <= 0 || isInvincible || Time.time < invulnerableUntil) return;

        lastHitPoint = hitPoint;
        LastKnockback = knockback;
        health = Mathf.Max(0, health - amount);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        if (knockback != Vector2.zero)
        {
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(knockback.x, rb.linearVelocity.y + knockback.y);
            }
            else
            {
                transform.position += new Vector3(knockback.x * 0.05f, 0f, 0f);
            }
        }

        OnDamage?.Invoke(amount, health);
        onDamageEvent?.Invoke(amount);

        if (health <= 0)
        {
            Die();
            return;
        }

        if (GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.Hurt);
        }
        else
        {
            SoundManager.PlayAt(SfxId.EnemyHit, transform.position);
        }

        if (spawnBloodOnDamage)
        {
            SpawnPixelBlood(damageBloodCount, 1f, hitPoint);
        }

        if (spumPrefabs != null && spumPrefabs.DAMAGED_List.Count > 0)
        {
            spumPrefabs.PlayAnimation(PlayerState.DAMAGED, 0);
        }
        else if (spumPrefabs == null)
        {
            PlayNonSpumDamageAnimation();
        }
    }

    public void ApplyKnockback(Vector2 knockback, Vector2? hitPoint = null)
    {
        if (knockback == Vector2.zero) return;

        if (IsDead)
        {
            OnDeadHit?.Invoke(hitPoint, knockback);
            return;
        }

        if (isInvincible) return;

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(knockback.x, rb.linearVelocity.y + knockback.y);
        }
        else
        {
            transform.position += new Vector3(knockback.x * 0.05f, 0f, 0f);
        }
    }

    public void Die()
    {
        if (IsDead) return;

        IsDead = true;
        health = 0;

        if (spawnBloodOnDeath)
        {
            SpawnPixelBlood(deathBloodCount, 1.35f, lastHitPoint);
        }

        if (bleedAfterDeath)
        {
            StartCoroutine(PostDeathBleedRoutine());
        }

        if (moveAnimHandler != null)
        {
            moveAnimHandler.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (spumPrefabs != null)
        {
            if (spumPrefabs.DEATH_List.Count > 0)
            {
                spumPrefabs.PlayAnimation(PlayerState.DEATH, 0);
            }
            else if (spumPrefabs.DAMAGED_List.Count > 0)
            {
                spumPrefabs.PlayAnimation(PlayerState.DAMAGED, 0);
            }
        }
        else
        {
            PlayNonSpumDeathAnimation();
        }

        OnDeath?.Invoke();
        onDeathEvent?.Invoke();

        if (GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.Death);
        }
        else
        {
            SoundManager.PlayAt(SfxId.EnemyDeath, transform.position);
        }

        if (destroyOnDeath)
        {
            Destroy(gameObject, destroyDelay);
        }
    }

    void SetCurrentWeapon(Weapon weapon)
    {
        Weapon previousWeapon = CurrentWeapon;
        if (CurrentWeapon != null)
        {
            CurrentWeapon.OnVisualChanged -= HandleCurrentWeaponVisualChanged;
        }

        CurrentWeapon = weapon;
        if (CurrentWeapon != null)
        {
            CurrentWeapon.OnVisualChanged += HandleCurrentWeaponVisualChanged;
        }

        UpdateWeaponVisual(weapon);
        OnWeaponChanged?.Invoke(weapon);

        if (hasInitializedWeapons && weapon != null && weapon != previousWeapon && GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.WeaponPickup, 0.5f, 1.1f);
        }
    }

    void HandleCurrentWeaponVisualChanged()
    {
        if (CurrentWeapon == null || weaponHandSlot == null) return;
        ApplyWeaponVisualTransform(CurrentWeapon);
    }

    void ResolveWeaponHandSlot()
    {
        if (weaponHandSlot == null)
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in children)
            {
                if (t.name == "R_Weapon")
                {
                    weaponHandSlot = t;
                    break;
                }
            }

            if (weaponHandSlot == null)
            {
                foreach (Transform t in children)
                {
                    if (t.name == "L_Weapon")
                    {
                        weaponHandSlot = t;
                        break;
                    }
                }
            }

            if (weaponHandSlot == null)
            {
                GameObject fallbackSlot = new GameObject("WeaponHandSlot");
                fallbackSlot.transform.SetParent(transform, false);
                fallbackSlot.transform.localPosition = fallbackHandOffset;
                weaponHandSlot = fallbackSlot.transform;

                SpriteRenderer sr = fallbackSlot.AddComponent<SpriteRenderer>();
                if (characterSpriteRenderer != null)
                {
                    sr.sortingLayerID = characterSpriteRenderer.sortingLayerID;
                    sr.sortingOrder = characterSpriteRenderer.sortingOrder + 1;
                }
                sr.enabled = false;
            }
        }

        if (weaponHandSlot != null)
        {
            handSpriteRenderer = weaponHandSlot.GetComponent<SpriteRenderer>();
            defaultHandLocalPos = weaponHandSlot.localPosition;
            defaultHandLocalRot = weaponHandSlot.localRotation;
            defaultHandLocalScale = weaponHandSlot.localScale;
            if (handSpriteRenderer != null)
            {
                defaultHandSortingOrder = handSpriteRenderer.sortingOrder;
            }
            else if (characterSpriteRenderer != null)
            {
                defaultHandSortingOrder = characterSpriteRenderer.sortingOrder + 1;
            }
        }
    }

    void ClearWeaponVisual()
    {
        if (activeWeaponVisual != null)
        {
            Destroy(activeWeaponVisual);
            activeWeaponVisual = null;
        }
        activePrefabOriginalScale = Vector3.one;
        activePrefabMaxDim = 0f;

        if (weaponHandSlot != null)
        {
            weaponHandSlot.localPosition = defaultHandLocalPos;
            weaponHandSlot.localRotation = defaultHandLocalRot;
            weaponHandSlot.localScale = defaultHandLocalScale;
        }

        if (handSpriteRenderer != null)
        {
            handSpriteRenderer.sprite = null;
            handSpriteRenderer.sortingOrder = defaultHandSortingOrder;
            handSpriteRenderer.enabled = false;
        }
    }

    void UpdateWeaponVisual(Weapon weapon)
    {
        ClearWeaponVisual();

        if (weapon == null || weaponHandSlot == null) return;

        bool hasPrefab = weapon.weaponPrefab != null;
        bool hasSprite = weapon.weaponSprite != null;
        if (!hasPrefab && !hasSprite) return;

        // Ensure SPUM's P_Weapon parent and R_Weapon slot are active even if disabled on the prefab/scene
        if (weaponHandSlot.parent != null && !weaponHandSlot.parent.gameObject.activeSelf)
        {
            weaponHandSlot.parent.gameObject.SetActive(true);
        }
        if (!weaponHandSlot.gameObject.activeSelf)
        {
            weaponHandSlot.gameObject.SetActive(true);
        }

        if (hasPrefab)
        {
            GameObject instance = Instantiate(weapon.weaponPrefab, Vector3.zero, Quaternion.identity);
            activePrefabOriginalScale = instance.transform.localScale;
            activePrefabMaxDim = GetMaxSpriteDimension(instance);

            instance.transform.SetParent(weaponHandSlot, false);

            SpriteRenderer referenceRenderer = handSpriteRenderer != null ? handSpriteRenderer : characterSpriteRenderer;
            if (referenceRenderer != null)
            {
                foreach (SpriteRenderer sr in instance.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sortingLayerID = referenceRenderer.sortingLayerID;
                    sr.sortingOrder += weapon.sortingOrderOffset;
                }
            }

            activeWeaponVisual = instance;
            ApplyWeaponVisualTransform(weapon);
        }
        else if (hasSprite)
        {
            if (handSpriteRenderer == null)
            {
                handSpriteRenderer = weaponHandSlot.gameObject.AddComponent<SpriteRenderer>();
                if (characterSpriteRenderer != null)
                {
                    handSpriteRenderer.sortingLayerID = characterSpriteRenderer.sortingLayerID;
                    defaultHandSortingOrder = characterSpriteRenderer.sortingOrder + 1;
                }
            }
            handSpriteRenderer.sprite = weapon.weaponSprite;
            handSpriteRenderer.enabled = true;
            ApplyWeaponVisualTransform(weapon);
        }
    }

    void ApplyWeaponVisualTransform(Weapon weapon)
    {
        if (weapon == null || weaponHandSlot == null) return;

        if (activeWeaponVisual != null)
        {
            Vector3 baseScale = activePrefabOriginalScale;
            if (weapon.autoFitVisualSize && weapon.targetVisualSize > 0f && activePrefabMaxDim > 0.0001f)
            {
                float scaleFactor = weapon.targetVisualSize / activePrefabMaxDim;
                baseScale = new Vector3(baseScale.x * scaleFactor, baseScale.y * scaleFactor, baseScale.z);
            }

            activeWeaponVisual.transform.localPosition = weapon.visualPositionOffset;
            activeWeaponVisual.transform.localRotation = Quaternion.Euler(0f, 0f, weapon.visualRotationOffset);
            activeWeaponVisual.transform.localScale = Vector3.Scale(baseScale, weapon.visualScale);
        }
        else if (weapon.weaponSprite != null && handSpriteRenderer != null)
        {
            Vector3 baseScale = defaultHandLocalScale;
            if (weapon.autoFitVisualSize && weapon.targetVisualSize > 0f)
            {
                Vector3 size = weapon.weaponSprite.bounds.size;
                float maxDim = Mathf.Max(size.x, size.y);
                if (maxDim > 0.0001f)
                {
                    float scaleFactor = weapon.targetVisualSize / maxDim;
                    baseScale = new Vector3(baseScale.x * scaleFactor, baseScale.y * scaleFactor, baseScale.z);
                }
            }

            weaponHandSlot.localPosition = defaultHandLocalPos + weapon.visualPositionOffset;
            weaponHandSlot.localRotation = defaultHandLocalRot * Quaternion.Euler(0f, 0f, weapon.visualRotationOffset);
            weaponHandSlot.localScale = Vector3.Scale(baseScale, weapon.visualScale);
            handSpriteRenderer.sortingOrder = defaultHandSortingOrder + weapon.sortingOrderOffset;
        }
    }

    float GetMaxSpriteDimension(GameObject root)
    {
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(false);
        if (renderers.Length == 0) return 0f;

        bool hasBounds = false;
        Bounds combined = default;
        foreach (SpriteRenderer sr in renderers)
        {
            if (sr.sprite == null) continue;
            if (!hasBounds)
            {
                combined = sr.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(sr.bounds);
            }
        }

        return hasBounds ? Mathf.Max(combined.size.x, combined.size.y) : 0f;
    }

    void PlayAttackAnimation(Weapon weapon)
    {
        if (spumPrefabs != null)
        {
            string stateKey = weapon.animationState.ToString();
            if (spumPrefabs.StateAnimationPairs.TryGetValue(stateKey, out List<AnimationClip> clips) &&
                clips != null && clips.Count > 0)
            {
                int idx = Mathf.Clamp(weapon.animationIndex, 0, clips.Count - 1);
                spumPrefabs.PlayAnimation(weapon.animationState, idx);
            }
            return;
        }

        if (monsterGirlAnimator != null)
        {
            monsterGirlAnimator.TriggerAttack();
            return;
        }

        TrySetAnimatorTrigger(attackTrigger);
    }

    void PlayNonSpumDamageAnimation()
    {
        if (monsterGirlAnimator != null)
        {
            if (OnDamage == null)
            {
                monsterGirlAnimator.TriggerDamage();
            }
            return;
        }

        TrySetAnimatorTrigger(damageTrigger);
    }

    void PlayNonSpumDeathAnimation()
    {
        if (monsterGirlAnimator != null)
        {
            if (OnDeath == null)
            {
                monsterGirlAnimator.StopLoop();
                monsterGirlAnimator.TriggerDamage();
            }
            return;
        }

        if (!TrySetAnimatorTrigger(deathTrigger))
        {
            TrySetAnimatorTrigger(damageTrigger);
        }
    }

    bool TrySetAnimatorTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName) || genericAnimator == null || genericAnimator.runtimeAnimatorController == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter param in genericAnimator.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Trigger && param.name == triggerName)
            {
                genericAnimator.SetTrigger(triggerName);
                return true;
            }
        }

        return false;
    }

    float GetFacingDirection()
    {
        if (spumPrefabs != null)
        {
            // SPUM sprites face left when localScale.x > 0 and right when localScale.x < 0
            return transform.localScale.x < 0f ? 1f : -1f;
        }

        if (monsterGirlAnimator != null)
        {
            switch (monsterGirlAnimator.facing)
            {
                case MonsterGirlDirection.Left:
                case MonsterGirlDirection.DownLeft:
                case MonsterGirlDirection.UpLeft:
                    return -1f;
                case MonsterGirlDirection.Right:
                case MonsterGirlDirection.DownRight:
                case MonsterGirlDirection.UpRight:
                    return 1f;
            }
        }

        float dir = transform.localScale.x < 0f ? -1f : 1f;
        if (characterSpriteRenderer != null && characterSpriteRenderer.flipX)
        {
            dir = -dir;
        }
        if (defaultFacingLeft)
        {
            dir = -dir;
        }
        return dir;
    }

    Vector2 GetAttackOrigin(Weapon weapon)
    {
        if (attackPoint != null)
        {
            return attackPoint.position;
        }

        float facingDir = GetFacingDirection();
        return (Vector2)transform.position + new Vector2(facingDir * weapon.offset.x, weapon.offset.y);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null) return;
        Vector2? hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2?)null;
        TryDealContactDamage(collision.collider, hitPoint);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision == null) return;
        Vector2? hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2?)null;
        TryDealContactDamage(collision.collider, hitPoint);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        TryDealContactDamage(other, other.ClosestPoint(transform.position));
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other == null) return;
        TryDealContactDamage(other, other.ClosestPoint(transform.position));
    }

    void TryDealContactDamage(Collider2D other, Vector2? hitPoint)
    {
        if (!damageOnContact || IsDead || other == null || Time.time < nextContactDamageTime) return;

        CharacterActionHandler target = other.GetComponentInParent<CharacterActionHandler>();
        if (target == null || target == this || target.IsDead) return;

        if (onlyDamagePlayer)
        {
            if (target.GetComponentInParent<PlayerController>() == null) return;
        }
        else
        {
            if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;
        }

        float dirX = target.transform.position.x >= transform.position.x ? 1f : -1f;
        nextContactDamageTime = Time.time + contactDamageCooldown;
        target.Damage(contactDamage, new Vector2(dirX * contactKnockback.x, contactKnockback.y), hitPoint);
    }

    void OnDrawGizmosSelected()
    {
        float facingDir = GetFacingDirection();

        if (CurrentWeapon != null)
        {
            Gizmos.color = Color.red;
            CurrentWeapon.DrawGizmos(GetAttackOrigin(CurrentWeapon), facingDir);
            return;
        }

        if (weapons == null) return;

        Gizmos.color = Color.red;
        foreach (Weapon weapon in weapons)
        {
            if (weapon == null) continue;
            weapon.DrawGizmos(GetAttackOrigin(weapon), facingDir);
        }
    }

    public void SpawnPixelBlood(int count, float speedMultiplier = 1f, Vector2? worldPosition = null, bool sprayUpwards = false)
    {
        if (count <= 0) return;

        Vector3 spawnPos = worldPosition.HasValue
            ? new Vector3(worldPosition.Value.x, worldPosition.Value.y, transform.position.z)
            : transform.position + (Vector3)bloodSpawnOffset;

        GameObject bloodObj = new GameObject("PixelBlood");
        bloodObj.transform.position = spawnPos;
        if (sprayUpwards)
        {
            bloodObj.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        ParticleSystem ps = bloodObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = sprayUpwards
            ? new ParticleSystem.MinMaxCurve(3.2f * speedMultiplier, 6.2f * speedMultiplier)
            : new ParticleSystem.MinMaxCurve(1.8f * speedMultiplier, 4.5f * speedMultiplier);
        main.startSize = new ParticleSystem.MinMaxCurve(bloodPixelSize * 0.75f, bloodPixelSize * 1.5f);
        main.startColor = bloodColor;
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        if (sprayUpwards)
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.12f;
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
        }

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer psRenderer = bloodObj.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = GetSharedBloodMaterial();
        psRenderer.sortingOrder = 15;

        ps.Play();
        ps.Emit(count);
    }

    IEnumerator PostDeathBleedRoutine()
    {
        float interval = Mathf.Max(0.05f, postDeathBleedInterval);
        WaitForSeconds wait = new WaitForSeconds(interval);

        while (true)
        {
            yield return wait;
            SpawnPixelBlood(postDeathBleedCount, 0.85f);
        }
    }

    static Material GetSharedBloodMaterial()
    {
        if (sharedBloodMaterial != null) return sharedBloodMaterial;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        Shader shader = Shader.Find("Sprites/Default");
        sharedBloodMaterial = new Material(shader);
        sharedBloodMaterial.mainTexture = tex;
        return sharedBloodMaterial;
    }
}
