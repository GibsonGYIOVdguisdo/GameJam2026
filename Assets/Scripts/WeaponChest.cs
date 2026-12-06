using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Cainos.PixelArtPlatformer_VillageProps;

[RequireComponent(typeof(Collider2D))]
public class WeaponChest : MonoBehaviour
{
    [Header("Loot")]
    public Weapon weapon;
    public bool autoEquip = true;

    [Header("Reveal Animation")]
    public float revealDuration = 1f;
    public float startHeight = 0.75f;
    public float endHeight = 1.55f;
    public float labelHeightOffset = 0.55f;

    Chest chest;
    Animator animator;
    bool isOpened;

    void Awake()
    {
        chest = GetComponent<Chest>();
        animator = GetComponent<Animator>();

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isOpened) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        if (weapon == null)
        {
            Debug.LogWarning("WeaponChest has no Weapon assigned!", this);
            return;
        }

        CharacterActionHandler actionHandler = player.GetComponentInParent<CharacterActionHandler>();
        if (actionHandler == null) return;

        StartCoroutine(OpenAndRevealRoutine(actionHandler));
    }

    IEnumerator OpenAndRevealRoutine(CharacterActionHandler actionHandler)
    {
        isOpened = true;
        SoundManager.PlayAt(SfxId.ChestOpen, transform.position);

        if (chest != null)
        {
            chest.Open();
        }
        else if (animator != null)
        {
            animator.SetBool("IsOpened", true);
        }

        GameObject previewRoot = CreateWeaponPreview();

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, revealDuration);
        Vector3 basePos = transform.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float y = Mathf.Lerp(startHeight, endHeight, eased);
            previewRoot.transform.position = basePos + new Vector3(0f, y, 0f);
            yield return null;
        }

        Destroy(previewRoot);

        if (actionHandler != null)
        {
            SoundManager.Play(SfxId.WeaponPickup);

            if (!actionHandler.weapons.Contains(weapon))
            {
                actionHandler.weapons.Add(weapon);
            }

            if (autoEquip)
            {
                actionHandler.EquipWeapon(weapon);
            }
        }

        WeaponPickupUI.Show(weapon);
    }

    GameObject CreateWeaponPreview()
    {
        GameObject root = new GameObject("WeaponRevealPreview");
        root.transform.position = transform.position + new Vector3(0f, startHeight, 0f);

        if (weapon.weaponPrefab != null)
        {
            GameObject visual = Instantiate(weapon.weaponPrefab, Vector3.zero, Quaternion.identity);
            Vector3 baseScale = visual.transform.localScale;
            if (weapon.autoFitVisualSize && weapon.targetVisualSize > 0f)
            {
                float maxDim = GetMaxSpriteDimension(visual);
                if (maxDim > 0.0001f)
                {
                    float scaleFactor = weapon.targetVisualSize / maxDim;
                    baseScale = new Vector3(baseScale.x * scaleFactor, baseScale.y * scaleFactor, baseScale.z);
                }
            }

            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.Scale(baseScale, weapon.visualScale);

            foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingOrder += 20;
            }
        }
        else if (weapon.weaponSprite != null)
        {
            GameObject spriteObj = new GameObject("Sprite");
            spriteObj.transform.SetParent(root.transform, false);

            SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
            sr.sprite = weapon.weaponSprite;
            sr.sortingOrder = 20;

            if (weapon.autoFitVisualSize && weapon.targetVisualSize > 0f)
            {
                Vector3 size = weapon.weaponSprite.bounds.size;
                float maxDim = Mathf.Max(size.x, size.y);
                if (maxDim > 0.0001f)
                {
                    float scaleFactor = weapon.targetVisualSize / maxDim;
                    spriteObj.transform.localScale = new Vector3(scaleFactor, scaleFactor, 1f);
                }
            }
        }

        CreateNameLabel(root.transform);
        return root;
    }

    void CreateNameLabel(Transform parent)
    {
        GameObject canvasObj = new GameObject("NameLabel");
        canvasObj.transform.SetParent(parent, false);
        canvasObj.transform.localPosition = new Vector3(0f, labelHeightOffset, 0f);
        canvasObj.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 25;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(300f, 60f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = weapon.weaponName;
        label.fontSize = 36;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;

        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    static float GetMaxSpriteDimension(GameObject root)
    {
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(false);
        if (renderers.Length == 0) return 0f;

        bool hasBounds = false;
        Bounds combined = default;
        foreach (SpriteRenderer sr in renderers)
        {
            if (sr.sprite == null) continue;
            if (!hasBounds)
            {
                combined = sr.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(sr.bounds);
            }
        }

        return hasBounds ? Mathf.Max(combined.size.x, combined.size.y) : 0f;
    }
}
