using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically applies low space gravity whenever map10 loads and restores
/// normal gravity in all other scenes, without requiring any scene YAML edits.
/// </summary>
public class SpaceGravity : MonoBehaviour
{
    [SerializeField] private Vector2 sceneGravity = new Vector2(0f, -2.2f);

    private static readonly Vector2 SpaceGravityValue = new Vector2(0f, -2.2f);
    private static Vector2 defaultGravity;
    private static bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        if (initialized) return;
        initialized = true;
        defaultGravity = Physics2D.gravity;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "map10")
        {
            Physics2D.gravity = SpaceGravityValue;
        }
        else
        {
            Physics2D.gravity = defaultGravity;
        }
    }
}
