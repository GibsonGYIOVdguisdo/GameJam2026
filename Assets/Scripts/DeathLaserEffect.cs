using System.Collections;
using SceneScript;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Spawns a massive angled orbital laser from the top of the screen down to the bottom
/// that fries the player on death, with a 0.5s delay, impact frame, screen shake,
/// character shake, and a black-outline fried shader rendered in front of the laser.
/// </summary>
public static class DeathLaserEffect
{
    private static Sprite whiteSprite;
    private static Material cachedOutlineMat;

    public static IEnumerator Play(Transform target, float minDuration)
    {
        if (target == null) yield break;

        Camera cam = Camera.main;
        Vector3 hitPos = target.position;
        float camHeight = 10f;
        float camWidth = 18f;

        if (cam != null && cam.orthographic)
        {
            camHeight = cam.orthographicSize * 2f;
            camWidth = camHeight * cam.aspect;
        }

        const float outerWidth = 5.2f;
        const float coreWidth = 2.2f;
        const float flareWidth = 6.0f;

        float angleDeg = Random.Range(-30f, 30f);
        float beamLength = Mathf.Max(24f, (camHeight + camWidth) * 1.6f);
        float halfLength = beamLength * 0.5f;

        Sprite sprite = GetWhiteSprite();
        Material spriteMat = GetSpriteMaterial(target);
        Material friedMat = GetFriedOutlineMaterial();

        // Root container for all VFX
        GameObject root = new GameObject("DeathLaserVFX");

        // Angled pivot centered on the player
        GameObject laserPivot = new GameObject("LaserPivot");
        laserPivot.transform.SetParent(root.transform, false);
        laserPivot.transform.position = hitPos;
        laserPivot.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

        // Thin targeting line during the 0.5s pre-hit delay
        GameObject warningObj = new GameObject("TargetingLine");
        warningObj.transform.SetParent(laserPivot.transform, false);
        warningObj.transform.localPosition = Vector3.zero;
        warningObj.transform.localScale = new Vector3(0.08f, beamLength, 1f);
        SpriteRenderer warningRenderer = warningObj.AddComponent<SpriteRenderer>();
        warningRenderer.sprite = sprite;
        if (spriteMat != null) warningRenderer.sharedMaterial = spriteMat;
        warningRenderer.color = new Color(1f, 0.15f, 0.1f, 0.7f);
        warningRenderer.sortingOrder = 5000;

        // 0.5 second delay before laser hits
        SoundManager.Play(SfxId.DeathLaserCharge, 0.9f);
        float delayElapsed = 0f;
        const float preHitDelay = 0.5f;
        while (delayElapsed < preHitDelay)
        {
            delayElapsed += Time.unscaledDeltaTime;
            float blink = 0.35f + 0.45f * Mathf.Abs(Mathf.Sin(delayElapsed * 25f));
            warningRenderer.color = new Color(1f, 0.15f, 0.1f, blink);
            if (target != null)
            {
                hitPos = target.position;
                laserPivot.transform.position = hitPos;
            }
            yield return null;
        }
        warningRenderer.enabled = false;

        // Screen flash overlay (for impact frame)
        GameObject flashObj = new GameObject("ImpactFlash");
        flashObj.transform.SetParent(root.transform, false);
        SpriteRenderer flashRenderer = flashObj.AddComponent<SpriteRenderer>();
        flashRenderer.sprite = sprite;
        if (spriteMat != null) flashRenderer.sharedMaterial = spriteMat;
        flashRenderer.sortingOrder = 5000;
        flashRenderer.enabled = false;

        // Outer massive laser beam
        GameObject outerBeamObj = new GameObject("LaserOuter");
        outerBeamObj.transform.SetParent(laserPivot.transform, false);
        SpriteRenderer outerRenderer = outerBeamObj.AddComponent<SpriteRenderer>();
        outerRenderer.sprite = sprite;
        if (spriteMat != null) outerRenderer.sharedMaterial = spriteMat;
        outerRenderer.color = new Color(1f, 0.22f, 0.1f, 0.9f);
        outerRenderer.sortingOrder = 5001;

        // Inner white-hot core
        GameObject coreBeamObj = new GameObject("LaserCore");
        coreBeamObj.transform.SetParent(laserPivot.transform, false);
        SpriteRenderer coreRenderer = coreBeamObj.AddComponent<SpriteRenderer>();
        coreRenderer.sprite = sprite;
        if (spriteMat != null) coreRenderer.sharedMaterial = spriteMat;
        coreRenderer.color = new Color(1f, 0.98f, 0.9f, 1f);
        coreRenderer.sortingOrder = 5002;

        // Impact flare centered on the player
        GameObject flareObj = new GameObject("ImpactFlare");
        flareObj.transform.SetParent(root.transform, false);
        flareObj.transform.position = new Vector3(hitPos.x, hitPos.y, 0f);
        SpriteRenderer flareRenderer = flareObj.AddComponent<SpriteRenderer>();
        flareRenderer.sprite = sprite;
        if (spriteMat != null) flareRenderer.sharedMaterial = spriteMat;
        flareRenderer.color = Color.white;
        flareRenderer.sortingOrder = 5003;

        // 1. Brief slam down from top of screen through the player to bottom of screen along angled pivot
        float slamTime = 0.04f;
        float elapsed = 0f;
        while (elapsed < slamTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / slamTime);
            float curBottom = Mathf.Lerp(halfLength, -halfLength, p);
            float curHeight = Mathf.Max(0.1f, halfLength - curBottom);
            float curCenterY = (halfLength + curBottom) * 0.5f;

            outerBeamObj.transform.localPosition = new Vector3(0f, curCenterY, 0f);
            outerBeamObj.transform.localScale = new Vector3(outerWidth * 0.65f, curHeight, 1f);

            coreBeamObj.transform.localPosition = new Vector3(0f, curCenterY, 0f);
            coreBeamObj.transform.localScale = new Vector3(coreWidth * 0.65f, curHeight, 1f);

            flareObj.transform.localScale = Vector3.zero;
            yield return null;
        }

        // Snap to full size (top to bottom of screen)
        outerBeamObj.transform.localPosition = Vector3.zero;
        outerBeamObj.transform.localScale = new Vector3(outerWidth, beamLength, 1f);
        coreBeamObj.transform.localPosition = Vector3.zero;
        coreBeamObj.transform.localScale = new Vector3(coreWidth, beamLength, 1f);
        flareObj.transform.localScale = new Vector3(flareWidth, 1.8f, 1f);

        // Apply black-outline fried shader & lift player in front of the laser
        ApplyFriedShader(target, friedMat, 5010);

        // 2. IMPACT FRAME (hitstop + stark white/black high-contrast frames)
        SoundManager.Play(SfxId.DeathLaserImpact, 1f);
        float prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (cam != null)
        {
            flashObj.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            flashObj.transform.localScale = new Vector3(camWidth * 1.5f, camHeight * 1.5f, 1f);
        }
        else
        {
            flashObj.transform.position = hitPos;
            flashObj.transform.localScale = new Vector3(30f, 30f, 1f);
        }

        // Frame A: blinding white flash with black character silhouette
        flashRenderer.enabled = true;
        flashRenderer.color = Color.white;
        TintCharacter(target, Color.black);
        yield return new WaitForSecondsRealtime(0.045f);

        // Frame B: pitch-black frame with inverted laser & bright character inside black outline
        flashRenderer.color = new Color(0.02f, 0.02f, 0.04f, 0.95f);
        outerRenderer.color = Color.white;
        coreRenderer.color = new Color(1f, 0.25f, 0.1f, 1f);
        TintCharacter(target, Color.white);
        yield return new WaitForSecondsRealtime(0.055f);

        // Restore timescale & trigger heavy screen shake
        flashRenderer.enabled = false;
        Time.timeScale = prevTimeScale > 0f ? prevTimeScale : 1f;

        SpawnFrySparks(root.transform, hitPos, sprite, spriteMat);
        TriggerScreenShake(cam, 2.5f, 0.55f);

        // 3. Sustained massive beam (3 seconds total) + character shake + flickering fried outline
        int fryLoopHandle = SoundManager.PlayLoop(SfxId.DeathLaserFry, null, 0.85f);
        outerRenderer.color = new Color(1f, 0.22f, 0.1f, 0.92f);
        coreRenderer.color = new Color(1f, 0.98f, 0.9f, 1f);

        float holdDuration = 2.4f;
        elapsed = 0f;
        while (elapsed < holdDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float pulse = 1f + Mathf.Sin(elapsed * 75f) * 0.12f;
            outerBeamObj.transform.localScale = new Vector3(outerWidth * pulse, beamLength, 1f);
            coreBeamObj.transform.localScale = new Vector3(coreWidth * pulse, beamLength, 1f);
            flareObj.transform.localScale = new Vector3(flareWidth * pulse, 1.6f * pulse, 1f);

            if (target != null)
            {
                // Violent character shake while being fried
                target.position = hitPos + (Vector3)(Random.insideUnitCircle * 0.14f);

                // Flicker interior between charred dark and electric flash so black outline pops
                bool brightTick = Mathf.FloorToInt(elapsed * 30f) % 2 == 0;
                Color interior = brightTick
                    ? new Color(0.65f, 0.6f, 0.5f, 1f)
                    : new Color(0.15f, 0.12f, 0.12f, 1f);
                TintCharacter(target, interior);
            }

            yield return null;
        }

        // Settle to charred dark interior with black outline while beam fades out
        TintCharacter(target, new Color(0.12f, 0.1f, 0.1f, 1f));

        float fadeDuration = 0.6f;
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / fadeDuration);
            float inv = 1f - p;
            outerBeamObj.transform.localScale = new Vector3(outerWidth * inv, beamLength, 1f);
            coreBeamObj.transform.localScale = new Vector3(coreWidth * inv, beamLength, 1f);
            flareObj.transform.localScale = new Vector3(flareWidth * inv, 1.6f * inv, 1f);

            outerRenderer.color = new Color(1f, 0.22f, 0.1f, 0.92f * inv);
            coreRenderer.color = new Color(1f, 0.98f, 0.9f, inv);
            flareRenderer.color = new Color(1f, 0.8f, 0.5f, inv);

            if (target != null)
                target.position = hitPos + (Vector3)(Random.insideUnitCircle * (0.08f * inv));

            yield return null;
        }

        if (target != null)
            target.position = hitPos;

        SoundManager.StopLoop(fryLoopHandle);

        if (root != null)
            Object.Destroy(root);

        float totalLaserPlayed = slamTime + 0.1f + holdDuration + fadeDuration;
        float remaining = minDuration - totalLaserPlayed;
        if (remaining > 0f)
            yield return new WaitForSecondsRealtime(remaining);
    }

    private static void TriggerScreenShake(Camera cam, float duration, float magnitude)
    {
        if (cam == null) return;

        CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
        if (follow != null)
        {
            follow.Shake(duration, magnitude);
        }
    }

    private static void ApplyFriedShader(Transform target, Material friedMat, int sortingOrderOffset)
    {
        if (target == null) return;

        SortingGroup[] groups = target.GetComponentsInChildren<SortingGroup>(true);
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] != null)
                groups[i].sortingOrder += sortingOrderOffset;
        }

        SpriteRenderer[] renderers = target.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            if (friedMat != null)
                renderers[i].sharedMaterial = friedMat;
            if (groups.Length == 0)
                renderers[i].sortingOrder += sortingOrderOffset;
        }
    }

    private static void TintCharacter(Transform target, Color color)
    {
        if (target == null) return;
        SpriteRenderer[] renderers = target.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].color = color;
        }
    }

    private static void SpawnFrySparks(Transform parent, Vector3 origin, Sprite sprite, Material mat)
    {
        for (int i = 0; i < 16; i++)
        {
            GameObject spark = new GameObject("FrySpark");
            spark.transform.SetParent(parent, false);
            spark.transform.position = origin + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.2f, 0.6f), 0f);
            float size = Random.Range(0.14f, 0.32f);
            spark.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (mat != null) sr.sharedMaterial = mat;
            sr.color = i % 2 == 0 ? new Color(1f, 0.75f, 0.2f, 1f) : Color.white;
            sr.sortingOrder = 5004;

            FrySparkMotion motion = spark.AddComponent<FrySparkMotion>();
            float angle = Random.Range(15f, 165f) * Mathf.Deg2Rad;
            float speed = Random.Range(5f, 13f);
            motion.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            motion.lifetime = Random.Range(0.35f, 0.65f);
        }
    }

    private static Material GetFriedOutlineMaterial()
    {
        if (cachedOutlineMat != null) return cachedOutlineMat;

        cachedOutlineMat = Resources.Load<Material>("FriedOutlineMat");
        if (cachedOutlineMat != null) return cachedOutlineMat;

        Shader shader = Shader.Find("Custom/FriedOutline2D");
        if (shader != null)
        {
            cachedOutlineMat = new Material(shader);
        }
        return cachedOutlineMat;
    }

    private static Material GetSpriteMaterial(Transform target)
    {
        if (target == null) return null;
        SpriteRenderer sr = target.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sharedMaterial : null;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return whiteSprite;
    }

    private class FrySparkMotion : MonoBehaviour
    {
        public Vector2 velocity;
        public float lifetime = 0.35f;
        private float age;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            velocity.y -= 18f * Time.unscaledDeltaTime;
            transform.position += (Vector3)(velocity * Time.unscaledDeltaTime);

            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f - (age / lifetime);
                sr.color = c;
            }
        }
    }
}
