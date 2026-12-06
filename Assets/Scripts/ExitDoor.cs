using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Exit door trigger that loads the configured next level scene when the player enters it.
/// </summary>
public class ExitDoor : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("Next Level")]
    [SerializeField] private SceneAsset nextLevelScene;
#endif

    [SerializeField, HideInInspector] private string nextSceneName;
    [SerializeField, HideInInspector] private string nextScenePath;

    private bool hasTriggered;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (nextLevelScene != null)
        {
            nextSceneName = nextLevelScene.name;
            nextScenePath = AssetDatabase.GetAssetPath(nextLevelScene);
        }
        else
        {
            nextSceneName = string.Empty;
            nextScenePath = string.Empty;
        }
    }
#endif

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || other == null) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        hasTriggered = true;
        SoundManager.Play(SfxId.ExitPortal);
        LoadNextLevel();
    }

    private void LoadNextLevel()
    {
        if (!string.IsNullOrEmpty(nextScenePath) && Application.CanStreamedLevelBeLoaded(nextScenePath))
        {
            SceneManager.LoadScene(nextScenePath);
            return;
        }

        if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(nextScenePath))
        {
            EditorSceneManager.LoadSceneInPlayMode(
                nextScenePath,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
            return;
        }
#endif

        Debug.LogWarning($"ExitDoor on '{name}' has no next level scene assigned (or it is not in Build Settings).", this);
        hasTriggered = false;
    }
}
