using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[CreateAssetMenu(fileName = "NewRangedWeapon", menuName = "Weapons/Ranged Weapon")]
public class RangedWeapon : Weapon
{
    [Header("Ranged")]
    public float range = 15f;
    public LayerMask obstacleLayers = ~0;

    [Header("Gunshot Trail")]
    public bool showTrail = true;
    public Color trailStartColor = new Color(1f, 0.9f, 0.45f, 0.25f);
    public Color trailEndColor = new Color(1f, 0.98f, 0.8f, 0.95f);
    public float trailWidth = 0.06f;
    public float trailDuration = 0.12f;
    public int trailSortingOrder = 20;

    private static Material sharedTrailMaterial;

    public override void ExecuteAttack(CharacterActionHandler attacker, Vector2 origin, float facingDir, LayerMask targetLayers)
    {
        Vector2 direction = GetAimDirection(attacker, origin, facingDir);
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
        if (showTrail)
        {
            SpawnTrail(attacker, origin, endPoint);
        }

        if (attacker != null && attacker.GetComponent<PlayerController>() != null)
        {
            SoundManager.Play(SfxId.BatLaser, 0.75f, 1.25f);
        }
        else
        {
            SoundManager.PlayAt(SfxId.BatLaser, origin, 0.7f, 1.25f);
        }

        if (!closestHit.HasValue) return;

        Collider2D hitCol = closestHit.Value.collider;
        bool inTargetLayers = (targetLayers.value & (1 << hitCol.gameObject.layer)) != 0;
        if (!inTargetLayers) return;

        CharacterActionHandler target = hitCol.GetComponentInParent<CharacterActionHandler>();
        if (target != null && target != attacker)
        {
            float knockbackDir = Mathf.Abs(direction.x) > 0.01f ? Mathf.Sign(direction.x) : facingDir;
            Vector2 hitKnockback = new Vector2(knockbackDir * knockback.x, knockback.y);
            target.Damage(damage, hitKnockback, closestHit.Value.point);
            SoundManager.PlayAt(SfxId.PunchHit, closestHit.Value.point, 0.7f, 1.15f);
        }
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

    private void SpawnTrail(CharacterActionHandler attacker, Vector2 start, Vector2 end)
    {
        if (sharedTrailMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                sharedTrailMaterial = new Material(shader);
            }
        }

        GameObject trailObj = new GameObject("GunshotTrail");
        LineRenderer lr = trailObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.startWidth = trailWidth * 0.5f;
        lr.endWidth = trailWidth;
        lr.numCapVertices = 2;
        lr.startColor = trailStartColor;
        lr.endColor = trailEndColor;
        lr.sortingOrder = trailSortingOrder;

        if (sharedTrailMaterial != null)
        {
            lr.sharedMaterial = sharedTrailMaterial;
        }

        if (attacker != null)
        {
            SortingGroup sortingGroup = attacker.GetComponentInChildren<SortingGroup>();
            if (sortingGroup != null)
            {
                lr.sortingLayerID = sortingGroup.sortingLayerID;
            }
            else
            {
                SpriteRenderer sr = attacker.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    lr.sortingLayerID = sr.sortingLayerID;
                }
            }
        }

        GunshotTrailFader fader = trailObj.AddComponent<GunshotTrailFader>();
        fader.Initialize(lr, trailStartColor, trailEndColor, trailDuration);
    }

    public override void DrawGizmos(Vector2 origin, float facingDir)
    {
        Vector2 direction = new Vector2(facingDir, 0f);
        Gizmos.DrawLine(origin, origin + direction * range);
    }

    private class GunshotTrailFader : MonoBehaviour
    {
        public void Initialize(LineRenderer lr, Color startColor, Color endColor, float duration)
        {
            StartCoroutine(FadeAndDestroy(lr, startColor, endColor, duration));
        }

        private IEnumerator FadeAndDestroy(LineRenderer lr, Color startColor, Color endColor, float duration)
        {
            if (duration > 0f && lr != null)
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float alphaScale = 1f - Mathf.Clamp01(elapsed / duration);

                    Color s = startColor;
                    s.a *= alphaScale;
                    Color e = endColor;
                    e.a *= alphaScale;

                    lr.startColor = s;
                    lr.endColor = e;
                    yield return null;
                }
            }

            Destroy(gameObject);
        }
    }
}
