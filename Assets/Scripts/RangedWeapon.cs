using UnityEngine;

[CreateAssetMenu(fileName = "NewRangedWeapon", menuName = "Weapons/Ranged Weapon")]
public class RangedWeapon : Weapon
{
    [Header("Ranged")]
    public float range = 15f;
    public LayerMask obstacleLayers = ~0;

    public override void ExecuteAttack(CharacterActionHandler attacker, Vector2 origin, float facingDir, LayerMask targetLayers)
    {
        Vector2 direction = new Vector2(facingDir, 0f);
        int hitMask = targetLayers.value | obstacleLayers.value;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, range, hitMask);

        RaycastHit2D? closestHit = null;
        float closestDist = float.MaxValue;

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.transform.IsChildOf(attacker.transform)) continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                closestHit = hit;
            }
        }

        Vector2 endPoint = closestHit.HasValue ? closestHit.Value.point : origin + direction * range;
        Debug.DrawLine(origin, endPoint, Color.yellow, 0.1f);

        if (!closestHit.HasValue) return;

        Collider2D hitCol = closestHit.Value.collider;
        bool inTargetLayers = (targetLayers.value & (1 << hitCol.gameObject.layer)) != 0;
        if (!inTargetLayers) return;

        CharacterActionHandler target = hitCol.GetComponentInParent<CharacterActionHandler>();
        if (target != null && target != attacker)
        {
            Vector2 hitKnockback = new Vector2(facingDir * knockback.x, knockback.y);
            target.Damage(damage, hitKnockback);
        }
    }

    public override void DrawGizmos(Vector2 origin, float facingDir)
    {
        Vector2 direction = new Vector2(facingDir, 0f);
        Gizmos.DrawLine(origin, origin + direction * range);
    }
}
