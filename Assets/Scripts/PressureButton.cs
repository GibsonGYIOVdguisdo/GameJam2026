using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floor pressure button that stays pressed while any non-trigger Collider2D
/// (such as the player or a pushable box) stands on it, opening linked LaserDoors.
/// </summary>
public class PressureButton : MonoBehaviour
{
    [Header("Link & Color")]
    [SerializeField] private Color buttonColor = Color.red;
    [SerializeField] private LaserDoor[] linkedDoors;
    [SerializeField] private bool syncColorToLinkedDoors = true;

    [Header("Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite unpressedSprite;
    [SerializeField] private Sprite pressedSprite;

    private readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();
    private readonly List<Collider2D> staleBuffer = new List<Collider2D>();
    private bool isPressed;

    public bool IsPressed => isPressed;

    private void Awake()
    {
        ApplyColor();
        UpdateVisualState();
    }

    private void OnValidate()
    {
        ApplyColor();
        UpdateVisualState();
    }

    private void FixedUpdate()
    {
        if (occupants.Count == 0) return;

        staleBuffer.Clear();
        foreach (Collider2D col in occupants)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                staleBuffer.Add(col);
        }

        if (staleBuffer.Count > 0)
        {
            for (int i = 0; i < staleBuffer.Count; i++)
                occupants.Remove(staleBuffer[i]);

            SetPressed(occupants.Count > 0);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsValidOccupant(other)) return;

        occupants.Add(other);
        SetPressed(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!occupants.Remove(other)) return;

        SetPressed(occupants.Count > 0);
    }

    private void OnDisable()
    {
        occupants.Clear();
        SetPressed(false, false);
    }

    private bool IsValidOccupant(Collider2D other)
    {
        if (other == null || other.isTrigger) return false;
        if (other.transform.IsChildOf(transform)) return false;
        return true;
    }

    private void SetPressed(bool pressed, bool playSfx = true)
    {
        if (isPressed == pressed) return;
        isPressed = pressed;

        if (playSfx)
            SoundManager.PlayAt(isPressed ? SfxId.ButtonPress : SfxId.ButtonRelease, transform.position);

        UpdateVisualState();

        if (linkedDoors == null) return;
        for (int i = 0; i < linkedDoors.Length; i++)
        {
            if (linkedDoors[i] != null)
                linkedDoors[i].SetButtonPressed(this, isPressed);
        }
    }

    private void ApplyColor()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = buttonColor;

        if (syncColorToLinkedDoors && linkedDoors != null)
        {
            for (int i = 0; i < linkedDoors.Length; i++)
            {
                if (linkedDoors[i] != null)
                    linkedDoors[i].SetColor(buttonColor);
            }
        }
    }

    private void UpdateVisualState()
    {
        if (spriteRenderer == null) return;
        Sprite target = isPressed ? pressedSprite : unpressedSprite;
        if (target != null)
            spriteRenderer.sprite = target;
    }
}
