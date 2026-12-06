using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Weapons/Weapon")]
public class Weapon : ScriptableObject
{
    public event Action OnVisualChanged;

    public string weaponName = "Basic Weapon";

    [Header("Visual (Assign either Sprite or Prefab)")]
    public Sprite weaponSprite;
    public GameObject weaponPrefab;
    public bool autoFitVisualSize = true;
    public float targetVisualSize = 0.7f;
    public Vector3 visualPositionOffset = Vector3.zero;
    public float visualRotationOffset = 0f;
    public Vector3 visualScale = Vector3.one;
    public int sortingOrderOffset = 0;

    [Header("Combat")]
    public PlayerState animationState = PlayerState.ATTACK;
    public int animationIndex = 0;
    public int damage = 1;
    public float cooldown = 0.5f;
    public bool allowAutofire = true;
    public float radius = 0.75f;
    public Vector2 offset = new Vector2(0.75f, 0.5f);
    public Vector2 knockback = new Vector2(4f, 2f);

    public virtual void ExecuteAttack(CharacterActionHandler attacker, Vector2 origin, float facingDir, LayerMask targetLayers)
    {
        if (attacker != null && attacker.GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.PunchWhoosh, 0.85f);
        }
        else
        {
            SoundManager.PlayAt(SfxId.PunchWhoosh, origin, 0.7f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius, targetLayers);
        HashSet<CharacterActionHandler> damagedTargets = new HashSet<CharacterActionHandler>();
        Vector2 hitKnockback = new Vector2(facingDir * knockback.x, knockback.y);
        bool hitAny = false;

        foreach (Collider2D hit in hits)
        {
            CharacterActionHandler target = hit.GetComponentInParent<CharacterActionHandler>();
            if (target == null || target == attacker || damagedTargets.Contains(target))
            {
                continue;
            }

            damagedTargets.Add(target);
            Vector2 hitPoint = hit.ClosestPoint(origin);
            target.Damage(damage, hitKnockback, hitPoint);
            if (!hitAny)
            {
                hitAny = true;
                SoundManager.PlayAt(SfxId.PunchHit, hitPoint, 0.9f);
            }
        }
    }

    public virtual void DrawGizmos(Vector2 origin, float facingDir)
    {
        Gizmos.DrawWireSphere(origin, radius);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        OnVisualChanged?.Invoke();
    }
#endif
}
