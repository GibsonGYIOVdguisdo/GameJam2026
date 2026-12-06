using UnityEngine;

/// <summary>
/// Controls the Bat enemy: flies toward the player, shoots slow-moving lasers
/// that deal 1 damage, and plays death animation via CharacterActionHandler (1 HP).
/// </summary>
[RequireComponent(typeof(CharacterActionHandler))]
[RequireComponent(typeof(Rigidbody2D))]
public class BatAI : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float detectRange = 14f;
    [SerializeField] private float stopDistance = 4.5f;

    [Header("Laser Attack")]
    [SerializeField] private BatLaserProjectile laserPrefab;
    [SerializeField] private float fireInterval = 2.0f;
    [SerializeField] private float shootRange = 12f;
    [SerializeField] private float laserSpeed = 4.0f;
    [SerializeField] private int laserDamage = 1;
    [SerializeField] private Vector2 muzzleOffset = new Vector2(0f, -0.05f);

    private CharacterActionHandler actionHandler;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Collider2D batCollider;
    private Transform playerTransform;
    private Collider2D playerCollider;
    private float nextFireTime;
    private float nextFlapTime;
    private bool isDead;

    private static readonly int RunHash = Animator.StringToHash("Run");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    private void Awake()
    {
        actionHandler = GetComponent<CharacterActionHandler>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        batCollider = GetComponent<Collider2D>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
        }
    }

    private void OnEnable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDamage += HandleDamage;
            actionHandler.OnDeath += HandleDeath;
        }
    }

    private void OnDisable()
    {
        if (actionHandler != null)
        {
            actionHandler.OnDamage -= HandleDamage;
            actionHandler.OnDeath -= HandleDeath;
        }
    }

    private void Start()
    {
        FindPlayer();
        nextFireTime = Time.time + fireInterval * 0.5f;
        nextFlapTime = Time.time + Random.Range(0.15f, 0.7f);
    }

    private void FixedUpdate()
    {
        if (isDead) return;

        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null)
            {
                SetVelocity(Vector2.zero, false);
                return;
            }
        }

        Vector2 targetPos = GetPlayerCenter();
        Vector2 toPlayer = targetPos - (Vector2)transform.position;
        float dist = toPlayer.magnitude;

        if (spriteRenderer != null && Mathf.Abs(toPlayer.x) > 0.05f)
        {
            spriteRenderer.flipX = toPlayer.x < 0f;
        }

        if (dist <= detectRange && dist > stopDistance)
        {
            Vector2 dir = toPlayer / dist;
            SetVelocity(dir * moveSpeed, true);
        }
        else
        {
            SetVelocity(Vector2.zero, false);
        }

        if (dist <= detectRange && Time.time >= nextFlapTime)
        {
            bool chasing = dist > stopDistance;
            nextFlapTime = Time.time + (chasing ? Random.Range(0.42f, 0.58f) : Random.Range(0.75f, 1.05f));
            SoundManager.PlayAt(SfxId.BatFlap, transform.position, chasing ? 0.65f : 0.45f, Random.Range(0.92f, 1.08f));
        }

        if (dist <= shootRange && Time.time >= nextFireTime && laserPrefab != null)
        {
            nextFireTime = Time.time + fireInterval;
            ShootLaser(toPlayer.normalized);
        }
    }

    private void ShootLaser(Vector2 aimDirection)
    {
        if (animator != null)
            animator.SetTrigger(AttackHash);

        Vector3 spawnPos = transform.position + (Vector3)muzzleOffset + (Vector3)(aimDirection * 0.4f);
        BatLaserProjectile bolt = Instantiate(laserPrefab, spawnPos, Quaternion.identity);
        bolt.Initialize(aimDirection, laserSpeed, gameObject, laserDamage);
        SoundManager.PlayAt(SfxId.BatLaser, spawnPos, 0.85f);
    }

    private void HandleDamage(int amount, int remainingHealth)
    {
        if (isDead || remainingHealth <= 0) return;
        SoundManager.PlayAt(SfxId.EnemyHit, transform.position, 0.85f);
    }

    private void HandleDeath()
    {
        isDead = true;
        SetVelocity(Vector2.zero, false);

        if (batCollider != null)
            batCollider.enabled = false;

        if (animator != null)
            animator.SetTrigger(DeathHash);

        SoundManager.PlayAt(SfxId.EnemyDeath, transform.position, 0.95f);
    }

    private void SetVelocity(Vector2 velocity, bool moving)
    {
        if (rb != null)
            rb.linearVelocity = velocity;
        if (animator != null)
            animator.SetBool(RunHash, moving);
    }

    private void FindPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
            playerCollider = player.GetComponent<Collider2D>();
            return;
        }

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
        {
            playerTransform = tagged.transform;
            playerCollider = tagged.GetComponent<Collider2D>();
        }
    }

    private Vector2 GetPlayerCenter()
    {
        if (playerCollider != null)
            return playerCollider.bounds.center;
        return (Vector2)playerTransform.position + Vector2.up * 0.5f;
    }
}
