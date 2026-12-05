using UnityEngine;

public class DamageOnTouch : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        CharacterActionHandler collidedCharacter = collision.gameObject.GetComponent<CharacterActionHandler>();
        collidedCharacter.Damage();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CharacterActionHandler collidedCharacter = collision.gameObject.GetComponent<CharacterActionHandler>();
        collidedCharacter.Damage();
    }
}
