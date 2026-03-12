using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Manages phone call subtitle display and the "Press E to Answer" interaction prompt.
/// Attach to the BedroomUI Canvas and assign panel references in the Inspector.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("Dialogue Panel")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI callerNameText;
    public TextMeshProUGUI dialogueBodyText;

    [Header("Interact Prompt")]
    public GameObject interactPromptPanel;

    [Header("Typewriter Settings")]
    [Range(0.02f, 0.12f)] public float typewriterSpeed = 0.04f;

    private void Start()
    {
        dialoguePanel?.SetActive(false);
        interactPromptPanel?.SetActive(false);
    }

    /// <summary>Shows or hides the "Press E to Answer" prompt above the phone.</summary>
    public void ShowInteractPrompt(bool visible)
    {
        interactPromptPanel?.SetActive(visible);
    }

    /// <summary>Activates the dialogue panel and sets the caller display name.</summary>
    public void ShowCallerInfo(string callerName)
    {
        dialoguePanel?.SetActive(true);
        if (callerNameText != null) callerNameText.text = callerName;
    }

    /// <summary>Writes the given text character by character for a typewriter effect.</summary>
    public IEnumerator TypeLine(string line)
    {
        if (dialogueBodyText == null) yield break;

        dialogueBodyText.text = string.Empty;
        foreach (char c in line)
        {
            dialogueBodyText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }
    }

    /// <summary>Hides all dialogue panels.</summary>
    public void Hide()
    {
        dialoguePanel?.SetActive(false);
        interactPromptPanel?.SetActive(false);
    }
}
