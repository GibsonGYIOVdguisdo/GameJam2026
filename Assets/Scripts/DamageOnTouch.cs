using UnityEngine;

public class DamageOnTouch : MonoBehaviour
{
    public int damage = 1;
    public bool playerOnly = false;
    [HideInInspector] public GameObject owner;

    private float nextSfxTime;
    private bool isLaserProjectile;

    private void Awake()
    {
        isLaserProjectile = GetComponent<BatLaserProjectile>() != null;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryDamage(collision);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
            TryDamage(collision.collider);
    }

    private void TryDamage(Collider2D collision)
    {
        if (collision == null) return;
        if (owner != null && collision.transform.IsChildOf(owner.transform)) return;
        if (playerOnly && collision.GetComponentInParent<PlayerController>() == null) return;

        CharacterActionHandler collidedCharacter = collision.GetComponentInParent<CharacterActionHandler>();
        if (collidedCharacter != null)
        {
            if (!isLaserProjectile && Time.time >= nextSfxTime)
            {
                nextSfxTime = Time.time + 0.15f;
                SoundManager.PlayAt(SfxId.SpikeHit, transform.position, 0.8f);
            }
            collidedCharacter.Damage(damage);
        }
    }
}
