using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controls the bedside phone ringing sequence, player interaction, and call dialogue.
/// Attach to the phone prop GameObject. Assign ringtoneClip and UI references in the Inspector.
///
/// Sequence:
///   1. ringStartDelay seconds after Start → phone begins ringing (OnPhoneRinging event)
///   2. BedroomManager wakes the player up
///   3. Player walks close → "[E] Answer Phone" prompt appears
///   4. Player presses E → phone picked up, dialogue plays, objective shown
/// </summary>
public class PhoneController : MonoBehaviour
{
    [Header("Ring Settings")]
    public float ringStartDelay = 8f;
    [Range(0f, 1f)] public float ringVolume = 0.65f;
    public AudioClip ringtoneClip;

    [Header("Interaction")]
    public float interactionRange = 2f;
    public Transform playerCamera;

    [Header("Pickup Animation")]
    public float pickupLiftHeight  = 0.12f;   // How high the phone lifts toward camera
    public float pickupDuration    = 0.6f;    // Seconds for the lift animation
    public float holdDuration      = 0.8f;    // Seconds phone is held before dialogue starts

    [Header("References")]
    public DialogueUI  dialogueUI;
    public ObjectiveUI objectiveUI;

    // ------------------------------------------------------------------ //
    // Static events consumed by BedroomManager
    public static event Action OnPhoneRinging;
    public static event Action OnCallAnswered;
    public static event Action OnCallEnded;

    // ------------------------------------------------------------------ //

    private AudioSource _audioSource;
    private bool _isRinging;
    private bool _callAnswered;

    private Vector3 _phoneOriginalLocalPos;
    private Quaternion _phoneOriginalLocalRot;

    private static readonly string[] DialogueLines =
    {
        "Hello...",
        "I'm sorry to call this late.",
        "My son went to the hospital earlier today and he hasn't come back yet.",
        "I'm really worried.",
        "Can you please go to the hospital and check if he is there?"
    };

    private const float LinePause      = 1.1f;
    private const string ObjectiveText = "Go to the hospital and find your friend.";

    // ------------------------------------------------------------------ //

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
            _audioSource = gameObject.AddComponent<AudioSource>();

        _audioSource.spatialBlend  = 1f;
        _audioSource.loop          = true;
        _audioSource.volume        = ringVolume;
        _audioSource.rolloffMode   = AudioRolloffMode.Linear;
        _audioSource.maxDistance   = 10f;
        _audioSource.playOnAwake   = false;
    }

    private void Start()
    {
        _phoneOriginalLocalPos = transform.localPosition;
        _phoneOriginalLocalRot = transform.localRotation;

        StartCoroutine(RingAfterDelay());
    }

    private void Update()
    {
        if (_callAnswered || !_isRinging) return;

        bool inRange = playerCamera != null &&
                       Vector3.Distance(playerCamera.position, transform.position) <= interactionRange;

        dialogueUI?.ShowInteractPrompt(inRange);

        if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            AnswerCall();
    }

    // ------------------------------------------------------------------ //

    private IEnumerator RingAfterDelay()
    {
        yield return new WaitForSeconds(ringStartDelay);

        _isRinging = true;
        OnPhoneRinging?.Invoke();

        if (ringtoneClip != null)
        {
            _audioSource.clip = ringtoneClip;
            _audioSource.Play();
        }
    }

    /// <summary>Called when the player presses E while in range. Starts the pickup and dialogue.</summary>
    public void AnswerCall()
    {
        if (_callAnswered) return;

        _callAnswered = true;
        _isRinging    = false;
        _audioSource.Stop();

        OnCallAnswered?.Invoke();
        StartCoroutine(PickupAndPlayCall());
    }

    // ------------------------------------------------------------------ //

    /// <summary>
    /// Lifts the phone prop toward the player camera, then plays the full dialogue sequence.
    /// </summary>
    private IEnumerator PickupAndPlayCall()
    {
        if (dialogueUI == null) yield break;

        dialogueUI.ShowInteractPrompt(false);

        // --- Phone pickup lift animation ---
        Vector3    startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;

        // Target: rise up by pickupLiftHeight and tilt forward slightly
        Vector3    liftPos = startPos + Vector3.up * pickupLiftHeight;
        Quaternion liftRot = Quaternion.Euler(startRot.eulerAngles + new Vector3(-20f, 0f, 0f));

        float elapsed = 0f;
        while (elapsed < pickupDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / pickupDuration);
            transform.localPosition = Vector3.Lerp(startPos, liftPos, t);
            transform.localRotation = Quaternion.Slerp(startRot, liftRot, t);
            yield return null;
        }

        // Hold the phone up briefly before speaking
        yield return new WaitForSeconds(holdDuration);

        // --- Dialogue ---
        dialogueUI.ShowCallerInfo("Unknown Caller");

        foreach (string line in DialogueLines)
        {
            yield return StartCoroutine(dialogueUI.TypeLine(line));
            yield return new WaitForSeconds(LinePause);
        }

        yield return new WaitForSeconds(0.5f);
        dialogueUI.Hide();

        // Put phone back down
        elapsed = 0f;
        while (elapsed < pickupDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / pickupDuration);
            transform.localPosition = Vector3.Lerp(liftPos, _phoneOriginalLocalPos, t);
            transform.localRotation = Quaternion.Slerp(liftRot, _phoneOriginalLocalRot, t);
            yield return null;
        }

        transform.localPosition = _phoneOriginalLocalPos;
        transform.localRotation = _phoneOriginalLocalRot;

        // Restore cursor lock so player can look around freely
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        OnCallEnded?.Invoke();
        objectiveUI?.ShowObjective(ObjectiveText);
    }
}

