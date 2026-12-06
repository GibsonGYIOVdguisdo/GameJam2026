using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent screen-space HUD showing pixelized player health hearts at the top of the screen
/// with the active weapon displayed directly underneath across all maps.
/// </summary>
public class PlayerHUD : MonoBehaviour
{
    private static PlayerHUD instance;

    [Header("Target")]
    [SerializeField] private CharacterActionHandler playerActions;

    [Header("Layout")]
    [SerializeField] private Vector2 screenOffset = new Vector2(24f, -20f);
    [SerializeField] private Vector2 heartSize = new Vector2(48f, 44f);
    [SerializeField] private float heartSpacing = 8f;
    [SerializeField] private float weaponRowGap = 10f;

    [Header("Sprites (Optional Overrides)")]
    [SerializeField] private Sprite fullHeartSprite;
    [SerializeField] private Sprite emptyHeartSprite;

    [Header("Active Weapon")]
    [SerializeField] private Vector2 weaponIconSize = new Vector2(32f, 32f);
    [SerializeField] private string unarmedText = "Unarmed";

    private readonly List<Image> heartImages = new List<Image>();
    private GameObject hudRoot;
    private RectTransform heartsContainer;
    private RectTransform weaponPanelRect;
    private RectTransform weaponIconRect;
    private RectTransform weaponLabelRect;
    private Image weaponIconImage;
    private Text weaponNameText;

    private Texture2D generatedFullTex;
    private Texture2D generatedEmptyTex;
    private Texture2D generatedWhiteTex;
    private Sprite generatedFullSprite;
    private Sprite generatedEmptySprite;
    private Sprite generatedWhiteSprite;

    private bool isInitialized;
    private int lastHealth = -1;
    private int lastMaxHealth = -1;
    private Weapon lastWeapon;
    private bool hasInitializedWeapon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        EnsureInstance();
    }

    public static PlayerHUD EnsureInstance(CharacterActionHandler target = null)
    {
        if (instance == null)
        {
            instance = FindFirstObjectByType<PlayerHUD>();
        }

        if (instance == null)
        {
            GameObject hudObj = new GameObject("PlayerHUD");
            DontDestroyOnLoad(hudObj);
            instance = hudObj.AddComponent<PlayerHUD>();
        }

        instance.EnsureInitialized();

        if (target != null)
        {
            instance.Bind(target);
        }
        else if (instance.playerActions == null)
        {
            instance.TryBindPlayer();
        }

        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }

        EnsureInitialized();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EnsureInitialized();
        TryBindPlayer();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnbindPlayer();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UnbindPlayer();
        playerActions = null;
        lastHealth = -1;
        lastMaxHealth = -1;
        hasInitializedWeapon = false;
        TryBindPlayer();
    }

    private void Update()
    {
        if (playerActions == null)
        {
            TryBindPlayer();
            if (playerActions == null) return;
        }

        if (hudRoot != null && !hudRoot.activeSelf)
        {
            hudRoot.SetActive(true);
        }

        if (playerActions.health != lastHealth || playerActions.maxHealth != lastMaxHealth)
        {
            RefreshHealth(true);
        }

        if (!hasInitializedWeapon || playerActions.CurrentWeapon != lastWeapon)
        {
            RefreshWeapon(playerActions.CurrentWeapon);
        }
    }

    public void Bind(CharacterActionHandler target)
    {
        if (target == null) return;
        if (playerActions == target && lastMaxHealth >= 0 && hasInitializedWeapon) return;

        UnbindPlayer();
        playerActions = target;

        playerActions.OnDamage += HandleDamage;
        playerActions.OnDeath += HandleDeath;
        playerActions.OnWeaponChanged += HandleWeaponChanged;

        if (hudRoot != null)
        {
            hudRoot.SetActive(true);
        }

        RefreshHealth(true);
        RefreshWeapon(playerActions.CurrentWeapon);
    }

    private void TryBindPlayer()
    {
        if (playerActions != null)
        {
            Bind(playerActions);
            return;
        }

        CharacterActionHandler found = null;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            found = FindActionHandler(player.gameObject);
        }

        if (found == null)
        {
            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
            if (taggedPlayer != null)
            {
                found = FindActionHandler(taggedPlayer);
            }
        }

        if (found != null)
        {
            Bind(found);
        }
        else if (hudRoot != null)
        {
            hudRoot.SetActive(false);
        }
    }

    private void UnbindPlayer()
    {
        if (playerActions == null) return;

        playerActions.OnDamage -= HandleDamage;
        playerActions.OnDeath -= HandleDeath;
        playerActions.OnWeaponChanged -= HandleWeaponChanged;
    }

    private static CharacterActionHandler FindActionHandler(GameObject obj)
    {
        CharacterActionHandler handler = obj.GetComponent<CharacterActionHandler>();
        if (handler != null) return handler;

        handler = obj.GetComponentInChildren<CharacterActionHandler>();
        if (handler != null) return handler;

        return obj.GetComponentInParent<CharacterActionHandler>();
    }

    private void HandleDamage(int amount, int remainingHealth)
    {
        RefreshHealth(false);
    }

    private void HandleDeath()
    {
        RefreshHealth(false);
    }

    private void HandleWeaponChanged(Weapon weapon)
    {
        RefreshWeapon(weapon);
    }

    private void EnsureInitialized()
    {
        EnsureSprites();
        if (!isInitialized || hudRoot == null || heartsContainer == null)
        {
            BuildUI();
            isInitialized = true;
        }
    }

    private void RefreshHealth(bool forceRebuild)
    {
        if (playerActions == null || heartsContainer == null) return;

        EnsureSprites();

        int maxHp = Mathf.Max(1, playerActions.maxHealth);
        int hp = Mathf.Clamp(playerActions.health, 0, maxHp);

        if (forceRebuild || maxHp != lastMaxHealth || heartImages.Count != maxHp)
        {
            RebuildHeartIcons(maxHp);
            lastMaxHealth = maxHp;
        }

        Sprite full = fullHeartSprite != null ? fullHeartSprite : generatedFullSprite;
        Sprite empty = emptyHeartSprite != null ? emptyHeartSprite : generatedEmptySprite;

        for (int i = 0; i < heartImages.Count; i++)
        {
            if (heartImages[i] != null)
            {
                heartImages[i].sprite = i < hp ? full : empty;
                heartImages[i].enabled = true;
            }
        }

        lastHealth = hp;
    }

    private void RebuildHeartIcons(int count)
    {
        for (int i = 0; i < heartImages.Count; i++)
        {
            if (heartImages[i] != null)
            {
                Destroy(heartImages[i].gameObject);
            }
        }
        heartImages.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject heartObj = new GameObject($"Heart_{i + 1}", typeof(RectTransform));
            heartObj.transform.SetParent(heartsContainer, false);

            RectTransform rect = heartObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(i * (heartSize.x + heartSpacing), 0f);
            rect.sizeDelta = heartSize;

            Image img = heartObj.AddComponent<Image>();
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;

            heartImages.Add(img);
        }

        float totalWidth = count > 0 ? count * heartSize.x + (count - 1) * heartSpacing : 0f;
        heartsContainer.sizeDelta = new Vector2(totalWidth, heartSize.y);

        if (weaponPanelRect != null)
        {
            weaponPanelRect.anchoredPosition = new Vector2(0f, -(heartSize.y + weaponRowGap));
        }
    }

    private void RefreshWeapon(Weapon weapon)
    {
        lastWeapon = weapon;
        hasInitializedWeapon = true;

        string label = weapon != null && !string.IsNullOrEmpty(weapon.weaponName)
            ? weapon.weaponName
            : unarmedText;

        if (weaponNameText != null)
        {
            weaponNameText.text = label;
        }

        Sprite icon = ResolveWeaponIcon(weapon);
        bool hasIcon = icon != null;

        if (weaponIconImage != null)
        {
            weaponIconImage.gameObject.SetActive(hasIcon);
            if (hasIcon)
            {
                weaponIconImage.sprite = icon;
            }
        }

        if (weaponPanelRect != null && weaponNameText != null && weaponLabelRect != null)
        {
            const float padX = 12f;
            const float iconGap = 8f;
            const float panelHeight = 42f;

            float textLeft = hasIcon ? padX + weaponIconSize.x + iconGap : padX;
            float textWidth = Mathf.Max(60f, weaponNameText.preferredWidth + 4f);
            float totalWidth = textLeft + textWidth + padX;

            weaponLabelRect.anchoredPosition = new Vector2(textLeft, 0f);
            weaponLabelRect.sizeDelta = new Vector2(textWidth, panelHeight);
            weaponPanelRect.sizeDelta = new Vector2(totalWidth, panelHeight);
        }
    }

    private static Sprite ResolveWeaponIcon(Weapon weapon)
    {
        if (weapon == null) return null;
        if (weapon.weaponSprite != null) return weapon.weaponSprite;

        if (weapon.weaponPrefab != null)
        {
            SpriteRenderer sr = weapon.weaponPrefab.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null)
            {
                return sr.sprite;
            }
        }

        return null;
    }

    private void BuildUI()
    {
        if (hudRoot != null)
        {
            Destroy(hudRoot);
            hudRoot = null;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
        }
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = gameObject.AddComponent<CanvasScaler>();
        }
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject rootObj = new GameObject("TopHUD", typeof(RectTransform));
        rootObj.transform.SetParent(transform, false);
        hudRoot = rootObj;

        RectTransform rootRect = rootObj.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = screenOffset;
        rootRect.sizeDelta = new Vector2(400f, 120f);

        // Pixelized hearts row (created directly with RectTransform so reference stays valid)
        GameObject heartsObj = new GameObject("HeartsRow", typeof(RectTransform));
        heartsObj.transform.SetParent(rootObj.transform, false);
        heartsContainer = heartsObj.GetComponent<RectTransform>();
        heartsContainer.anchorMin = new Vector2(0f, 1f);
        heartsContainer.anchorMax = new Vector2(0f, 1f);
        heartsContainer.pivot = new Vector2(0f, 1f);
        heartsContainer.anchoredPosition = Vector2.zero;
        heartsContainer.sizeDelta = new Vector2(160f, heartSize.y);

        // Active weapon row directly below hearts
        GameObject weaponObj = new GameObject("ActiveWeaponPanel", typeof(RectTransform));
        weaponObj.transform.SetParent(rootObj.transform, false);
        weaponPanelRect = weaponObj.GetComponent<RectTransform>();
        weaponPanelRect.anchorMin = new Vector2(0f, 1f);
        weaponPanelRect.anchorMax = new Vector2(0f, 1f);
        weaponPanelRect.pivot = new Vector2(0f, 1f);
        weaponPanelRect.anchoredPosition = new Vector2(0f, -(heartSize.y + weaponRowGap));
        weaponPanelRect.sizeDelta = new Vector2(160f, 42f);

        Image weaponFrame = weaponObj.AddComponent<Image>();
        weaponFrame.sprite = generatedWhiteSprite;
        weaponFrame.color = new Color(0.22f, 0.18f, 0.24f, 0.9f);
        weaponFrame.raycastTarget = false;

        GameObject innerBgObj = new GameObject("InnerBackground", typeof(RectTransform));
        innerBgObj.transform.SetParent(weaponObj.transform, false);
        RectTransform innerBgRect = innerBgObj.GetComponent<RectTransform>();
        innerBgRect.anchorMin = Vector2.zero;
        innerBgRect.anchorMax = Vector2.one;
        innerBgRect.offsetMin = new Vector2(2f, 2f);
        innerBgRect.offsetMax = new Vector2(-2f, -2f);

        Image innerBg = innerBgObj.AddComponent<Image>();
        innerBg.sprite = generatedWhiteSprite;
        innerBg.color = new Color(0.07f, 0.07f, 0.09f, 0.88f);
        innerBg.raycastTarget = false;

        GameObject iconObj = new GameObject("WeaponIcon", typeof(RectTransform));
        iconObj.transform.SetParent(weaponObj.transform, false);
        weaponIconRect = iconObj.GetComponent<RectTransform>();
        weaponIconRect.anchorMin = new Vector2(0f, 0.5f);
        weaponIconRect.anchorMax = new Vector2(0f, 0.5f);
        weaponIconRect.pivot = new Vector2(0f, 0.5f);
        weaponIconRect.anchoredPosition = new Vector2(12f, 0f);
        weaponIconRect.sizeDelta = weaponIconSize;

        weaponIconImage = iconObj.AddComponent<Image>();
        weaponIconImage.preserveAspect = true;
        weaponIconImage.raycastTarget = false;
        iconObj.SetActive(false);

        GameObject labelObj = new GameObject("WeaponName", typeof(RectTransform));
        labelObj.transform.SetParent(weaponObj.transform, false);
        weaponLabelRect = labelObj.GetComponent<RectTransform>();
        weaponLabelRect.anchorMin = new Vector2(0f, 0.5f);
        weaponLabelRect.anchorMax = new Vector2(0f, 0.5f);
        weaponLabelRect.pivot = new Vector2(0f, 0.5f);
        weaponLabelRect.anchoredPosition = new Vector2(12f, 0f);
        weaponLabelRect.sizeDelta = new Vector2(120f, 42f);

        weaponNameText = labelObj.AddComponent<Text>();
        weaponNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        weaponNameText.fontSize = 21;
        weaponNameText.fontStyle = FontStyle.Bold;
        weaponNameText.alignment = TextAnchor.MiddleLeft;
        weaponNameText.color = new Color(1f, 0.94f, 0.75f, 1f);
        weaponNameText.horizontalOverflow = HorizontalWrapMode.Overflow;
        weaponNameText.verticalOverflow = VerticalWrapMode.Overflow;
        weaponNameText.raycastTarget = false;
        weaponNameText.text = unarmedText;

        Shadow textShadow = labelObj.AddComponent<Shadow>();
        textShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        textShadow.effectDistance = new Vector2(2f, -2f);
    }

    private void EnsureSprites()
    {
        if (generatedWhiteSprite == null)
        {
            generatedWhiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            generatedWhiteTex.SetPixel(0, 0, Color.white);
            generatedWhiteTex.Apply();
            generatedWhiteSprite = Sprite.Create(
                generatedWhiteTex,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f,
                0,
                SpriteMeshType.FullRect
            );
        }

        if (fullHeartSprite == null && generatedFullSprite == null)
        {
            generatedFullTex = CreatePixelHeartTexture(
                new Color(0.95f, 0.16f, 0.22f, 1f),
                new Color(1f, 0.8f, 0.82f, 1f),
                new Color(0.14f, 0.03f, 0.06f, 1f)
            );
            generatedFullSprite = CreatePointSprite(generatedFullTex);
        }

        if (emptyHeartSprite == null && generatedEmptySprite == null)
        {
            generatedEmptyTex = CreatePixelHeartTexture(
                new Color(0.24f, 0.2f, 0.25f, 0.85f),
                new Color(0.35f, 0.3f, 0.36f, 0.85f),
                new Color(0.08f, 0.06f, 0.09f, 0.95f)
            );
            generatedEmptySprite = CreatePointSprite(generatedEmptyTex);
        }
    }

    private static Texture2D CreatePixelHeartTexture(Color fill, Color highlight, Color outline)
    {
        string[] rows =
        {
            "..OOO.OOO..",
            ".ORRROORRO.",
            "ORWRRRRRRRO",
            "ORWRRRRRRRO",
            "ORRRRRRRRRO",
            ".ORRRRRRRO.",
            "..ORRRRRO..",
            "...ORRRO...",
            "....ORO....",
            ".....O....."
        };

        int height = rows.Length;
        int width = rows[0].Length;

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < height; y++)
        {
            string row = rows[height - 1 - y];
            for (int x = 0; x < width; x++)
            {
                char c = row[x];
                Color pixel = c switch
                {
                    'O' => outline,
                    'R' => fill,
                    'W' => highlight,
                    _ => clear
                };
                tex.SetPixel(x, y, pixel);
            }
        }

        tex.Apply();
        return tex;
    }

    private static Sprite CreatePointSprite(Texture2D tex)
    {
        return Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            1f,
            0,
            SpriteMeshType.FullRect
        );
    }

    private void OnDestroy()
    {
        UnbindPlayer();

        if (instance == this)
        {
            instance = null;
        }

        if (generatedFullSprite != null) Destroy(generatedFullSprite);
        if (generatedEmptySprite != null) Destroy(generatedEmptySprite);
        if (generatedWhiteSprite != null) Destroy(generatedWhiteSprite);
        if (generatedFullTex != null) Destroy(generatedFullTex);
        if (generatedEmptyTex != null) Destroy(generatedEmptyTex);
        if (generatedWhiteTex != null) Destroy(generatedWhiteTex);
    }
}
