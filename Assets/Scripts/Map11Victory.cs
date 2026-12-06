using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Final-stage celebration for map11: big fiery "you win!!!" text engulfed in UI flames,
/// mouse-repelled balloons, and 10x balloon spawning that never despawns.
/// </summary>
public class Map11Victory : MonoBehaviour
{
    [SerializeField] private float spawnInterval = 0.08f;
    [SerializeField] private int balloonsPerBurst = 50;
    [SerializeField] private float mouseRepelRadius = 2.5f;
    [SerializeField] private float mouseRepelForce = 7f;

    private static bool hookRegistered;
    private static Sprite cachedBalloonSprite;
    private static Sprite cachedPixelSprite;
    private static PhysicsMaterial2D cachedBounceMat;

    private readonly List<Rigidbody2D> balloonBodies = new List<Rigidbody2D>();
    private readonly List<UIFlame> uiFlames = new List<UIFlame>();

    private Canvas victoryCanvas;
    private Text winText;
    private RectTransform textRect;
    private Material spriteMaterial;
    private float nextSpawnTime;
    private float nextFlameTime;
    private float nextSpawnBoingTime;
    private float nextRepelBoingTime;
    private int crackleLoopHandle;

    private struct UIFlame
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float age;
        public float lifetime;
        public float startSize;
    }

    private static readonly Color[] BalloonColors =
    {
        new Color(1f, 0.22f, 0.25f, 1f),
        new Color(0.25f, 0.72f, 1f, 1f),
        new Color(1f, 0.88f, 0.2f, 1f),
        new Color(0.32f, 0.95f, 0.42f, 1f),
        new Color(0.95f, 0.35f, 0.95f, 1f),
        new Color(1f, 0.52f, 0.15f, 1f),
        new Color(0.35f, 0.95f, 0.88f, 1f)
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterHook()
    {
        if (hookRegistered) return;
        hookRegistered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInActiveScene()
    {
        EnsureForScene(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureForScene(scene);
    }

    private static void EnsureForScene(Scene scene)
    {
        if (!scene.name.Equals("map11", StringComparison.OrdinalIgnoreCase)) return;

        if (FindFirstObjectByType<Map11Victory>() == null)
        {
            GameObject obj = new GameObject("Map11Victory");
            obj.AddComponent<Map11Victory>();
        }
    }

    private void Start()
    {
        EnsureBalloonAssets();
        ResolveSpriteMaterial();
        CreateFieryWinText();

        SoundManager.Play(SfxId.VictoryFanfare, 0.95f);
        SoundManager.Play(SfxId.FireBurst, 0.65f);
        crackleLoopHandle = SoundManager.PlayLoop(SfxId.CampfireCrackle, volume: 0.35f);
    }

    private void OnDisable()
    {
        StopCrackleLoop();
    }

    private void OnDestroy()
    {
        StopCrackleLoop();
    }

    private void StopCrackleLoop()
    {
        if (crackleLoopHandle > 0)
        {
            SoundManager.StopLoop(crackleLoopHandle);
            crackleLoopHandle = 0;
        }
    }

    private void Update()
    {
        AnimateWinText();
        UpdateTextFlames();

        if (Time.time >= nextSpawnTime)
        {
            nextSpawnTime = Time.time + Mathf.Max(0.01f, spawnInterval);
            for (int i = 0; i < balloonsPerBurst; i++)
            {
                SpawnBalloon();
            }

            if (Time.time >= nextSpawnBoingTime)
            {
                nextSpawnBoingTime = Time.time + UnityEngine.Random.Range(0.35f, 0.55f);
                SoundManager.Play(SfxId.BalloonBoing, 0.35f, UnityEngine.Random.Range(0.85f, 1.25f));
            }
        }
    }

    private void FixedUpdate()
    {
        ApplyMouseRepel();
    }

    private void ApplyMouseRepel()
    {
        if (Mouse.current == null || Camera.main == null || balloonBodies.Count == 0) return;

        Camera cam = Camera.main;
        Vector2 screenPos = Mouse.current.position.ReadValue();
        float zDepth = cam.orthographic ? 0f : Mathf.Abs(cam.transform.position.z);
        Vector2 mouseWorld = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, zDepth));
        float radiusSq = mouseRepelRadius * mouseRepelRadius;
        bool repelledAny = false;

        for (int i = 0; i < balloonBodies.Count; i++)
        {
            Rigidbody2D rb = balloonBodies[i];
            if (rb == null) continue;

            Vector2 toBalloon = rb.position - mouseWorld;
            float distSq = toBalloon.sqrMagnitude;
            if (distSq > radiusSq) continue;

            float dist = Mathf.Sqrt(distSq);
            Vector2 dir = dist > 0.01f ? toBalloon / dist : Vector2.up;
            float strength = (1f - dist / mouseRepelRadius) * mouseRepelForce;
            rb.AddForce(dir * strength, ForceMode2D.Impulse);
            repelledAny = true;
        }

        if (repelledAny && Time.time >= nextRepelBoingTime)
        {
            nextRepelBoingTime = Time.time + 0.14f;
            SoundManager.PlayAt(SfxId.BalloonBoing, mouseWorld, 0.55f, UnityEngine.Random.Range(0.9f, 1.25f), 0.3f);
        }
    }

    private void CreateFieryWinText()
    {
        GameObject canvasObj = new GameObject("VictoryCanvas");
        canvasObj.transform.SetParent(transform, false);

        victoryCanvas = canvasObj.AddComponent<Canvas>();
        victoryCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        victoryCanvas.sortingOrder = 2000;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject textObj = new GameObject("YouWinText");
        textObj.transform.SetParent(canvasObj.transform, false);

        winText = textObj.AddComponent<Text>();
        winText.text = "you win!!!";
        winText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        winText.fontSize = 150;
        winText.fontStyle = FontStyle.Bold;
        winText.alignment = TextAnchor.MiddleCenter;
        winText.horizontalOverflow = HorizontalWrapMode.Overflow;
        winText.verticalOverflow = VerticalWrapMode.Overflow;
        winText.raycastTarget = false;
        winText.color = new Color(1f, 0.85f, 0.2f, 1f);

        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.03f, 0f, 1f);
        outline.effectDistance = new Vector2(6f, -6f);

        Shadow glow = textObj.AddComponent<Shadow>();
        glow.effectColor = new Color(1f, 0.28f, 0f, 0.9f);
        glow.effectDistance = new Vector2(0f, -12f);

        textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(0f, 140f);
        textRect.sizeDelta = new Vector2(1400f, 300f);
    }

    private void AnimateWinText()
    {
        if (winText == null || textRect == null) return;

        float t = Time.unscaledTime;
        float pulse = 1f + Mathf.Sin(t * 7f) * 0.08f;
        textRect.localScale = new Vector3(pulse, pulse, 1f);
        textRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 4.5f) * 3.5f);

        float flicker = 0.5f + 0.5f * Mathf.Sin(t * 18f);
        winText.color = Color.Lerp(
            new Color(1f, 0.32f, 0.05f, 1f),
            new Color(1f, 0.94f, 0.25f, 1f),
            flicker
        );
    }

    private void UpdateTextFlames()
    {
        if (victoryCanvas == null || textRect == null) return;

        float dt = Time.unscaledDeltaTime;
        if (Time.unscaledTime >= nextFlameTime)
        {
            nextFlameTime = Time.unscaledTime + 0.015f;
            for (int i = 0; i < 24; i++)
            {
                SpawnUIFlame(i % 4 == 0);
            }
        }

        for (int i = uiFlames.Count - 1; i >= 0; i--)
        {
            UIFlame f = uiFlames[i];
            f.age += dt;
            if (f.age >= f.lifetime || f.rect == null)
            {
                if (f.rect != null) Destroy(f.rect.gameObject);
                uiFlames.RemoveAt(i);
                continue;
            }

            float p = f.age / f.lifetime;
            f.rect.anchoredPosition += f.velocity * dt;
            float size = Mathf.Lerp(f.startSize, f.startSize * 0.15f, p);
            f.rect.sizeDelta = new Vector2(size, size);

            if (p < 0.45f)
            {
                f.image.color = Color.Lerp(new Color(1f, 0.96f, 0.4f, 0.95f), new Color(1f, 0.45f, 0.06f, 0.9f), p / 0.45f);
            }
            else
            {
                float fadeT = (p - 0.45f) / 0.55f;
                f.image.color = Color.Lerp(new Color(1f, 0.45f, 0.06f, 0.9f), new Color(0.55f, 0.08f, 0.02f, 0f), fadeT);
            }

            uiFlames[i] = f;
        }
    }

    private void SpawnUIFlame(bool inFront)
    {
        GameObject flameObj = new GameObject("TextFlame");
        flameObj.transform.SetParent(victoryCanvas.transform, false);
        if (!inFront)
            flameObj.transform.SetAsFirstSibling();

        Image img = flameObj.AddComponent<Image>();
        img.sprite = cachedPixelSprite;
        img.raycastTarget = false;

        RectTransform r = flameObj.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);

        Vector2 basePos = textRect.anchoredPosition;
        r.anchoredPosition = basePos + new Vector2(
            UnityEngine.Random.Range(-420f, 420f),
            UnityEngine.Random.Range(-70f, 55f)
        );
        float startSize = UnityEngine.Random.Range(38f, 95f);
        r.sizeDelta = new Vector2(startSize, startSize);

        uiFlames.Add(new UIFlame
        {
            rect = r,
            image = img,
            velocity = new Vector2(UnityEngine.Random.Range(-65f, 65f), UnityEngine.Random.Range(220f, 480f)),
            age = 0f,
            lifetime = UnityEngine.Random.Range(0.45f, 0.95f),
            startSize = startSize
        });
    }

    private void SpawnBalloon()
    {
        Camera cam = Camera.main;
        float centerX = 0f;
        float bottomY = -6f;
        float halfWidth = 10f;

        if (cam != null && cam.orthographic)
        {
            float camHeight = cam.orthographicSize * 2f;
            float camWidth = camHeight * cam.aspect;
            centerX = cam.transform.position.x;
            bottomY = cam.transform.position.y - cam.orthographicSize - 1.5f;
            halfWidth = camWidth * 0.55f;
        }

        Vector3 spawnPos = new Vector3(
            UnityEngine.Random.Range(centerX - halfWidth, centerX + halfWidth),
            bottomY + UnityEngine.Random.Range(-1f, 1f),
            0f
        );

        GameObject balloon = new GameObject("Balloon");
        balloon.transform.position = spawnPos;
        float scale = UnityEngine.Random.Range(0.8f, 1.8f);
        balloon.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = balloon.AddComponent<SpriteRenderer>();
        sr.sprite = cachedBalloonSprite;
        if (spriteMaterial != null)
            sr.sharedMaterial = spriteMaterial;
        sr.color = BalloonColors[UnityEngine.Random.Range(0, BalloonColors.Length)];
        sr.sortingOrder = UnityEngine.Random.Range(12, 25);

        CircleCollider2D col = balloon.AddComponent<CircleCollider2D>();
        col.radius = 0.38f;
        col.sharedMaterial = cachedBounceMat;

        Rigidbody2D rb = balloon.AddComponent<Rigidbody2D>();
        rb.gravityScale = -UnityEngine.Random.Range(0.25f, 0.65f);
        rb.linearDamping = 0.5f;
        rb.angularDamping = 0.5f;
        rb.linearVelocity = new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(2f, 6f));
        rb.angularVelocity = UnityEngine.Random.Range(-60f, 60f);

        balloonBodies.Add(rb);
    }

    private void ResolveSpriteMaterial()
    {
        GameObject asteroid = Resources.Load<GameObject>("asteroid");
        if (asteroid != null)
        {
            SpriteRenderer astSr = asteroid.GetComponentInChildren<SpriteRenderer>();
            if (astSr != null && astSr.sharedMaterial != null)
            {
                spriteMaterial = astSr.sharedMaterial;
                return;
            }
        }

        SpriteRenderer anySr = FindFirstObjectByType<SpriteRenderer>();
        if (anySr != null && anySr.sharedMaterial != null)
        {
            spriteMaterial = anySr.sharedMaterial;
            return;
        }

        Shader urp2d = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (urp2d == null) urp2d = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (urp2d != null)
            spriteMaterial = new Material(urp2d);
    }

    private static void EnsureBalloonAssets()
    {
        if (cachedBounceMat == null)
        {
            cachedBounceMat = new PhysicsMaterial2D("BalloonBounce")
            {
                bounciness = 0.75f,
                friction = 0.1f
            };
        }

        if (cachedPixelSprite == null)
        {
            Texture2D pTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pTex.filterMode = FilterMode.Point;
            pTex.SetPixel(0, 0, Color.white);
            pTex.Apply();
            cachedPixelSprite = Sprite.Create(pTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        if (cachedBalloonSprite != null) return;

        const int w = 16;
        const int h = 24;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color body = Color.white;
        Color highlight = new Color(1f, 1f, 1f, 1f);
        Color stringCol = new Color(0.85f, 0.85f, 0.85f, 0.9f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - 7.5f) / 6.2f;
                float dy = (y - 15.5f) / 7.2f;
                float dist = dx * dx + dy * dy;

                if (dist <= 1f)
                {
                    tex.SetPixel(x, y, (x == 5 && (y == 18 || y == 19)) ? highlight : body);
                }
                else if (y == 8 && (x == 7 || x == 8))
                {
                    tex.SetPixel(x, y, body);
                }
                else if (y >= 1 && y <= 7 && x == 7 + ((y % 2 == 0) ? 0 : 1))
                {
                    tex.SetPixel(x, y, stringCol);
                }
                else
                {
                    tex.SetPixel(x, y, clear);
                }
            }
        }

        tex.Apply();
        cachedBalloonSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }
}
