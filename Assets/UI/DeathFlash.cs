using System.Collections;
using UnityEngine;

/// <summary>Full-screen red flash on player death. Alpha 0 → 0.5 → 0 over duration.</summary>
public class DeathFlash : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float duration = 0.4f;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha           = 0f;
        canvasGroup.blocksRaycasts  = false;
        canvasGroup.interactable    = false;
    }

    public void Flash()
    {
        StopAllCoroutines();
        StartCoroutine(DoFlash());
    }

    private IEnumerator DoFlash()
    {
        float half = duration * 0.5f, t = 0f;
        while (t < half) { canvasGroup.alpha = Mathf.Lerp(0f, 0.5f, t / half); t += Time.unscaledDeltaTime; yield return null; }
        t = 0f;
        while (t < half) { canvasGroup.alpha = Mathf.Lerp(0.5f, 0f,  t / half); t += Time.unscaledDeltaTime; yield return null; }
        canvasGroup.alpha = 0f;
    }
}
