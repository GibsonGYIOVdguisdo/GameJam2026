using UnityEngine;

/// <summary>
/// Slow-moving laser bolt fired by the bat. Uses DamageOnTouch for dealing damage
/// and destroys itself on hitting a non-trigger obstacle or character (ignoring its owner).
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(DamageOnTouch))]
public class BatLaserProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 4f;
    [SerializeField] private float lifetime = 5f;

    private Vector2 direction = Vector2.left;
    private GameObject owner;
    private float age;

    public void Initialize(Vector2 moveDirection, float moveSpeed, GameObject shooter, int damageAmount)
    {
        direction = moveDirection.sqrMagnitude > 0.0001f ? moveDirection.normalized : Vector2.left;
        speed = moveSpeed;
        owner = shooter;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        DamageOnTouch dmg = GetComponent<DamageOnTouch>();
        if (dmg != null)
        {
            dmg.owner = shooter;
            dmg.damage = damageAmount;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(direction * (speed * Time.deltaTime));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || other.isTrigger) return;
        if (owner != null && other.transform.IsChildOf(owner.transform)) return;

        SoundManager.PlayAt(SfxId.FireImpact, transform.position, 0.7f);
        Destroy(gameObject);
    }
}
