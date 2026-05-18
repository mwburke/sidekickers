using UnityEngine;
using UnityEngine.UI;

/// <summary>Pause overlay. Shown/hidden by GameManager. Buttons call back into GameManager.</summary>
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Button      resumeButton;
    [SerializeField] private Button      restartButton;
    [SerializeField] private Button      mainMenuButton;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        resumeButton?.onClick.AddListener(()   => GameManager.Instance?.ResumeLevel());
        restartButton?.onClick.AddListener(()  => GameManager.Instance?.RestartLevel());
        mainMenuButton?.onClick.AddListener(() => GameManager.Instance?.GoToMainMenu());
        Hide();
    }

    public void Show() { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true;  canvasGroup.interactable = true;  }
    public void Hide() { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
}
