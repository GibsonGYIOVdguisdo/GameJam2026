using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Short-range flamethrower sphere projectile that deals 1 damage to enemies only
/// and ignites ExplosiveBarrels.
/// </summary>
public class FireProjectile : MonoBehaviour
{
    private CharacterActionHandler attacker;
    private Vector2 velocity;
    private float baseRadius;
    private float growthMultiplier;
    private int damage;
    private Vector2 knockback;
    private LayerMask targetLayers;
    private LayerMask obstacleLayers;
    private float spawnTime;
    private float lifetime;

    private SpriteRenderer sr;
    private Vector3 initialScale;
    private readonly HashSet<CharacterActionHandler> hitTargets = new HashSet<CharacterActionHandler>();
    private static float nextImpactSfxTime;

    public void Initialize(
        CharacterActionHandler attacker,
        Vector2 direction,
        float speed,
        float lifetime,
        float radius,
        float growthMultiplier,
        int damage,
        Vector2 knockback,
        LayerMask targetLayers,
        LayerMask obstacleLayers)
    {
        this.attacker = attacker;
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        this.velocity = dir * speed;
        this.baseRadius = Mathf.Max(0.05f, radius);
        this.growthMultiplier = Mathf.Max(1f, growthMultiplier);
        this.damage = damage;
        this.knockback = knockback;
        this.targetLayers = targetLayers;
        this.obstacleLayers = obstacleLayers;
        this.spawnTime = Time.time;
        this.lifetime = Mathf.Max(0.05f, lifetime);

        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = WaterProjectile.GetSharedWaterSprite();
        sr.sortingOrder = 16;

        float startScale = (baseRadius * 2f) / 0.3333f;
        initialScale = new Vector3(startScale, startScale, 1f);
        transform.localScale = initialScale;
        UpdateVisual(0f);
    }

    private void Update()
    {
        float age = Time.time - spawnTime;
        float t = Mathf.Clamp01(age / lifetime);
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        UpdateVisual(t);

        Vector2 currentPos = transform.position;
        Vector2 step = velocity * Time.deltaTime;
        float stepDist = step.magnitude;
        Vector2 moveDir = stepDist > 0.0001f ? step / stepDist : Vector2.right;
        float curRadius = baseRadius * Mathf.Lerp(1f, growthMultiplier, t);

        int hitMask = targetLayers.value | obstacleLayers.value;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(currentPos, curRadius, moveDir, stepDist, hitMask);

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (attacker != null && hit.collider.transform.IsChildOf(attacker.transform)) continue;

            ExplosiveBarrel barrel = hit.collider.GetComponentInParent<ExplosiveBarrel>();
            if (barrel != null)
            {
                PlayThrottledFireImpact(hit.point, 0.7f);
                barrel.Ignite();
                Destroy(gameObject);
                return;
            }

            bool inTargetLayers = (targetLayers.value & (1 << hit.collider.gameObject.layer)) != 0;
            if (inTargetLayers)
            {
                CharacterActionHandler target = hit.collider.GetComponentInParent<CharacterActionHandler>();
                if (target != null && target != attacker && !hitTargets.Contains(target))
                {
                    // Enemies only (never damage PlayerController)
                    if (target.GetComponent<PlayerController>() == null)
                    {
                        hitTargets.Add(target);
                        float dirX = Mathf.Abs(velocity.x) > 0.01f ? Mathf.Sign(velocity.x) : 1f;
                        Vector2 hitKnockback = new Vector2(dirX * knockback.x, knockback.y);
                        PlayThrottledFireImpact(hit.point, 0.8f);
                        target.Damage(damage, hitKnockback, hit.point);
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            if ((obstacleLayers.value & (1 << hit.collider.gameObject.layer)) != 0)
            {
                // Stop on solid world geometry
                if (hit.collider.GetComponentInParent<CharacterActionHandler>() == null)
                {
                    PlayThrottledFireImpact(hit.point, 0.45f);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // Gentle drag so flames billow at the end of their short range
        velocity *= Mathf.Max(0f, 1f - 1.8f * Time.deltaTime);
        velocity.y += 1.2f * Time.deltaTime;
        transform.position = currentPos + step;
    }

    private static void PlayThrottledFireImpact(Vector2 point, float volume)
    {
        if (Time.time >= nextImpactSfxTime || nextImpactSfxTime - Time.time > 1f)
        {
            nextImpactSfxTime = Time.time + 0.06f;
            SoundManager.PlayAt(SfxId.FireImpact, point, volume);
        }
    }

    private void UpdateVisual(float t)
    {
        float scaleMult = Mathf.Lerp(1f, growthMultiplier, t);
        transform.localScale = initialScale * scaleMult;

        if (sr == null) return;
        if (t < 0.35f)
        {
            sr.color = Color.Lerp(new Color(1f, 0.95f, 0.45f, 1f), new Color(1f, 0.45f, 0.08f, 0.95f), t / 0.35f);
        }
        else
        {
            float fadeT = (t - 0.35f) / 0.65f;
            sr.color = Color.Lerp(new Color(1f, 0.45f, 0.08f, 0.95f), new Color(0.7f, 0.12f, 0.05f, 0f), fadeT);
        }
    }
}
