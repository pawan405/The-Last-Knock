using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Displays a new game objective on screen with a fade-in/hold/fade-out animation.
/// Attach to the BedroomUI Canvas and assign panel references in the Inspector.
/// </summary>
public class ObjectiveUI : MonoBehaviour
{
    [Header("Objective Panel")]
    public GameObject objectivePanel;
    public TextMeshProUGUI objectiveLabelText;
    public TextMeshProUGUI objectiveBodyText;

    [Header("Animation")]
    public float fadeDuration = 1f;
    public float holdDuration = 5f;

    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        if (objectivePanel == null) return;

        _canvasGroup = objectivePanel.GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
            _canvasGroup = objectivePanel.AddComponent<CanvasGroup>();

        _canvasGroup.alpha = 0f;
        objectivePanel.SetActive(false);
    }

    /// <summary>Shows the objective text with a fade-in, hold, and fade-out sequence.</summary>
    public void ShowObjective(string text)
    {
        if (objectiveBodyText  != null) objectiveBodyText.text  = text;
        if (objectiveLabelText != null) objectiveLabelText.text = "NEW OBJECTIVE";
        StartCoroutine(FadeSequence());
    }

    private IEnumerator FadeSequence()
    {
        objectivePanel.SetActive(true);
        yield return StartCoroutine(Fade(0f, 1f));
        yield return new WaitForSeconds(holdDuration);
        yield return StartCoroutine(Fade(1f, 0f));
        objectivePanel.SetActive(false);
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }
        _canvasGroup.alpha = to;
    }
}
