using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Short-range flamethrower weapon that shoots bursts of fire spheres dealing 1 damage to enemies only.
/// </summary>
[CreateAssetMenu(fileName = "Fire", menuName = "Weapons/Fire Weapon")]
public class FireWeapon : Weapon
{
    [Header("Flamethrower")]
    public int spheresPerShot = 3;
    public float spreadAngle = 20f;
    public float flameSpeed = 7.5f;
    public float flameLifetime = 0.42f;
    public float flameRadius = 0.22f;
    public float flameGrowth = 1.6f;
    public LayerMask obstacleLayers = ~0;

    [System.NonSerialized] private float nextFireSfxTime;

    private void OnEnable()
    {
        nextFireSfxTime = 0f;
    }

    public override void ExecuteAttack(CharacterActionHandler attacker, Vector2 origin, float facingDir, LayerMask targetLayers)
    {
        if (Time.time >= nextFireSfxTime || nextFireSfxTime - Time.time > 1f)
        {
            nextFireSfxTime = Time.time + 0.1f;
            float pitch = Random.Range(0.92f, 1.12f);
            if (attacker != null && attacker.GetComponent<PlayerController>() != null)
            {
                SoundManager.Play(SfxId.FireBurst, 0.7f, pitch);
            }
            else
            {
                SoundManager.PlayAt(SfxId.FireBurst, origin, 0.65f, pitch);
            }
        }
        Vector2 baseDir = GetAimDirection(attacker, origin, facingDir);
        int count = Mathf.Max(1, spheresPerShot);

        for (int i = 0; i < count; i++)
        {
            float angleOffset = Random.Range(-spreadAngle * 0.5f, spreadAngle * 0.5f);
            Vector2 dir = Rotate(baseDir, angleOffset);
            float speed = flameSpeed * Random.Range(0.85f, 1.15f);

            GameObject obj = new GameObject("FireSphere");
            obj.transform.position = origin + (Vector2)(Random.insideUnitCircle * 0.08f);

            FireProjectile proj = obj.AddComponent<FireProjectile>();
            proj.Initialize(
                attacker,
                dir,
                speed,
                flameLifetime * Random.Range(0.85f, 1.1f),
                flameRadius,
                flameGrowth,
                damage,
                knockback,
                targetLayers,
                obstacleLayers
            );
        }
    }

    public override void DrawGizmos(Vector2 origin, float facingDir)
    {
        Gizmos.color = new Color(1f, 0.45f, 0.1f, 1f);
        Gizmos.DrawLine(origin, origin + new Vector2(facingDir, 0f) * (flameSpeed * flameLifetime));
    }

    private Vector2 GetAimDirection(CharacterActionHandler attacker, Vector2 origin, float facingDir)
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

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}
