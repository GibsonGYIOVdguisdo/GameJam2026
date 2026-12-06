using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterActionHandler))]
[RequireComponent(typeof(MonsterGirlAnimator))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class WaterElemental : MonoBehaviour
{
    [Header("Death Physics")]
    public float corpseMass = 0.5f;
    public float corpseLinearDamping = 1.2f;
    public float corpseGravityScale = 3f;
    public PhysicsMaterial2D corpsePhysicsMaterial;
    [Range(0f, 1f)] public float corpseBounciness = 0.65f;
    [Range(0f, 1f)] public float corpseFriction = 0.25f;
    public float deathLaunchForceX = 9f;
    public float deathLaunchForceY = 6f;
    public float corpseHitKnockbackMultiplierX = 2.2f;
    public float corpseHitKnockbackMultiplierY = 1.8f;

    [Header("2D Softbody Mesh")]
    [Range(3, 12)] public int gridColumns = 6;
    [Range(3, 12)] public int gridRows = 6;
    public float corpseRestWidthMultiplier = 1.35f;
    public float corpseRestHeightMultiplier = 0.55f;
    public float shapeStiffness = 180f;
    public float neighborStiffness = 120f;
    public float softbodyDamping = 8f;
    public float inertiaStrength = 0.04f;
    public float contactPushStrength = 4.5f;
    public float contactRadius = 0.7f;
    public float maxVertexDisplacement = 0.35f;
    [Range(0.5f, 1f)] public float corpseColliderScale = 0.75f;

    [Header("Corpse Blood")]
    public int corpseBumpBloodCount = 10;
    public float corpseBumpBleedCooldown = 0.18f;

    [Header("Loot Drop")]
    public Weapon dropWeapon;
    public string dropDisplayName = "Water Powers";
    public bool autoEquipDrop = true;

    CharacterActionHandler actionHandler;
    MonsterGirlAnimator monsterAnimator;
    SpriteRenderer spriteRenderer;
    Rigidbody2D rb;
    BoxCollider2D boxCollider;

    bool isDeadCorpse;
    Vector2 lastVelocity;
    float nextBumpBleedTime;
    float nextSplashSfxTime;

    Mesh softbodyMesh;
    Vector3[] restVertices;
    Vector3[] currentVertices;
    Vector2[] vertexVelocities;
    float floorLocalY;
    int cols;
    int rows;

    readonly List<ContactPoint2D> contacts = new List<ContactPoint2D>(4);

    void Awake()
    {
        actionHandler = GetComponent<CharacterActionHandler>();
        monsterAnimator = GetComponent<MonsterGirlAnimator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = corpseMass;
            rb.linearDamping = corpseLinearDamping;
            rb.gravityScale = corpseGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
    }

    void OnEnable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDamage += HandleDamage;
            actionHandler.OnDeadHit += HandleDeadHit;
            actionHandler.OnDeath += HandleDeath;
        }
    }

    void OnDisable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDamage -= HandleDamage;
            actionHandler.OnDeadHit -= HandleDeadHit;
            actionHandler.OnDeath -= HandleDeath;
        }
    }

    void Update()
    {
        if (!isDeadCorpse || softbodyMesh == null) return;

        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        if (dt <= 0f) return;

        Vector2 velDelta = Vector2.zero;
        if (rb != null)
        {
            velDelta = rb.linearVelocity - lastVelocity;
            lastVelocity = rb.linearVelocity;
        }

        int vertCount = restVertices.Length;
        for (int y = 0; y < rows; y++)
        {
            float heightFactor = (float)y / (rows - 1);
            for (int x = 0; x < cols; x++)
            {
                int i = y * cols + x;
                Vector2 disp = (Vector2)(currentVertices[i] - restVertices[i]);

                // Shape-restoring spring + damping
                Vector2 force = -shapeStiffness * disp - softbodyDamping * vertexVelocities[i];

                // Neighbor spring coupling for true softbody wave/jelly propagation
                force += NeighborForce(i, x - 1, y);
                force += NeighborForce(i, x + 1, y);
                force += NeighborForce(i, x, y - 1);
                force += NeighborForce(i, x, y + 1);

                // Top vertices lag behind when pushed
                force -= velDelta * (inertiaStrength * heightFactor * 60f);

                vertexVelocities[i] += force * dt;
                Vector3 nextPos = currentVertices[i] + (Vector3)(vertexVelocities[i] * dt);

                // Clamp displacement and keep bottom pinned above floor
                Vector2 nextDisp = (Vector2)(nextPos - restVertices[i]);
                if (nextDisp.magnitude > maxVertexDisplacement)
                {
                    nextDisp = nextDisp.normalized * maxVertexDisplacement;
                    nextPos = restVertices[i] + (Vector3)nextDisp;
                }

                if (nextPos.y < floorLocalY)
                {
                    float squish = floorLocalY - nextPos.y;
                    nextPos.y = floorLocalY;
                    if (vertexVelocities[i].y < 0f) vertexVelocities[i].y = 0f;
                    // Bulge sideways when compressed into the floor
                    float sideDir = restVertices[i].x >= 0f ? 1f : -1f;
                    vertexVelocities[i].x += sideDir * squish * 15f;
                }

                currentVertices[i] = nextPos;
            }
        }

        softbodyMesh.vertices = currentVertices;
        softbodyMesh.RecalculateBounds();
        UpdateCorpseCollider();
    }

    Vector2 NeighborForce(int index, int nx, int ny)
    {
        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) return Vector2.zero;
        int ni = ny * cols + nx;
        Vector2 currentDelta = (Vector2)(currentVertices[ni] - currentVertices[index]);
        Vector2 restDelta = (Vector2)(restVertices[ni] - restVertices[index]);
        return neighborStiffness * (currentDelta - restDelta);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        ApplyCollisionDeformation(collision, 1.4f);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        ApplyCollisionDeformation(collision, 0.35f);
    }

    void ApplyCollisionDeformation(Collision2D collision, float multiplier)
    {
        if (!isDeadCorpse || softbodyMesh == null || spriteRenderer == null) return;

        int count = collision.GetContacts(contacts);
        if (count == 0) return;

        Transform meshTransform = spriteRenderer.transform;
        for (int c = 0; c < count; c++)
        {
            Vector2 localContact = meshTransform.InverseTransformPoint(contacts[c].point);
            Vector2 localNormal = meshTransform.InverseTransformDirection(contacts[c].normal).normalized;
            float speed = Mathf.Clamp(collision.relativeVelocity.magnitude, 0.8f, 8f);

            for (int i = 0; i < currentVertices.Length; i++)
            {
                float dist = Vector2.Distance((Vector2)currentVertices[i], localContact);
                if (dist > contactRadius) continue;

                float falloff = 1f - (dist / contactRadius);
                vertexVelocities[i] += localNormal * (contactPushStrength * speed * falloff * multiplier);
            }
        }

        if (actionHandler != null && Time.time >= nextBumpBleedTime && collision.relativeVelocity.magnitude > 0.3f)
        {
            if (collision.collider.GetComponentInParent<PlayerController>() != null)
            {
                nextBumpBleedTime = Time.time + corpseBumpBleedCooldown;
                actionHandler.SpawnPixelBlood(corpseBumpBloodCount, 0.9f, contacts[0].point, sprayUpwards: true);
            }
        }

        if (multiplier >= 1f && Time.time >= nextSplashSfxTime && collision.relativeVelocity.magnitude > 1.2f)
        {
            nextSplashSfxTime = Time.time + 0.2f;
            float vol = Mathf.Clamp01(collision.relativeVelocity.magnitude / 8f) * 0.6f;
            SoundManager.PlayAt(SfxId.WaterSplash, contacts[0].point, vol);
        }
    }

    void HandleDeadHit(Vector2? hitPoint, Vector2 knockback)
    {
        if (!isDeadCorpse || softbodyMesh == null || spriteRenderer == null) return;

        if (rb != null && knockback != Vector2.zero)
        {
            rb.linearVelocity = new Vector2(knockback.x * corpseHitKnockbackMultiplierX, rb.linearVelocity.y + knockback.y * corpseHitKnockbackMultiplierY);
        }

        Transform meshTransform = spriteRenderer.transform;
        Vector2 localHit = hitPoint.HasValue
            ? (Vector2)meshTransform.InverseTransformPoint(hitPoint.Value)
            : Vector2.zero;
        Vector2 pushDir = knockback.sqrMagnitude > 0.001f ? knockback.normalized : Vector2.up;

        for (int i = 0; i < currentVertices.Length; i++)
        {
            float dist = Vector2.Distance((Vector2)currentVertices[i], localHit);
            if (dist > contactRadius * 1.2f) continue;

            float falloff = 1f - (dist / (contactRadius * 1.2f));
            vertexVelocities[i] += pushDir * (contactPushStrength * 1.5f * falloff);
        }

        if (Time.time >= nextSplashSfxTime)
        {
            nextSplashSfxTime = Time.time + 0.15f;
            SoundManager.PlayAt(SfxId.WaterSplash, hitPoint ?? (Vector2)transform.position, 0.65f);
        }
    }

    void HandleDamage(int amount, int remainingHealth)
    {
        if (monsterAnimator != null)
        {
            monsterAnimator.TriggerDamage();
        }

        if (remainingHealth > 0)
        {
            SoundManager.PlayAt(SfxId.EnemyHit, transform.position, 0.85f);
            SoundManager.PlayAt(SfxId.WaterSplash, transform.position, 0.6f);
        }
    }

    void HandleDeath()
    {
        isDeadCorpse = true;
        SoundManager.PlayAt(SfxId.EnemyDeath, transform.position, 0.95f);
        SoundManager.PlayAt(SfxId.WaterSplash, transform.position, 0.9f);

        if (monsterAnimator != null)
        {
            monsterAnimator.FreezeOnFrame(MonsterGirlAnimation.Sleep, 0f);
        }

        PhysicsMaterial2D bounceMat = corpsePhysicsMaterial;
        if (bounceMat == null)
        {
            bounceMat = new PhysicsMaterial2D("WaterCorpseBounce")
            {
                bounciness = corpseBounciness,
                friction = corpseFriction,
                bounceCombine = PhysicsMaterialCombine2D.Maximum
            };
        }

        if (boxCollider != null)
        {
            boxCollider.enabled = true;
            boxCollider.isTrigger = false;
            boxCollider.sharedMaterial = bounceMat;
        }

        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
        }
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.mass = corpseMass;
        rb.linearDamping = corpseLinearDamping;
        rb.gravityScale = corpseGravityScale;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.sharedMaterial = bounceMat;

        float launchDirX = 1f;
        if (actionHandler != null && Mathf.Abs(actionHandler.LastKnockback.x) > 0.01f)
        {
            launchDirX = Mathf.Sign(actionHandler.LastKnockback.x);
        }
        else
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                launchDirX = transform.position.x >= player.transform.position.x ? 1f : -1f;
            }
        }

        rb.linearVelocity = new Vector2(launchDirX * deathLaunchForceX, deathLaunchForceY);
        lastVelocity = rb.linearVelocity;

        BuildSoftbodyMesh();
        UpdateCorpseCollider();

        if (dropWeapon != null)
        {
            WeaponPickup.Spawn(dropWeapon, transform.position + Vector3.up * 0.4f, autoEquipDrop, dropDisplayName);
        }
    }

    void UpdateCorpseCollider()
    {
        if (boxCollider == null || softbodyMesh == null || spriteRenderer == null) return;

        Bounds b = softbodyMesh.bounds;
        Transform spr = spriteRenderer.transform;
        Vector3 center = spr.localPosition + Vector3.Scale(b.center, spr.localScale);
        Vector3 size = Vector3.Scale(b.size, spr.localScale);

        boxCollider.offset = new Vector2(center.x, center.y);
        boxCollider.size = new Vector2(
            Mathf.Max(0.25f, size.x * corpseColliderScale),
            Mathf.Max(0.25f, size.y * corpseColliderScale)
        );
    }

    void BuildSoftbodyMesh()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        Sprite sp = spriteRenderer.sprite;
        Texture2D skinTex = monsterAnimator != null ? monsterAnimator.GetCurrentSkinTexture() : null;
        if (skinTex == null) skinTex = sp.texture;

        cols = Mathf.Max(3, gridColumns) + 1;
        rows = Mathf.Max(3, gridRows) + 1;

        int vertCount = cols * rows;
        restVertices = new Vector3[vertCount];
        currentVertices = new Vector3[vertCount];
        vertexVelocities = new Vector2[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        Bounds bounds = sp.bounds;
        floorLocalY = bounds.min.y;
        float squishedHeight = bounds.size.y * corpseRestHeightMultiplier;
        float centerX = bounds.center.x;
        float halfW = bounds.extents.x * corpseRestWidthMultiplier;

        Rect texRect = sp.textureRect;
        float texW = sp.texture.width;
        float texH = sp.texture.height;
        float uMin = texRect.x / texW;
        float uMax = (texRect.x + texRect.width) / texW;
        float vMin = texRect.y / texH;
        float vMax = (texRect.y + texRect.height) / texH;

        for (int y = 0; y < rows; y++)
        {
            float ty = (float)y / (rows - 1);
            float py = floorLocalY + squishedHeight * ty;
            float v = Mathf.Lerp(vMin, vMax, ty);

            for (int x = 0; x < cols; x++)
            {
                float tx = (float)x / (cols - 1);
                float px = Mathf.Lerp(centerX - halfW, centerX + halfW, tx);
                float u = Mathf.Lerp(uMin, uMax, tx);

                int idx = y * cols + x;
                restVertices[idx] = new Vector3(px, py, 0f);
                currentVertices[idx] = restVertices[idx];
                uvs[idx] = new Vector2(u, v);
            }
        }

        int quadCount = (cols - 1) * (rows - 1);
        int[] triangles = new int[quadCount * 6];
        int t = 0;
        for (int y = 0; y < rows - 1; y++)
        {
            for (int x = 0; x < cols - 1; x++)
            {
                int bl = y * cols + x;
                int br = bl + 1;
                int tl = bl + cols;
                int tr = tl + 1;

                triangles[t++] = bl;
                triangles[t++] = tl;
                triangles[t++] = tr;

                triangles[t++] = bl;
                triangles[t++] = tr;
                triangles[t++] = br;
            }
        }

        softbodyMesh = new Mesh { name = "WaterElementalSoftbodyMesh" };
        softbodyMesh.MarkDynamic();
        softbodyMesh.vertices = currentVertices;
        softbodyMesh.uv = uvs;
        softbodyMesh.triangles = triangles;
        softbodyMesh.RecalculateBounds();

        GameObject meshObj = new GameObject("SoftbodyMesh");
        meshObj.transform.SetParent(spriteRenderer.transform, false);
        meshObj.transform.localPosition = Vector3.zero;
        meshObj.transform.localRotation = Quaternion.identity;
        meshObj.transform.localScale = Vector3.one;

        MeshFilter mf = meshObj.AddComponent<MeshFilter>();
        mf.sharedMesh = softbodyMesh;

        MeshRenderer mr = meshObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        mr.sortingLayerID = spriteRenderer.sortingLayerID;
        mr.sortingOrder = spriteRenderer.sortingOrder;

        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        mpb.SetTexture("_MainTex", skinTex);
        mr.SetPropertyBlock(mpb);

        spriteRenderer.enabled = false;

        // Initial drop squish
        for (int i = 0; i < vertexVelocities.Length; i++)
        {
            float side = restVertices[i].x >= 0f ? 1f : -1f;
            vertexVelocities[i] = new Vector2(side * 1.2f, -2.5f);
        }
    }

    void Reset()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.size = new Vector2(0.8f, 1.2f);
            col.offset = Vector2.zero;
        }
    }
}
