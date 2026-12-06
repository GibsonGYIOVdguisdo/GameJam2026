using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A laser barrier door with top and bottom emitters that opens while at least one
/// linked PressureButton has something standing on it.
/// </summary>
public class LaserDoor : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private Color doorColor = Color.red;
    [SerializeField] private float doorHeight = 3f;
    [SerializeField] private float laserWidth = 0.25f;

    [Header("Emitter Sprites")]
    [SerializeField] private Sprite emitterOnSprite;
    [SerializeField] private Sprite emitterOffSprite;

    [Header("References")]
    [SerializeField] private SpriteRenderer topEmitterRenderer;
    [SerializeField] private SpriteRenderer bottomEmitterRenderer;
    [SerializeField] private SpriteRenderer laserBeamRenderer;
    [SerializeField] private BoxCollider2D doorCollider;

    private readonly HashSet<PressureButton> activeButtons = new HashSet<PressureButton>();
    private bool isOpen;
    private int humLoopHandle;

    public Color DoorColor => doorColor;
    public bool IsOpen => isOpen;

    private void Awake()
    {
        ApplyColor();
        UpdateLayout();
        SetOpen(false);
    }

    private void OnEnable()
    {
        if (!isOpen)
            StartHumLoop();
    }

    private void OnDisable()
    {
        StopHumLoop();
    }

    private void OnDestroy()
    {
        StopHumLoop();
    }

    private void OnValidate()
    {
        doorHeight = Mathf.Max(0.5f, doorHeight);
        laserWidth = Mathf.Max(0.05f, laserWidth);
        ApplyColor();
        UpdateLayout();
        UpdateVisualState();
    }

    /// <summary>
    /// Called by PressureButton when its pressed state changes.
    /// </summary>
    public void SetButtonPressed(PressureButton button, bool pressed)
    {
        if (button == null) return;

        if (pressed)
            activeButtons.Add(button);
        else
            activeButtons.Remove(button);

        SetOpen(activeButtons.Count > 0);
    }

    public void SetColor(Color newColor)
    {
        doorColor = newColor;
        ApplyColor();
    }

    public void SetOpen(bool open)
    {
        bool stateChanged = isOpen != open;
        isOpen = open;

        if (doorCollider != null)
            doorCollider.enabled = !isOpen;

        UpdateVisualState();

        if (stateChanged)
            SoundManager.PlayAt(SfxId.LaserDoorOpen, GetBeamCenter());

        if (isOpen)
            StopHumLoop();
        else if (isActiveAndEnabled)
            StartHumLoop();
    }

    private Vector3 GetBeamCenter()
    {
        return transform.position + new Vector3(0f, doorHeight * 0.5f, 0f);
    }

    private void StartHumLoop()
    {
        if (humLoopHandle > 0) return;
        humLoopHandle = SoundManager.PlayLoop(SfxId.LaserDoorHum, GetBeamCenter(), spatialBlend: 0.75f);
    }

    private void StopHumLoop()
    {
        if (humLoopHandle <= 0) return;
        SoundManager.StopLoop(humLoopHandle);
        humLoopHandle = 0;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryKillCharacter(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKillCharacter(other);
    }

    private void TryKillCharacter(Collider2D other)
    {
        if (isOpen || other == null) return;

        CharacterActionHandler character = other.GetComponentInParent<CharacterActionHandler>();
        if (character != null && !character.IsDead)
            character.Die();
    }

    private void ApplyColor()
    {
        if (laserBeamRenderer != null)
            laserBeamRenderer.color = doorColor;
        if (topEmitterRenderer != null)
            topEmitterRenderer.color = doorColor;
        if (bottomEmitterRenderer != null)
            bottomEmitterRenderer.color = doorColor;
    }

    private void UpdateVisualState()
    {
        if (laserBeamRenderer != null)
            laserBeamRenderer.enabled = !isOpen;

        Sprite targetSprite = isOpen ? emitterOffSprite : emitterOnSprite;
        if (targetSprite != null)
        {
            if (topEmitterRenderer != null)
                topEmitterRenderer.sprite = targetSprite;
            if (bottomEmitterRenderer != null)
                bottomEmitterRenderer.sprite = targetSprite;
        }
    }

    private void UpdateLayout()
    {
        // button.png sprites use Center alignment (0.5, 0.5). At scale 3 (100 PPU),
        // height is ~0.30, so half-height is ~0.15. Keep both emitters centered on x = 0.
        if (bottomEmitterRenderer != null)
        {
            Transform bt = bottomEmitterRenderer.transform;
            float halfHeight = 0.05f * Mathf.Abs(bt.localScale.y);
            bt.localPosition = new Vector3(0f, halfHeight, 0f);
            bt.localRotation = Quaternion.identity;
        }

        if (topEmitterRenderer != null)
        {
            Transform tt = topEmitterRenderer.transform;
            float halfHeight = 0.05f * Mathf.Abs(tt.localScale.y);
            tt.localPosition = new Vector3(0f, doorHeight - halfHeight, 0f);
            tt.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }

        if (laserBeamRenderer != null)
        {
            Transform lt = laserBeamRenderer.transform;
            lt.localPosition = new Vector3(0f, doorHeight * 0.5f, 0f);
            lt.localScale = new Vector3(laserWidth, doorHeight, 1f);
        }

        if (doorCollider != null)
        {
            doorCollider.offset = new Vector2(0f, doorHeight * 0.5f);
            doorCollider.size = new Vector2(laserWidth, doorHeight);
        }
    }
}
