
using System.Collections;
using Unity.Hierarchy;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float deceleration = 80f;
    public float airAcceleration = 15f;
    public float airDeceleration = 15f;
    public float jumpForce = 40f;
    public float jumpGroundCheckDistance = 0.3f;
    public float coyoteTime = 0.12f;
    public float jumpCooldown = 0.15f;
    public float maxStepHeight = 0.25f;
    public float stepCheckDistance = 0.08f;
    public float maxSlopeAngle = 45f;
    public float slopeStickCheckDistance = 0.35f;
    public float climbSpeed = 5f;
    public float fallbackDeathDelay = 1f;



    protected readonly RaycastHit2D[] hits = new RaycastHit2D[5];
    protected ContactFilter2D filter;

    float moveX;
    float moveY;
    float climbInput;
    bool jumpFromLadderRequested;

    protected Rigidbody2D rb;
    protected CapsuleCollider2D col;
    protected CharacterActionHandler actionHandler;
    protected SPUM_Prefabs spumPrefabs;
    bool isResettingScene;
    bool isClimbing;
    int ladderOverlapCount;
    float defaultGravityScale = 1f;
    float nextJumpTime;
    float lastGroundedTime = float.NegativeInfinity;
    bool wasGrounded;
    float externalLaunchUntil;
    bool forceConstantUpward;
    float forcedUpwardSpeed;
    float maxFallSpeedInAir;
    float stepDistanceAccum;
    float nextFootstepTime;
    float climbDistanceAccum;
    float nextClimbTickTime;

    bool IsOnLadder => ladderOverlapCount > 0;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        actionHandler = GetComponent<CharacterActionHandler>();
        spumPrefabs = GetComponent<SPUM_Prefabs>();
        if (rb != null)
        {
            defaultGravityScale = rb.gravityScale;
        }

        filter = new ContactFilter2D
        {
            useTriggers = false
        };
    }

    void OnEnable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDeath += HandleDeath;
        }

        if (Application.isPlaying)
        {
            PlayerHUD.EnsureInstance(actionHandler);
        }
    }

    void OnDisable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDeath -= HandleDeath;
        }
        SoundManager.StopLoop(SfxId.DeathLaserFry);
        Time.timeScale = 1f;
    }

    void HandleDeath()
    {
        StopClimbing();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (isResettingScene) return;
        isResettingScene = true;
        StartCoroutine(ResetSceneAfterDeath());
    }

    IEnumerator ResetSceneAfterDeath()
    {
        float delay = GetDeathAnimationDuration();
        yield return DeathLaserEffect.Play(transform, delay);

        Time.timeScale = 1f;
        ReloadActiveScene();
    }

    float GetDeathAnimationDuration()
    {
        if (spumPrefabs != null && spumPrefabs.DEATH_List != null && spumPrefabs.DEATH_List.Count > 0 && spumPrefabs.DEATH_List[0] != null)
        {
            return spumPrefabs.DEATH_List[0].length;
        }

        return fallbackDeathDelay;
    }

    void ReloadActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
            return;
        }

#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            activeScene.path,
            new LoadSceneParameters(LoadSceneMode.Single)
        );
#else
        SceneManager.LoadScene(activeScene.name);
#endif
    }
    public void DisableGravity(float constantUpwardSpeed = 0f)
    {
        defaultGravityScale = 0f;
        if (rb != null)
        {
            rb.gravityScale = 0f;
        }
        if (constantUpwardSpeed > 0f)
        {
            forceConstantUpward = true;
            forcedUpwardSpeed = constantUpwardSpeed;
        }
    }

    public void ApplyLaunchVelocity(Vector2 velocity, float launchDuration = 0.35f)
    {
        if (rb == null) return;
        rb.linearVelocity = velocity;
        externalLaunchUntil = Mathf.Max(externalLaunchUntil, Time.time + launchDuration);
        lastGroundedTime = float.NegativeInfinity;
        nextJumpTime = Time.time + 0.1f;
    }

    void Update()
    {
        UpdateMoveValuesFromKeyboard();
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
            climbInput = 0f;
            jumpFromLadderRequested = false;
            StopClimbing();
            return;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.qKey.wasPressedThisFrame && actionHandler != null && !actionHandler.IsDead)
        {
            actionHandler.Die();
            return;
        }

        moveX = (kb.dKey.isPressed ? 1f : 0f)
              - (kb.aKey.isPressed ? 1f : 0f);

        climbInput = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                   - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);

        if (IsOnLadder && Mathf.Abs(climbInput) > 0.01f)
        {
            isClimbing = true;
        }

        if (isClimbing && kb.spaceKey.wasPressedThisFrame)
        {
            jumpFromLadderRequested = true;
        }

        moveY = IsOnLadder
            ? (isClimbing ? 0f : (kb.spaceKey.isPressed ? 1f : 0f))
            : Mathf.Max(
                kb.wKey.isPressed ? 1f : 0f,
                kb.spaceKey.isPressed ? 1f : 0f
            );
    }

    void HandleAttackInput()
    {
        if (actionHandler == null || actionHandler.IsDead) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        if (actionHandler.weapons != null && actionHandler.weapons.Count > 1)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (scrollY > 0.01f)
            {
                actionHandler.PreviousWeapon();
            }
            else if (scrollY < -0.01f)
            {
                actionHandler.NextWeapon();
            }
        }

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
        bool justJumped = Time.time < nextJumpTime;
        bool grounded = !justJumped && TryGetGroundHit(0.08f, out RaycastHit2D groundHit)
            && Vector2.Angle(groundHit.normal, Vector2.up) <= maxSlopeAngle
            && (rb.linearVelocity.y <= 0.1f || Vector2.Angle(groundHit.normal, Vector2.up) > 0.5f);

        float targetSpeed = moveX * moveSpeed;

        float rate;

        if (moveX != 0f)
        {
            rate = (grounded || wasGrounded) ? acceleration : airAcceleration;
        }
        else
        {
            rate = (grounded || wasGrounded) ? deceleration : airDeceleration;
        }

        if (isClimbing)
        {
            if (IsPushingIntoWall())
            {
                targetSpeed = 0f;
            }

            float climbHorizSpeed = Mathf.MoveTowards(
                rb.linearVelocity.x,
                targetSpeed,
                rate * Time.fixedDeltaTime
            );

            if (!IsOnLadder)
            {
                StopClimbing();
            }
            else if (jumpFromLadderRequested)
            {
                jumpFromLadderRequested = false;
                StopClimbing();
                rb.linearVelocity = new Vector2(
                    Mathf.Clamp(climbHorizSpeed, -moveSpeed, moveSpeed),
                    0f
                );
                PerformJump();
                wasGrounded = false;
                return;
            }
            else if (grounded && climbInput < 0f)
            {
                StopClimbing();
            }
            else
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(
                    Mathf.Clamp(climbHorizSpeed, -moveSpeed, moveSpeed),
                    climbInput * climbSpeed
                );
                if (Mathf.Abs(climbInput) > 0.01f)
                {
                    climbDistanceAccum += Mathf.Abs(climbInput) * climbSpeed * Time.fixedDeltaTime;
                    if (climbDistanceAccum >= 0.9f && Time.time >= nextClimbTickTime)
                    {
                        climbDistanceAccum = 0f;
                        nextClimbTickTime = Time.time + 0.16f;
                        SoundManager.Play(SfxId.Climb, 0.65f);
                    }
                }
                else
                {
                    climbDistanceAccum = 0f;
                }
                maxFallSpeedInAir = 0f;
                wasGrounded = false;
                return;
            }
        }

        bool steppedUp = false;
        if (!justJumped && (grounded || wasGrounded) && Mathf.Abs(moveX) > 0.01f && rb.linearVelocity.y <= 0.1f)
        {
            steppedUp = TryStepUp(Mathf.Sign(moveX));
            if (steppedUp)
            {
                grounded = true;
            }
        }

        if (!steppedUp && IsPushingIntoWall())
        {
            targetSpeed = 0f;
        }

        bool isExternallyLaunched = Time.time < externalLaunchUntil || (!grounded && Mathf.Abs(rb.linearVelocity.x) > moveSpeed + 0.5f);
        float newSpeed = isExternallyLaunched
            ? Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, airAcceleration * 0.25f * Time.fixedDeltaTime)
            : Mathf.Clamp(
                Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime),
                -moveSpeed,
                moveSpeed
            );

        // Stick to slopes <= maxSlopeAngle when walking down (or moving/standing along a slope)
        if (!justJumped && !steppedUp && (grounded || wasGrounded) && rb.linearVelocity.y <= 0.1f)
        {
            if (TryGetGroundHit(slopeStickCheckDistance, out RaycastHit2D slopeHit))
            {
                float slopeAngle = Vector2.Angle(slopeHit.normal, Vector2.up);
                bool validSlope = slopeAngle <= maxSlopeAngle;
                bool walkingDownSlope = slopeAngle > 0.5f && (newSpeed * slopeHit.normal.x > 0f);
                bool onSurface = slopeHit.distance <= 0.08f || (wasGrounded && walkingDownSlope);

                if (validSlope && onSurface)
                {
                    grounded = true;
                    if (walkingDownSlope && slopeHit.distance > 0.005f)
                    {
                        rb.position += Vector2.down * Mathf.Max(0f, slopeHit.distance - 0.002f);
                    }

                    if (slopeAngle > 0.5f)
                    {
                        rb.gravityScale = 0f;
                        rb.linearVelocity = Mathf.Approximately(newSpeed, 0f)
                            ? Vector2.zero
                            : new Vector2(slopeHit.normal.y, -slopeHit.normal.x) * newSpeed;

                        lastGroundedTime = Time.time;
                        HandleLandingAndFootsteps(true, justJumped);
                        wasGrounded = true;

                        if (moveY != 0f && CanJump())
                        {
                            PerformJump();
                            wasGrounded = false;
                        }
                        return;
                    }
                }
            }
        }

        rb.gravityScale = defaultGravityScale;
        float velY = forceConstantUpward ? forcedUpwardSpeed : rb.linearVelocity.y;
        rb.linearVelocity = new Vector2(newSpeed, velY);

        if (!justJumped && rb.linearVelocity.y <= 0.1f && HasGroundWithin(0.08f))
        {
            lastGroundedTime = Time.time;
            grounded = true;
        }

        HandleLandingAndFootsteps(grounded, justJumped);
        wasGrounded = grounded;

        if (moveY != 0f && CanJump())
        {
            PerformJump();
            wasGrounded = false;
        }
    }

    void HandleLandingAndFootsteps(bool grounded, bool justJumped)
    {
        if (grounded)
        {
            if (!wasGrounded && !justJumped && maxFallSpeedInAir > 1.5f)
            {
                float t = Mathf.InverseLerp(1.5f, 16f, maxFallSpeedInAir);
                float landVol = Mathf.Clamp(0.25f + t * 0.75f, 0.25f, 1f);
                float landPitch = Mathf.Lerp(1.1f, 0.88f, t);
                SoundManager.Play(SfxId.Land, landVol, landPitch);
            }
            maxFallSpeedInAir = 0f;

            float horizSpeed = Mathf.Abs(rb.linearVelocity.x);
            if (Mathf.Abs(moveX) > 0.01f && horizSpeed > 0.5f)
            {
                stepDistanceAccum += horizSpeed * Time.fixedDeltaTime;
                if (stepDistanceAccum >= 1.65f && Time.time >= nextFootstepTime)
                {
                    stepDistanceAccum = 0f;
                    nextFootstepTime = Time.time + 0.18f;
                    SoundManager.Play(SfxId.Footstep, 0.7f);
                }
            }
            else
            {
                stepDistanceAccum = Mathf.Min(stepDistanceAccum, 0.8f);
            }
        }
        else
        {
            maxFallSpeedInAir = Mathf.Max(maxFallSpeedInAir, -rb.linearVelocity.y);
            stepDistanceAccum = 0.8f;
        }
    }

    bool TryStepUp(float moveDir)
    {
        if (!HasWallHitInDirection(col.bounds.center, Vector2.right * moveDir, stepCheckDistance, out _))
        {
            return false;
        }

        Vector2 capCenter = col.bounds.center;
        Vector2 capSize = new Vector2(col.bounds.size.x * 0.95f, col.bounds.size.y * 0.95f);

        float availableUp = maxStepHeight;
        int upCount = Physics2D.CapsuleCast(capCenter, capSize, col.direction, 0f, Vector2.up, filter, hits, maxStepHeight);
        for (int i = 0; i < upCount; i++)
        {
            if (hits[i].collider == col) continue;
            if (hits[i].distance < availableUp)
            {
                availableUp = hits[i].distance;
            }
        }

        if (availableUp <= 0.02f) return false;

        Vector2 liftedCenter = capCenter + Vector2.up * availableUp;
        if (HasWallHitInDirection(liftedCenter, Vector2.right * moveDir, stepCheckDistance, out _))
        {
            return false;
        }

        Vector2 forwardLiftedCenter = liftedCenter + Vector2.right * (moveDir * stepCheckDistance);
        int downCount = Physics2D.CapsuleCast(forwardLiftedCenter, capSize, col.direction, 0f, Vector2.down, filter, hits, availableUp);
        float bestStepDelta = -1f;
        for (int i = 0; i < downCount; i++)
        {
            if (hits[i].collider == col) continue;
            if (hits[i].normal.y > 0.5f)
            {
                float delta = availableUp - hits[i].distance;
                if (delta > 0.005f && delta <= maxStepHeight && delta > bestStepDelta)
                {
                    bestStepDelta = delta;
                }
            }
        }

        if (bestStepDelta <= 0f) return false;

        rb.position += new Vector2(0f, bestStepDelta + 0.005f);
        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
        return true;
    }

    bool HasWallHitInDirection(Vector2 origin, Vector2 dir, float distance, out RaycastHit2D wallHit)
    {
        Vector2 capSize = new Vector2(col.bounds.size.x * 0.95f, col.bounds.size.y * 0.95f);
        int hitCount = Physics2D.CapsuleCast(origin, capSize, col.direction, 0f, dir, filter, hits, distance);
        for (int i = 0; i < hitCount; i++)
        {
            if (hits[i].collider == col) continue;
            if (hits[i].rigidbody != null && hits[i].rigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            if (Mathf.Abs(hits[i].normal.x) > 0.5f && Vector2.Angle(hits[i].normal, Vector2.up) > maxSlopeAngle)
            {
                wallHit = hits[i];
                return true;
            }
        }
        wallHit = default;
        return false;
    }

    bool TryGetGroundHit(float distance, out RaycastHit2D bestHit)
    {
        int hitCount = col.Cast(Vector2.down, filter, hits, distance);
        bestHit = default;
        float closest = float.MaxValue;
        bool found = false;
        for (int i = 0; i < hitCount; i++)
        {
            if (IsHazardCollider(hits[i].collider)) continue;
            if (hits[i].normal.y > 0.5f && hits[i].distance < closest)
            {
                closest = hits[i].distance;
                bestHit = hits[i];
                found = true;
            }
        }
        return found;
    }

    bool CanJump()
    {
        if (Time.time < nextJumpTime || rb.linearVelocity.y > 0.1f)
        {
            return false;
        }

        bool withinCoyoteTime = Time.time - lastGroundedTime <= coyoteTime;
        return withinCoyoteTime || HasGroundWithin(jumpGroundCheckDistance);
    }

    void PerformJump()
    {
        nextJumpTime = Time.time + jumpCooldown;
        lastGroundedTime = float.NegativeInfinity;
        maxFallSpeedInAir = 0f;
        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
        rb.AddForce(Vector2.up * jumpForce);
        SoundManager.Play(SfxId.Jump);
    }

    bool HasGroundWithin(float distance)
    {
        int hitCount = col.Cast(Vector2.down, filter, hits, distance);
        for (int i = 0; i < hitCount; i++)
        {
            if (IsHazardCollider(hits[i].collider)) continue;
            if (hits[i].normal.y > 0.5f)
            {
                return true;
            }
        }
        return false;
    }

    static bool IsHazardCollider(Collider2D target)
    {
        if (target == null) return false;
        return target.GetComponentInParent<KillOnTouch>() != null
            || target.GetComponentInParent<DamageOnTouch>() != null;
    }

    void StopClimbing()
    {
        isClimbing = false;
        climbDistanceAccum = 0f;
        if (rb != null)
        {
            rb.gravityScale = defaultGravityScale;
        }
    }

    static bool IsLadderCollider(Collider2D other)
    {
        return other.GetComponent<Ladder>() != null || other.CompareTag("Ladder");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (IsLadderCollider(other))
        {
            ladderOverlapCount++;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (IsLadderCollider(other))
        {
            ladderOverlapCount = Mathf.Max(0, ladderOverlapCount - 1);
            if (ladderOverlapCount == 0)
            {
                StopClimbing();
            }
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
            if (hits[i].rigidbody != null && hits[i].rigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
            if (Mathf.Abs(hits[i].normal.x) > 0.5f && Vector2.Angle(hits[i].normal, Vector2.up) > maxSlopeAngle)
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
