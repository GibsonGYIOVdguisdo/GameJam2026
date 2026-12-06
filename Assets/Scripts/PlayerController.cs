
using Unity.Hierarchy;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float deceleration = 80f;
    public float airAcceleration = 15f;
    public float airDeceleration = 15f;
    public float jumpForce = 40f;



    protected readonly RaycastHit2D[] hits = new RaycastHit2D[5];
    protected ContactFilter2D filter;

    float moveX;
    float moveY;

    protected Rigidbody2D rb;
    protected CapsuleCollider2D col;
    protected CharacterActionHandler actionHandler;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        actionHandler = GetComponent<CharacterActionHandler>();

        filter = new ContactFilter2D
        {
            useTriggers = false
        };
    }
    void Update()
    {
        UpdateMoveValuesFromKeyboard();
        HandleWeaponSwitchInput();
        HandleAttackInput();
    }

    void FixedUpdate()
    {
        HandleMovement();
    }
    
    void UpdateMoveValuesFromKeyboard()
    {
        if (actionHandler != null && actionHandler.IsDead)
        {
            moveX = 0f;
            moveY = 0f;
            return;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        moveX = (kb.dKey.isPressed ? 1f : 0f)
              - (kb.aKey.isPressed ? 1f : 0f);

        moveY = Mathf.Max(
            kb.wKey.isPressed ? 1f : 0f,
            kb.spaceKey.isPressed ? 1f : 0f
        );
    }

    void HandleWeaponSwitchInput()
    {
        if (actionHandler == null || actionHandler.IsDead) return;
        if (actionHandler.weapons == null || actionHandler.weapons.Count <= 1) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        float scrollY = mouse.scroll.ReadValue().y;
        if (scrollY > 0.01f)
        {
            actionHandler.NextWeapon();
        }
        else if (scrollY < -0.01f)
        {
            actionHandler.PreviousWeapon();
        }
    }

    void HandleAttackInput()
    {
        if (actionHandler == null || actionHandler.IsDead) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        bool autofire = actionHandler.CurrentWeapon != null && actionHandler.CurrentWeapon.allowAutofire;
        bool triggered = autofire
            ? mouse.leftButton.isPressed
            : mouse.leftButton.wasPressedThisFrame;

        if (triggered)
        {
            actionHandler.Attack();
        }
    }
    
    void HandleMovement()
    {

        bool grounded = this.IsGrounded();

        float targetSpeed = moveX * moveSpeed;

        float rate;

        if (moveX != 0f)
        {
            rate = grounded ? acceleration : airAcceleration;
        }
        else
        {
            rate = grounded ? deceleration : airDeceleration;
        }

        if (IsPushingIntoWall())
        {
            targetSpeed = 0f;
        }

        float newSpeed = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetSpeed,
            rate * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(
            Mathf.Clamp(newSpeed, -moveSpeed, moveSpeed),
            rb.linearVelocity.y
        );

        if (moveY != 0f && grounded)
        {
            rb.AddForce(Vector2.up * jumpForce);
        }
    }

    bool IsPushingIntoWall()
    {
        if (Mathf.Approximately(moveX, 0f)) return false;

        int hitCount = col.Cast(
            new Vector2(moveX, 0f),
            filter,
            hits,
            0.05f
        );

        for (int i = 0; i < hitCount; i++)
        {
            if (hits[i].rigidbody != null && hits[i].rigidbody.bodyType == RigidbodyType2D.Dynamic)
            {
                continue;
            }

            if (Mathf.Abs(hits[i].normal.x) > 0.5f)
            {
                return true;
            }
        }

        return false;
    }
    public bool IsGrounded()
    {
        if (Mathf.Abs(rb.linearVelocityY) >= 0.1) return false;

        return col.Cast(Vector2.down, filter, hits, 0.05f) > 0;
    }

}
