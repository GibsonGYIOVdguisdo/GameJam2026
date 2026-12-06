using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(fileName = "NewProjectileWeapon", menuName = "Weapons/Projectile Weapon")]
public class ProjectileWeapon : Weapon
{
    [Header("Projectile")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 10f;
    public float projectileGravity = 12f;
    public float projectileLifetime = 2.5f;
    public float projectileRadius = 0.14f;
    public Color projectileColor = new Color(0.25f, 0.78f, 1f, 1f);
    public bool dripWhileTraveling = true;
    public float dripPixelSize = 0.05f;
    public LayerMask obstacleLayers = ~0;

    public override void ExecuteAttack(CharacterActionHandler attacker, Vector2 origin, float facingDir, LayerMask targetLayers)
    {
        Vector2 direction = GetAimDirection(attacker, origin, facingDir);

        GameObject projObj = projectilePrefab != null
            ? Instantiate(projectilePrefab, origin, Quaternion.identity)
            : new GameObject("WaterProjectile");

        projObj.transform.position = origin;

        WaterProjectile proj = projObj.GetComponent<WaterProjectile>();
        if (proj == null)
        {
            proj = projObj.AddComponent<WaterProjectile>();
        }

        proj.Initialize(
            attacker,
            direction,
            projectileSpeed,
            projectileLifetime,
            projectileRadius,
            damage,
            knockback,
            targetLayers,
            obstacleLayers,
            projectileColor,
            dripWhileTraveling,
            dripPixelSize,
            projectileGravity
        );

        if (attacker != null && attacker.GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.WaterShoot, 0.85f);
        }
        else
        {
            SoundManager.PlayAt(SfxId.WaterShoot, origin, 0.75f);
        }
    }

    public override void DrawGizmos(Vector2 origin, float facingDir)
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + new Vector2(facingDir, 0f) * 3f);
    }

    Vector2 GetAimDirection(CharacterActionHandler attacker, Vector2 origin, float facingDir)
    {
        if (attacker != null && attacker.GetComponent<PlayerController>() != null && Mouse.current != null)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
                float zDepth = cam.orthographic ? 0f : Mathf.Abs(cam.transform.position.z - attacker.transform.position.z);
                Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, zDepth));
                Vector2 toCursor = (Vector2)mouseWorldPos - origin;
                if (toCursor.sqrMagnitude > 0.0001f)
                {
                    return toCursor.normalized;
                }
            }
        }

        return new Vector2(facingDir, 0f);
    }
}
