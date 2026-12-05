
using Unity.Hierarchy;
using UnityEngine;
using UnityEngine.InputSystem;

public class SPUMMoveAnimationHandler: MonoBehaviour
{
    protected bool isMoving = false;

    protected SPUM_Prefabs spumPrefabs;

    protected readonly RaycastHit2D[] hits = new RaycastHit2D[5];

    protected Rigidbody2D rb;
    protected CapsuleCollider2D col;

    float normalXScale;

    protected ContactFilter2D filter;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CapsuleCollider2D>();
        spumPrefabs = GetComponent<SPUM_Prefabs>();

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
        if (rb.linearVelocityX > 0.1f)
        {
            transform.localScale = new Vector3(-normalXScale, transform.localScale.y, transform.localScale.z);
        }
        else if (rb.linearVelocityX < -0.1f)
        {
            transform.localScale = new Vector3(normalXScale, transform.localScale.y, transform.localScale.z);
        }
    }

    void HandleMoveAnimation()
    {
        if (spumPrefabs == null) return;

        if (Mathf.Abs(rb.linearVelocityX) > 0.1f && !isMoving)
        {
            isMoving = true;
            spumPrefabs.PlayAnimation(PlayerState.MOVE, 0);
        }
        else if (Mathf.Abs(rb.linearVelocityX) <= 0.1f && isMoving)
        {
            isMoving = false;
            spumPrefabs.PlayAnimation(PlayerState.IDLE, 0);
        }
    }

}
