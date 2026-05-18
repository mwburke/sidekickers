using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Level-complete overlay. Shows hero time and star rating.</summary>
public class LevelCompleteUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text    timeLabel;
    [SerializeField] private TMP_Text    starsLabel;
    [SerializeField] private Button      restartButton;
    [SerializeField] private Button      nextButton;     // disabled until Phase 2

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        restartButton?.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
        if (nextButton != null) nextButton.interactable = false;
        Hide();
    }

    public void Show(float heroTime, int stars)
    {
        if (timeLabel != null)
        {
            int   m = (int)(heroTime / 60f);
            float s = heroTime % 60f;
            timeLabel.text = $"{m}:{s:00.000}";
        }
        if (starsLabel != null)
            starsLabel.text = (stars >= 1 ? "★" : "☆") +
                              (stars >= 2 ? "★" : "☆") +
                              (stars >= 3 ? "★" : "☆");

        canvasGroup.alpha          = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable   = true;
    }

    private void Hide() { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
}
