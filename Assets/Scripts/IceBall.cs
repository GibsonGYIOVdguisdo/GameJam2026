using UnityEngine;

/// <summary>
/// Stationary solid ice sphere created when a WaterProjectile hits a Fridge or another IceBall.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(CircleCollider2D))]
public class IceBall : MonoBehaviour
{
    private void Awake()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = WaterProjectile.GetSharedWaterSprite();
        }
    }

    public static IceBall Spawn(Vector2 position, float worldRadius = 0.35f)
    {
        GameObject obj = new GameObject("IceBall");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        float clampedRadius = Mathf.Max(0.15f, worldRadius);
        float scale = clampedRadius / 0.1667f;
        obj.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = WaterProjectile.GetSharedWaterSprite();
        sr.color = new Color(0.68f, 0.93f, 1f, 1f);
        sr.sortingOrder = 5;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = false;
        col.radius = 0.16f;

        SoundManager.PlayAt(SfxId.IceFreeze, obj.transform.position);

        return obj.AddComponent<IceBall>();
    }
}
