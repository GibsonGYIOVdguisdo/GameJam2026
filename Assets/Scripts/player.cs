
using Unity.Hierarchy;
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

    private bool isMoving = false;

    private SPUM_Prefabs spumPrefabs;

    readonly RaycastHit2D[] hits = new RaycastHit2D[5];

    Rigidbody2D rb;
    CapsuleCollider2D col;

    float normalXScale;

    float moveX;
    float moveY;

    ContactFilter2D filter;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        spumPrefabs = GetComponent<SPUM_Prefabs>();

        normalXScale = this.gameObject.transform.localScale.x;
        filter = new ContactFilter2D
        {
            useTriggers = false
        };

        if (spumPrefabs != null)
        {
            spumPrefabs.OverrideControllerInit();
            spumPrefabs.PlayAnimation(PlayerState.IDLE, 0);
        }
    }

    void Update()
    {
        UpdateMoveValuesFromKeyboard();
        HandleMoveAnimation();
        HandleCharacterFlips();

    }

    void FixedUpdate()
    {
        HandleMovement();
    }
    
    void UpdateMoveValuesFromKeyboard()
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

    void HandleCharacterFlips()
    {
        if (rb.linearVelocityX > 0.1f)
        {
            transform.localScale = new Vector3(-normalXScale, transform.localScale.y, transform.localScale.z);
        }
        else if (rb.linearVelocityX < -0.1f)
        {
            transform.localScale = new Vector3(normalXScale, transform.localScale.y, transform.localScale.z);
        }
    }
    
    void HandleMovement()
    {

        bool grounded = IsGrounded();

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
    void HandleMoveAnimation()
    {
        if (moveX != 0 && !isMoving)
        {
            isMoving = true;
            spumPrefabs.PlayAnimation(PlayerState.MOVE, 0);
        }
        else if (moveX == 0 && isMoving)
        {
            isMoving = false;
            spumPrefabs.PlayAnimation(PlayerState.IDLE, 0);
        }
    }
    bool IsGrounded()
    {
        if (rb.linearVelocityY != 0) return false;

        return col.Cast(Vector2.down, filter, hits, 0.05f) > 0;
    }

    bool IsPushingIntoWall()
    {
        return col.Cast(
            new Vector2(moveX, 0f),
            filter,
            hits,
            0.05f
        ) > 0;
    }

}
