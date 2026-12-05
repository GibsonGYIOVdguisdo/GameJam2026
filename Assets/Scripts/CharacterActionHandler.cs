using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CharacterActionHandler : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 3;
    public int health = 3;
    public float invulnerabilityDuration = 0.25f;

    [Header("Weapons")]
    public List<Weapon> weapons = new List<Weapon>();
    public int startingWeaponIndex = 0;
    public Transform weaponHandSlot;
    public Transform attackPoint;
    public LayerMask targetLayers = ~0;

    [Header("Death")]
    public bool destroyOnDeath = false;
    public float destroyDelay = 2f;

    [Header("Inspector Events")]
    public UnityEvent onAttackEvent;
    public UnityEvent<int> onDamageEvent;
    public UnityEvent onDeathEvent;

    public event Action<Weapon> OnAttack;
    public event Action<Weapon> OnWeaponChanged;
    public event Action<int, int> OnDamage;
    public event Action OnDeath;

    public Weapon CurrentWeapon { get; private set; }
    public int CurrentWeaponIndex { get; private set; } = -1;
    public bool IsDead { get; private set; }
    public bool CanAttack => !IsDead && Time.time >= nextAttackTime;

    SPUM_Prefabs spumPrefabs;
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

    void Awake()
    {
        spumPrefabs = GetComponent<SPUM_Prefabs>();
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

    public void Damage(int amount = 1, Vector2 knockback = default)
    {
        if (IsDead || amount <= 0 || Time.time < invulnerableUntil) return;

        health = Mathf.Max(0, health - amount);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        if (rb != null && knockback != Vector2.zero)
        {
            rb.linearVelocity = new Vector2(knockback.x, rb.linearVelocity.y + knockback.y);
        }

        OnDamage?.Invoke(amount, health);
        onDamageEvent?.Invoke(amount);

        if (health <= 0)
        {
            Die();
            return;
        }

        if (spumPrefabs != null && spumPrefabs.DAMAGED_List.Count > 0)
        {
            spumPrefabs.PlayAnimation(PlayerState.DAMAGED, 0);
        }
    }

    public void Die()
    {
        if (IsDead) return;

        IsDead = true;
        health = 0;

        if (moveAnimHandler != null)
        {
            moveAnimHandler.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (spumPrefabs != null && spumPrefabs.DEATH_List.Count > 0)
        {
            spumPrefabs.PlayAnimation(PlayerState.DEATH, 0);
        }

        OnDeath?.Invoke();
        onDeathEvent?.Invoke();

        if (destroyOnDeath)
        {
            Destroy(gameObject, destroyDelay);
        }
    }

    void SetCurrentWeapon(Weapon weapon)
    {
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

            if (handSpriteRenderer != null)
            {
                foreach (SpriteRenderer sr in instance.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sortingLayerID = handSpriteRenderer.sortingLayerID;
                    sr.sortingOrder += weapon.sortingOrderOffset;
                }
            }

            activeWeaponVisual = instance;
            ApplyWeaponVisualTransform(weapon);
        }
        else if (hasSprite && handSpriteRenderer != null)
        {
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
        if (spumPrefabs == null) return;

        string stateKey = weapon.animationState.ToString();
        if (spumPrefabs.StateAnimationPairs.TryGetValue(stateKey, out List<AnimationClip> clips) &&
            clips != null && clips.Count > 0)
        {
            int idx = Mathf.Clamp(weapon.animationIndex, 0, clips.Count - 1);
            spumPrefabs.PlayAnimation(weapon.animationState, idx);
        }
    }

    float GetFacingDirection()
    {
        // SPUM sprites face left when localScale.x > 0 and right when localScale.x < 0
        return transform.localScale.x < 0f ? 1f : -1f;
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
}
