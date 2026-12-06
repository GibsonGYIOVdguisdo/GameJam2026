using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fridge object that can be eaten by pressing E when nearby, displays a ProximityDialog,
/// and freezes colliding WaterProjectiles into stationary IceBalls.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Fridge : MonoBehaviour
{
    [SerializeField] private float eatRange = 3f;
    [SerializeField] private int healAmount = 1;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    private Transform playerTransform;
    private CharacterActionHandler playerActionHandler;
    private ProximityDialog proximityDialog;
    private SpriteRenderer spriteRenderer;
    private Vector3 closedVisualLocalPos;
    private bool isOpen;
    private bool eaten;

    private void Awake()
    {
        proximityDialog = GetComponent<ProximityDialog>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            closedVisualLocalPos = spriteRenderer.transform.localPosition;
        SetOpen(false);
    }

    private void Update()
    {
        if (eaten) return;

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null)
            {
                SetOpen(false);
                return;
            }
        }

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        bool inRange = dist <= eatRange;
        SetOpen(inRange);

        if (!inRange) return;

        var kb = Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        Eat();
    }

    private void SetOpen(bool open)
    {
        if (isOpen == open && spriteRenderer != null && spriteRenderer.sprite != null) return;
        bool wasOpen = isOpen;
        isOpen = open;

        if (!wasOpen && isOpen)
            SoundManager.PlayAt(SfxId.FridgeOpen, transform.position);

        if (spriteRenderer == null) return;
        Sprite target = isOpen ? openSprite : closedSprite;
        if (target != null)
            spriteRenderer.sprite = target;

        if (isOpen && openSprite != null && closedSprite != null)
        {
            float widthDiff = openSprite.bounds.size.x - closedSprite.bounds.size.x;
            float offsetX = widthDiff * 0.5f * Mathf.Abs(spriteRenderer.transform.localScale.x);
            spriteRenderer.transform.localPosition = closedVisualLocalPos + new Vector3(offsetX, 0f, 0f);
        }
        else
        {
            spriteRenderer.transform.localPosition = closedVisualLocalPos;
        }
    }

    private void Eat()
    {
        eaten = true;
        SoundManager.PlayAt(SfxId.FridgeEat, transform.position);

        if (playerActionHandler != null && !playerActionHandler.IsDead && healAmount > 0)
        {
            playerActionHandler.health = Mathf.Min(
                playerActionHandler.maxHealth,
                playerActionHandler.health + healAmount
            );
        }

        if (proximityDialog != null)
            proximityDialog.HideDialog();

        Destroy(gameObject);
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
