using UnityEngine;

/// <summary>
/// Solid door that blocks the player until a specified enemy is killed,
/// then removes itself from the scene. Includes an optional ProximityDialog.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class EnemyTriggerDoor : MonoBehaviour
{
    [Header("Enemy Requirement")]
    [SerializeField] private CharacterActionHandler targetEnemy;

    [Header("Dialog")]
    [SerializeField] private bool enableProximityDialog = true;

    private ProximityDialog proximityDialog;
    private bool hasOpened;

    private void Awake()
    {
        proximityDialog = GetComponent<ProximityDialog>();
        ApplyDialogToggle();
    }

    private void OnValidate()
    {
        if (proximityDialog == null)
            proximityDialog = GetComponent<ProximityDialog>();
        ApplyDialogToggle();
    }

    private void OnEnable()
    {
        if (targetEnemy != null)
            targetEnemy.OnDeath += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        if (targetEnemy != null)
            targetEnemy.OnDeath -= HandleEnemyKilled;
    }

    private void Update()
    {
        if (hasOpened) return;

        if (targetEnemy != null && targetEnemy.IsDead)
        {
            HandleEnemyKilled();
        }
    }

    private void HandleEnemyKilled()
    {
        if (hasOpened) return;
        hasOpened = true;

        SoundManager.PlayAt(SfxId.StoneDoorOpen, transform.position);

        if (proximityDialog != null)
            proximityDialog.HideDialog();

        Destroy(gameObject);
    }

    private void ApplyDialogToggle()
    {
        if (proximityDialog != null)
        {
            proximityDialog.enabled = enableProximityDialog;
            if (!enableProximityDialog && Application.isPlaying)
                proximityDialog.HideDialog();
        }
    }
}
