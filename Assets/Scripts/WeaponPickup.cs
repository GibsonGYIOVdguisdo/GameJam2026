using UnityEngine;
using UnityEngine.UI;

public class WeaponPickup : MonoBehaviour
{
    public Weapon weapon;
    public bool autoEquip = true;

    Vector3 startPos;
    bool collected;

    public static WeaponPickup Spawn(Weapon weapon, Vector3 position, bool autoEquip = true, string displayName = null)
    {
        if (weapon == null) return null;

        GameObject obj = new GameObject($"WeaponPickup_{weapon.weaponName}");
        obj.transform.position = position;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        if (weapon.weaponSprite != null)
        {
            sr.sprite = weapon.weaponSprite;
        }
        else
        {
            bool isFire = weapon is FireWeapon;
            sr.sprite = WaterProjectile.GetSharedWaterSprite();
            sr.color = isFire
                ? new Color(1f, 0.42f, 0.08f, 1f)
                : new Color(0.25f, 0.82f, 1f, 1f);
            obj.transform.localScale = Vector3.one * 1.4f;

            if (isFire)
            {
                GameObject auraObj = new GameObject("FirePickupAura");
                auraObj.transform.SetParent(obj.transform, false);
                FireBodyAura aura = auraObj.AddComponent<FireBodyAura>();
                aura.emissionRate = 24f;
                aura.particleSizeMin = 0.07f;
                aura.particleSizeMax = 0.14f;
                aura.sortingOrder = 12;
            }
            else
            {
                obj.AddComponent<WaterHandDrip>();
            }
        }

        string labelText = !string.IsNullOrEmpty(displayName) ? displayName : weapon.weaponName;
        CreateLabel(obj.transform, labelText);

        WeaponPickup pickup = obj.AddComponent<WeaponPickup>();
        pickup.weapon = weapon;
        pickup.autoEquip = autoEquip;
        return pickup;
    }

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.position = startPos + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.08f, 0f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || weapon == null) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        CharacterActionHandler actionHandler = player.GetComponentInParent<CharacterActionHandler>();
        if (actionHandler == null) return;

        collected = true;
        SoundManager.Play(SfxId.WeaponPickup);

        if (!actionHandler.weapons.Contains(weapon))
        {
            actionHandler.weapons.Add(weapon);
        }

        if (autoEquip)
        {
            actionHandler.EquipWeapon(weapon);
        }

        WeaponPickupUI.Show(weapon);
        Destroy(gameObject);
    }

    static void CreateLabel(Transform parent, string text)
    {
        GameObject canvasObj = new GameObject("Label");
        canvasObj.transform.SetParent(parent, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        canvasObj.transform.localScale = new Vector3(0.008f, 0.008f, 0.008f);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 25;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(260f, 50f);

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(canvasObj.transform, false);

        Text label = textObj.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = text;
        label.fontSize = 32;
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
}
