using UnityEngine;

public class KillOnTouch : MonoBehaviour
{
    private float nextSfxTime;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryKill(collision);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null)
            TryKill(collision.collider);
    }

    private void TryKill(Collider2D collision)
    {
        if (collision == null) return;

        CharacterActionHandler collidedCharacter = collision.GetComponentInParent<CharacterActionHandler>();
        if (collidedCharacter != null)
        {
            if (Time.time >= nextSfxTime)
            {
                nextSfxTime = Time.time + 0.15f;
                SoundManager.PlayAt(SfxId.SpikeHit, collidedCharacter.transform.position, 0.9f);
            }
            collidedCharacter.Die();
        }
    }
}
