
using System.Collections.Generic;
using UnityEngine;

public class SPUMMoveAnimationHandler: MonoBehaviour
{
    protected bool isMoving = false;

    protected SPUM_Prefabs spumPrefabs;
    protected CharacterActionHandler actionHandler;

    protected readonly RaycastHit2D[] hits = new RaycastHit2D[5];

    protected Rigidbody2D rb;
    protected CapsuleCollider2D col;

    float normalXScale;
    float animationLockUntil;
    bool needsResumeAnimation;

    protected ContactFilter2D filter;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        spumPrefabs = GetComponent<SPUM_Prefabs>();
        actionHandler = GetComponent<CharacterActionHandler>();

        if (spumPrefabs != null)
        {
            if (!spumPrefabs.allListsHaveItemsExist() && spumPrefabs.spumPackages.Count > 0)
            {
                spumPrefabs.PopulateAnimationLists();
            }
            spumPrefabs.OverrideControllerInit();
        }

        normalXScale = this.gameObject.transform.localScale.x;
    }

    void OnEnable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnAttack += HandleAttack;
            actionHandler.OnDamage += HandleDamage;
        }
    }

    void OnDisable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnAttack -= HandleAttack;
            actionHandler.OnDamage -= HandleDamage;
        }
    }

    void Start()
    {
        if (spumPrefabs != null && spumPrefabs.IDLE_List.Count > 0)
        {
            spumPrefabs.PlayAnimation(PlayerState.IDLE, 0);
        }
    }

    void Update()
    {
        HandleMoveAnimation();
        HandleCharacterFlips();
    }

    void HandleCharacterFlips()
    {
        if (rb.linearVelocityX > 1f)
        {
            transform.localScale = new Vector3(-normalXScale, transform.localScale.y, transform.localScale.z);
        }
        else if (rb.linearVelocityX < -1f)
        {
            transform.localScale = new Vector3(normalXScale, transform.localScale.y, transform.localScale.z);
        }
    }

    void HandleMoveAnimation()
    {
        if (spumPrefabs == null) return;
        if (actionHandler != null && actionHandler.IsDead) return;
        if (Time.time < animationLockUntil) return;

        bool movingNow = Mathf.Abs(rb.linearVelocityX) > 0.1f;

        if (needsResumeAnimation || movingNow != isMoving)
        {
            isMoving = movingNow;
            needsResumeAnimation = false;
            spumPrefabs.PlayAnimation(isMoving ? PlayerState.MOVE : PlayerState.IDLE, 0);
        }
    }

    void HandleAttack(Weapon weapon)
    {
        float duration = 0.35f;
        if (weapon != null)
        {
            duration = GetClipDuration(weapon.animationState, weapon.animationIndex, duration);
        }
        LockForAnimation(duration);
    }

    void HandleDamage(int amount, int remainingHealth)
    {
        float duration = GetClipDuration(PlayerState.DAMAGED, 0, 0.3f);
        LockForAnimation(duration);
    }

    void LockForAnimation(float duration)
    {
        animationLockUntil = Mathf.Max(animationLockUntil, Time.time + duration);
        needsResumeAnimation = true;
    }

    float GetClipDuration(PlayerState state, int index, float fallback)
    {
        if (spumPrefabs == null || spumPrefabs.StateAnimationPairs == null) return fallback;

        if (spumPrefabs.StateAnimationPairs.TryGetValue(state.ToString(), out List<AnimationClip> clips)
            && clips != null && clips.Count > 0)
        {
            int idx = Mathf.Clamp(index, 0, clips.Count - 1);
            if (clips[idx] != null && clips[idx].length > 0f)
                return clips[idx].length;
        }

        return fallback;
    }

}
