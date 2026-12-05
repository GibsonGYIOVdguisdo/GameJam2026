
using UnityEngine;
using UnityEngine.InputSystem;

public class player : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float deceleration = 80f;
    public float airAcceleration = 15f;
    public float airDeceleration = 15f;
    public float jumpForce = 40f;

    readonly RaycastHit2D[] hits = new RaycastHit2D[5];

    Rigidbody2D rb;
    CapsuleCollider2D col;

    float moveX;
    float moveY;

    ContactFilter2D filter;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();

        filter = new ContactFilter2D
        {
            useTriggers = false
        };
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        moveX = (kb.dKey.isPressed ? 1f : 0f)
              - (kb.aKey.isPressed ? 1f : 0f);

        moveY = Mathf.Max(
            kb.wKey.isPressed ? 1f : 0f,
            kb.spaceKey.isPressed ? 1f : 0f
        );
    }

    void FixedUpdate()
    {
        bool grounded = IsGrounded();

        // Horizontal movement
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

        if (PushingIntoWall())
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

        // Jumping
        if (moveY != 0f && grounded)
        {
            rb.AddForce(Vector2.up * jumpForce);
        }
    }

    bool IsGrounded()
    {
        if (rb.linearVelocityY != 0) return false;

        return col.Cast(Vector2.down, filter, hits, 0.05f) > 0;
    }

    bool PushingIntoWall()
    {
        if (moveX == 0f) return false;

        return col.Cast(
            new Vector2(moveX, 0f),
            filter,
            hits,
            0.05f
        ) > 0;
    }
}
