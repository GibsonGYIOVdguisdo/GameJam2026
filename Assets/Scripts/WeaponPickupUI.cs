using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class WeaponPickupUI : MonoBehaviour
{
    static WeaponPickupUI instance;

    [SerializeField] float displayDuration = 2.5f;
    [SerializeField] float fadeDuration = 0.4f;

    CanvasGroup canvasGroup;
    Text messageText;
    Coroutine hideRoutine;

    public static void Show(Weapon weapon)
    {
        if (weapon == null) return;
        EnsureInstance().ShowMessage($"Picked up weapon\n+1 {weapon.weaponName}");
    }

    public static void Show(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        EnsureInstance().ShowMessage(message);
    }

    static WeaponPickupUI EnsureInstance()
    {
        if (instance != null) return instance;

        instance = FindFirstObjectByType<WeaponPickupUI>();
        if (instance != null) return instance;

        GameObject root = new GameObject("WeaponPickupUI");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<WeaponPickupUI>();
        instance.BuildDefaultUI();
        return instance;
    }

    void BuildDefaultUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject panelObj = new GameObject("Banner");
        panelObj.transform.SetParent(transform, false);

        Image bg = panelObj.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.1f, 0.85f);
        bg.raycastTarget = false;

        canvasGroup = panelObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.82f);
        panelRect.anchorMax = new Vector2(0.5f, 0.82f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(520f, 110f);

        GameObject textObj = new GameObject("Message");
        textObj.transform.SetParent(panelObj.transform, false);

        messageText = textObj.AddComponent<Text>();
        messageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        messageText.fontSize = 28;
        messageText.fontStyle = FontStyle.Bold;
        messageText.alignment = TextAnchor.MiddleCenter;
        messageText.color = new Color(1f, 0.92f, 0.55f, 1f);
        messageText.raycastTarget = false;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 10f);
        textRect.offsetMax = new Vector2(-16f, -10f);
    }

    void ShowMessage(string message)
    {
        if (canvasGroup == null || messageText == null)
        {
            BuildDefaultUI();
        }

        messageText.text = message;
        canvasGroup.alpha = 1f;

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
        }
        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        hideRoutine = null;
    }
}
