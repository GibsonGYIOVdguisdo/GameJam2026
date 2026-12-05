using UnityEngine;

public class KillOnTouch : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D collision)
    {
        CharacterActionHandler collidedCharacter = collision.gameObject.GetComponent<CharacterActionHandler>();
        collidedCharacter.Die();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CharacterActionHandler collidedCharacter = collision.gameObject.GetComponent<CharacterActionHandler>();
        collidedCharacter.Die();
    }
}
