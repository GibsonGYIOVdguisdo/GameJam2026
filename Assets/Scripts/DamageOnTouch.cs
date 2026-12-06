using UnityEngine;

public class DamageOnTouch : MonoBehaviour
{
    public int damage = 1;
    public bool playerOnly = false;
    [HideInInspector] public GameObject owner;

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
            collidedCharacter.Damage(damage);
        }
    }
}
