using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime screen-space boss health bar UI with smooth damage-trail catchup and fade-out.
/// </summary>
public class BossHealthBarUI : MonoBehaviour
{
    static BossHealthBarUI instance;
    static Sprite sharedWhiteSprite;

    CanvasGroup canvasGroup;
    Text bossNameText;
    Text hpText;
    Image fillBar;
    Image trailBar;

    float targetFill = 1f;
    float trailFill = 1f;
    CharacterActionHandler trackedHandler;
    Coroutine fadeRoutine;

    public static BossHealthBarUI Show(string bossName, CharacterActionHandler handler)
    {
        BossHealthBarUI ui = EnsureInstance();
        ui.Bind(bossName, handler);
        return ui;
    }

    public static void HideActive()
    {
        if (instance != null)
        {
            instance.Hide();
        }
    }

    static BossHealthBarUI EnsureInstance()
    {
        if (instance != null) return instance;

        instance = FindFirstObjectByType<BossHealthBarUI>();
        if (instance != null)
        {
            if (instance.canvasGroup == null)
            {
                instance.BuildUI();
            }
            return instance;
        }

        GameObject root = new GameObject("BossHealthBarUI");
        instance = root.AddComponent<BossHealthBarUI>();
        instance.BuildUI();
        return instance;
    }

    public static Sprite GetSharedWhiteSprite()
    {
        if (sharedWhiteSprite != null) return sharedWhiteSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        sharedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return sharedWhiteSprite;
    }

    void OnDestroy()
    {
        Unbind();
        if (instance == this)
        {
            instance = null;
        }
    }

    void Update()
    {
        if (trailBar == null) return;

        if (trailFill > targetFill)
        {
            trailFill = Mathf.MoveTowards(trailFill, targetFill, Time.deltaTime * 0.65f);
            trailBar.fillAmount = trailFill;
        }
        else if (trailFill < targetFill)
        {
            trailFill = targetFill;
            trailBar.fillAmount = trailFill;
        }
    }

    public void Bind(string bossName, CharacterActionHandler handler)
    {
        Unbind();

        if (canvasGroup == null)
        {
            BuildUI();
        }

        trackedHandler = handler;
        if (trackedHandler != null)
        {
            trackedHandler.OnDamage += HandleTrackedDamage;
            trackedHandler.OnDeath += HandleTrackedDeath;
            UpdateHealth(trackedHandler.health, trackedHandler.maxHealth);
        }
        else
        {
            UpdateHealth(1, 1);
        }

        if (bossNameText != null)
        {
            bossNameText.text = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        trailFill = targetFill;
        if (trailBar != null)
        {
            trailBar.fillAmount = trailFill;
        }

        gameObject.SetActive(true);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    public void Bind(string bossName, int currentHealth, int maxHealth)
    {
        Unbind();

        if (canvasGroup == null)
        {
            BuildUI();
        }

        if (bossNameText != null)
        {
            bossNameText.text = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName;
        }

        UpdateHealth(currentHealth, maxHealth);
        trailFill = targetFill;
        if (trailBar != null)
        {
            trailBar.fillAmount = trailFill;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        gameObject.SetActive(true);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    public void UpdateHealth(int currentHealth, int maxHealth)
    {
        int safeMax = Mathf.Max(1, maxHealth);
        int clampedCurrent = Mathf.Clamp(currentHealth, 0, safeMax);
        targetFill = (float)clampedCurrent / safeMax;

        if (fillBar != null)
        {
            fillBar.fillAmount = targetFill;
        }

        if (hpText != null)
        {
            hpText.text = $"{clampedCurrent} / {safeMax}";
        }
    }

    public void Hide(float fadeDuration = 0.45f)
    {
        Unbind();

        if (!gameObject.activeInHierarchy || canvasGroup == null) return;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }
        fadeRoutine = StartCoroutine(FadeOutRoutine(fadeDuration));
    }

    void Unbind()
    {
        if (trackedHandler != null)
        {
            trackedHandler.OnDamage -= HandleTrackedDamage;
            trackedHandler.OnDeath -= HandleTrackedDeath;
            trackedHandler = null;
        }
    }

    void HandleTrackedDamage(int amount, int remainingHealth)
    {
        if (trackedHandler != null)
        {
            UpdateHealth(remainingHealth, trackedHandler.maxHealth);
        }
    }

    void HandleTrackedDeath()
    {
        UpdateHealth(0, trackedHandler != null ? trackedHandler.maxHealth : 1);
        Hide(0.45f);
    }

    IEnumerator FadeOutRoutine(float duration)
    {
        float startAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
        if (duration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration));
                }
                yield return null;
            }
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
        fadeRoutine = null;
    }

    void BuildUI()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject containerObj = new GameObject("BossBarContainer");
        containerObj.transform.SetParent(transform, false);

        canvasGroup = containerObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        RectTransform containerRect = containerObj.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0f);
        containerRect.anchorMax = new Vector2(0.5f, 0f);
        containerRect.pivot = new Vector2(0.5f, 0f);
        containerRect.anchoredPosition = new Vector2(0f, 34f);
        containerRect.sizeDelta = new Vector2(680f, 74f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Sprite whiteSprite = GetSharedWhiteSprite();

        // Boss title label
        GameObject nameObj = new GameObject("BossName");
        nameObj.transform.SetParent(containerObj.transform, false);
        bossNameText = nameObj.AddComponent<Text>();
        bossNameText.font = font;
        bossNameText.fontSize = 28;
        bossNameText.fontStyle = FontStyle.Bold;
        bossNameText.alignment = TextAnchor.MiddleLeft;
        bossNameText.color = new Color(1f, 0.94f, 0.82f, 1f);
        bossNameText.raycastTarget = false;

        Shadow nameShadow = nameObj.AddComponent<Shadow>();
        nameShadow.effectColor = new Color(0.18f, 0.03f, 0.01f, 0.95f);
        nameShadow.effectDistance = new Vector2(2f, -2f);

        RectTransform nameRect = nameObj.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(0.75f, 1f);
        nameRect.pivot = new Vector2(0f, 1f);
        nameRect.anchoredPosition = new Vector2(4f, 0f);
        nameRect.sizeDelta = new Vector2(0f, 34f);

        // Numeric HP label
        GameObject hpObj = new GameObject("BossHP");
        hpObj.transform.SetParent(containerObj.transform, false);
        hpText = hpObj.AddComponent<Text>();
        hpText.font = font;
        hpText.fontSize = 22;
        hpText.fontStyle = FontStyle.Bold;
        hpText.alignment = TextAnchor.MiddleRight;
        hpText.color = new Color(1f, 0.82f, 0.62f, 0.95f);
        hpText.raycastTarget = false;

        Shadow hpShadow = hpObj.AddComponent<Shadow>();
        hpShadow.effectColor = new Color(0.15f, 0.02f, 0.01f, 0.95f);
        hpShadow.effectDistance = new Vector2(2f, -2f);

        RectTransform hpRect = hpObj.GetComponent<RectTransform>();
        hpRect.anchorMin = new Vector2(0.65f, 1f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.pivot = new Vector2(1f, 1f);
        hpRect.anchoredPosition = new Vector2(-4f, -2f);
        hpRect.sizeDelta = new Vector2(0f, 32f);

        // Outer frame
        GameObject frameObj = new GameObject("BarFrame");
        frameObj.transform.SetParent(containerObj.transform, false);
        Image frameImg = frameObj.AddComponent<Image>();
        frameImg.sprite = whiteSprite;
        frameImg.color = new Color(0.24f, 0.07f, 0.04f, 0.95f);
        frameImg.raycastTarget = false;

        RectTransform frameRect = frameObj.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 0f);
        frameRect.anchorMax = new Vector2(1f, 0f);
        frameRect.pivot = new Vector2(0.5f, 0f);
        frameRect.anchoredPosition = new Vector2(0f, 4f);
        frameRect.sizeDelta = new Vector2(0f, 28f);

        // Dark charcoal inner background
        GameObject bgObj = new GameObject("BarBackground");
        bgObj.transform.SetParent(frameObj.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = whiteSprite;
        bgImg.color = new Color(0.08f, 0.04f, 0.04f, 0.95f);
        bgImg.raycastTarget = false;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(4f, 4f);
        bgRect.offsetMax = new Vector2(-4f, -4f);

        // Delayed damage trail bar
        GameObject trailObj = new GameObject("BarTrail");
        trailObj.transform.SetParent(bgObj.transform, false);
        trailBar = trailObj.AddComponent<Image>();
        trailBar.sprite = whiteSprite;
        trailBar.type = Image.Type.Filled;
        trailBar.fillMethod = Image.FillMethod.Horizontal;
        trailBar.fillOrigin = (int)Image.OriginHorizontal.Left;
        trailBar.color = new Color(1f, 0.72f, 0.18f, 0.95f);
        trailBar.raycastTarget = false;

        RectTransform trailRect = trailObj.GetComponent<RectTransform>();
        trailRect.anchorMin = Vector2.zero;
        trailRect.anchorMax = Vector2.one;
        trailRect.offsetMin = Vector2.zero;
        trailRect.offsetMax = Vector2.zero;

        // Primary foreground fill bar
        GameObject fillObj = new GameObject("BarFill");
        fillObj.transform.SetParent(bgObj.transform, false);
        fillBar = fillObj.AddComponent<Image>();
        fillBar.sprite = whiteSprite;
        fillBar.type = Image.Type.Filled;
        fillBar.fillMethod = Image.FillMethod.Horizontal;
        fillBar.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillBar.color = new Color(0.95f, 0.24f, 0.08f, 1f);
        fillBar.raycastTarget = false;

        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }
}
