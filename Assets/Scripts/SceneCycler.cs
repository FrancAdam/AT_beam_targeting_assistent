using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SceneCycler : MonoBehaviour
{
    [SerializeField] private Key nextKey = Key.Digit1;
    [SerializeField] private Key previousKey = Key.Digit2;

    private static SceneCycler instance;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb[nextKey].wasPressedThisFrame) LoadRelative(1);
        else if (kb[previousKey].wasPressedThisFrame) LoadRelative(-1);
    }

    private void LoadRelative(int step)
    {
        int count = SceneManager.sceneCountInBuildSettings;
        if (count <= 1) return;

        int current = SceneManager.GetActiveScene().buildIndex;
        int target = (current + step + count) % count; // wraps both directions
        SceneManager.LoadScene(target);
    }
}