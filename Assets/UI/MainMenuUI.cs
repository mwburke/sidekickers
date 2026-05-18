using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the Main Menu scene.
/// Attach to a canvas root. Wire playButton and quitButton in the Inspector
/// (or let SetupMainMenu editor tool do it).
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        playButton?.onClick.AddListener(OnPlay);
        quitButton?.onClick.AddListener(OnQuit);
    }

    private void OnPlay()
    {
        // Load the first gameplay scene (index 1, or by name)
        SceneManager.LoadScene("SampleScene");
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
