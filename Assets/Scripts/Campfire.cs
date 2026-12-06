using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Campfire that lets the player rest unlimited times by pressing E when nearby,
/// fading the screen to black, holding for 1 second, and fading back out.
/// </summary>
public class Campfire : MonoBehaviour
{
    [Header("Rest Settings")]
    [SerializeField] private float restRange = 3f;
    [SerializeField] private float fadeToBlackDuration = 0.4f;
    [SerializeField] private float blackHoldDuration = 1.0f;
    [SerializeField] private float fadeFromBlackDuration = 0.4f;
    [SerializeField] private int restsBeforeDeath = 5;

    private Transform playerTransform;
    private CharacterActionHandler playerActionHandler;
    private int restCount;
    private bool isResting;
    private int crackleLoopHandle;

    private void OnEnable()
    {
        if (crackleLoopHandle <= 0)
            crackleLoopHandle = SoundManager.PlayLoop(SfxId.CampfireCrackle, transform.position, spatialBlend: 0.75f);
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
        if (crackleLoopHandle <= 0) return;
        SoundManager.StopLoop(crackleLoopHandle);
        crackleLoopHandle = 0;
    }

    private void Update()
    {
        if (isResting) return;

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return;
        }

        var kb = Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist > restRange) return;

        restCount++;
        if (restsBeforeDeath > 0 && restCount >= restsBeforeDeath)
        {
            if (playerActionHandler == null)
                playerActionHandler = playerTransform.GetComponentInParent<CharacterActionHandler>();
            if (playerActionHandler != null && !playerActionHandler.IsDead)
                playerActionHandler.Die();
            return;
        }

        StartCoroutine(RestRoutine());
    }

    private IEnumerator RestRoutine()
    {
        isResting = true;
        SoundManager.Play(SfxId.CampfireHeal);

        GameObject fadeCanvasObj = new GameObject("CampfireFadeOverlay");
        Canvas canvas = fadeCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        GameObject panelObj = new GameObject("BlackPanel");
        panelObj.transform.SetParent(fadeCanvasObj.transform, false);
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0f);
        panelImage.raycastTarget = false;

        RectTransform rect = panelObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        yield return FadeAlpha(panelImage, 0f, 1f, fadeToBlackDuration);

        if (blackHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(blackHoldDuration);

        yield return FadeAlpha(panelImage, 1f, 0f, fadeFromBlackDuration);

        Destroy(fadeCanvasObj);
        isResting = false;
    }

    private static IEnumerator FadeAlpha(Image image, float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            image.color = new Color(0f, 0f, 0f, to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            image.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }

        image.color = new Color(0f, 0f, 0f, to);
    }

    private void FindPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
            playerActionHandler = player.GetComponent<CharacterActionHandler>();
            return;
        }

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
        {
            playerTransform = tagged.transform;
            playerActionHandler = tagged.GetComponent<CharacterActionHandler>();
        }
    }
}
