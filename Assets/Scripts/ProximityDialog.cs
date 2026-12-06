using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Displays a configurable message above this GameObject when the player is within range.
/// </summary>
public class ProximityDialog : MonoBehaviour
{
    [Header("Dialog Settings")]
    [TextArea(2, 5)]
    [SerializeField] private string[] messages = { "Hello!" };
    [SerializeField] private float range = 3f;
    [SerializeField] private float horizontalOffset = 0f;
    [SerializeField] private float verticalOffset = 1.5f;

    [Header("Timing")]
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float displayDuration = 3f;
    [SerializeField] private float fadeOutDuration = 0.25f;

    [Header("Appearance")]
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.75f);
    [SerializeField] private float cornerRadius = 14f;
    [SerializeField] private float borderFade = 12f;

    [Header("Optional UI Override")]
    [Tooltip("Leave empty to auto-generate a world-space text bubble above this object.")]
    [SerializeField] private GameObject dialogRoot;
    [SerializeField] private Text dialogText;

    [Header("Events")]
    public UnityEvent<string> onDialogMessage;

    private Transform playerTransform;
    private CharacterActionHandler actionHandler;
    private bool wasInRange;
    private bool isFadingOut;
    private CanvasGroup canvasGroup;
    private Coroutine dialogRoutine;
    private Coroutine blipRoutine;
    private Texture2D generatedTexture;
    private Sprite generatedSprite;

    private void Awake()
    {
        actionHandler = GetComponentInParent<CharacterActionHandler>();
        EnsureDialogUI();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
        SetVisible(false);
    }

    private void Update()
    {
        if (actionHandler != null && actionHandler.IsDead)
        {
            if (wasInRange || (dialogRoot != null && dialogRoot.activeSelf))
            {
                wasInRange = false;
                HideDialog();
            }
            return;
        }

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        bool inRange = distance <= range;

        if (inRange && !wasInRange)
        {
            wasInRange = true;
            ShowDialog();
        }
        else if (!inRange && wasInRange)
        {
            wasInRange = false;
            FadeOutEarly();
        }
    }

    public void ShowDialog()
    {
        if (actionHandler != null && actionHandler.IsDead) return;
        if (messages == null || messages.Length == 0) return;

        string chosenMessage = messages[Random.Range(0, messages.Length)];

        if (dialogText != null)
        {
            dialogText.text = chosenMessage;
        }

        if (dialogRoutine != null)
        {
            StopCoroutine(dialogRoutine);
        }

        if (blipRoutine != null)
        {
            StopCoroutine(blipRoutine);
            blipRoutine = null;
        }

        isFadingOut = false;
        SetVisible(true);
        SoundManager.PlayAt(SfxId.DialogOpen, transform.position);
        onDialogMessage?.Invoke(chosenMessage);
        dialogRoutine = StartCoroutine(ShowRoutine());
    }

    public void HideDialog()
    {
        if (dialogRoutine != null)
        {
            StopCoroutine(dialogRoutine);
            dialogRoutine = null;
        }

        if (blipRoutine != null)
        {
            StopCoroutine(blipRoutine);
            blipRoutine = null;
        }

        isFadingOut = false;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        SetVisible(false);
    }

    private void FadeOutEarly()
    {
        if (dialogRoot == null || !dialogRoot.activeSelf || isFadingOut) return;

        if (dialogRoutine != null)
        {
            StopCoroutine(dialogRoutine);
        }

        if (blipRoutine != null)
        {
            StopCoroutine(blipRoutine);
            blipRoutine = null;
        }

        dialogRoutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        isFadingOut = false;

        blipRoutine = StartCoroutine(PlayDialogBlipsRoutine());

        if (canvasGroup != null)
        {
            yield return FadeCanvasGroup(0f, 1f, fadeInDuration);
        }

        if (displayDuration > 0f)
        {
            yield return new WaitForSeconds(displayDuration);
        }

        if (blipRoutine != null)
        {
            StopCoroutine(blipRoutine);
        }

        yield return FadeOutRoutine();
    }

    private IEnumerator PlayDialogBlipsRoutine()
    {
        const int blipCount = 3;
        const float blipInterval = 0.07f;

        for (int i = 0; i < blipCount; i++)
        {
            yield return new WaitForSeconds(blipInterval);
            if (isFadingOut) yield break;
            SoundManager.PlayAt(SfxId.DialogBlip, transform.position);
        }
    }

    private IEnumerator FadeOutRoutine()
    {
        isFadingOut = true;

        if (canvasGroup != null)
        {
            yield return FadeCanvasGroup(canvasGroup.alpha, 0f, fadeOutDuration * canvasGroup.alpha);
        }

        SetVisible(false);
        isFadingOut = false;
        dialogRoutine = null;
    }

    private IEnumerator FadeCanvasGroup(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            canvasGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        canvasGroup.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = to;
    }

    private void SetVisible(bool visible)
    {
        if (dialogRoot != null)
        {
            dialogRoot.SetActive(visible);
        }
    }

    private void FindPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
            return;
        }

        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (taggedPlayer != null)
        {
            playerTransform = taggedPlayer.transform;
        }
    }

    private void EnsureDialogUI()
    {
        if (dialogRoot != null)
        {
            if (dialogText == null)
            {
                dialogText = dialogRoot.GetComponentInChildren<Text>(true);
            }
            canvasGroup = dialogRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = dialogRoot.AddComponent<CanvasGroup>();
            }
            return;
        }

        GameObject canvasObj = new GameObject("DialogCanvas");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(horizontalOffset, verticalOffset, 0f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(220f, 70f);
        canvasRect.localScale = Vector3.one * 0.015f;

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = backgroundColor;
        bgImage.sprite = CreateRoundedFadeSprite(220, 70, cornerRadius, borderFade);
        bgImage.type = Image.Type.Sliced;

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        GameObject textObj = new GameObject("MessageText");
        textObj.transform.SetParent(bgObj.transform, false);
        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = (messages != null && messages.Length > 0) ? messages[0] : string.Empty;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        float padX = Mathf.Max(14f, cornerRadius * 0.5f + borderFade);
        float padY = Mathf.Max(8f, borderFade * 0.75f);
        textRect.offsetMin = new Vector2(padX, padY);
        textRect.offsetMax = new Vector2(-padX, -padY);

        dialogRoot = canvasObj;
        dialogText = text;
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
    }

    private Sprite CreateRoundedFadeSprite(int width, int height, float radius, float fade)
    {
        float maxRadius = Mathf.Min(width, height) * 0.5f - 1f;
        float clampedFade = Mathf.Clamp(fade, 0f, maxRadius);
        float clampedRadius = Mathf.Clamp(radius, 0f, maxRadius - clampedFade);

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float innerW = Mathf.Max(0f, halfW - clampedRadius - clampedFade);
        float innerH = Mathf.Max(0f, halfH - clampedRadius - clampedFade);

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            float py = (y + 0.5f) - halfH;
            float dy = Mathf.Max(Mathf.Abs(py) - innerH, 0f);

            for (int x = 0; x < width; x++)
            {
                float px = (x + 0.5f) - halfW;
                float dx = Mathf.Max(Mathf.Abs(px) - innerW, 0f);

                // Signed distance to the outer rounded rectangle (0 at outer edge, negative inside)
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - (clampedRadius + clampedFade);

                float alpha;
                if (clampedFade <= 0.001f)
                {
                    alpha = dist <= 0f ? 1f : 0f;
                }
                else
                {
                    float t = Mathf.Clamp01(-dist / clampedFade);
                    alpha = Mathf.SmoothStep(0f, 1f, t);
                }

                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        float border = Mathf.Floor(clampedRadius + clampedFade);
        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border)
        );

        generatedTexture = tex;
        generatedSprite = sprite;
        return sprite;
    }

    private void OnDestroy()
    {
        if (generatedSprite != null) Destroy(generatedSprite);
        if (generatedTexture != null) Destroy(generatedTexture);
    }

    private void OnValidate()
    {
        if (dialogRoot != null)
        {
            dialogRoot.transform.localPosition = new Vector3(horizontalOffset, verticalOffset, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);

        Gizmos.color = Color.yellow;
        Vector3 bubbleCenter = transform.TransformPoint(new Vector3(horizontalOffset, verticalOffset, 0f));
        Gizmos.DrawWireCube(bubbleCenter, new Vector3(220f * 0.015f, 70f * 0.015f, 0.01f));
    }
}
