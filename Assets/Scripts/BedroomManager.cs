using System.Collections;
using UnityEngine;

/// <summary>
/// Orchestrates the bedroom intro sequence with eyes-closed fade effect.
///
/// Full flow:
///   1. Game starts → screen is BLACK (eyes closed, sleeping)
///   2. After ringStartDelay → phone rings → OnPhoneRinging fires
///   3. Eyes open slowly (black fades out)
///   4. Camera rises from pillow to standing height (wake-up animation)
///   5. Player gets movement control — walks to phone
///   6. Player presses E → call starts, movement locked
///   7. Call ends → movement unlocked, objective shown
/// </summary>
public class BedroomManager : MonoBehaviour
{
    [Header("Player")]
    public Transform playerTransform;
    public Transform sleepPosition;
    public Transform standPosition;

    [Header("Camera")]
    public Transform cameraHolder;

    [Header("Wake-Up Timing")]
    public float eyesOpenFadeDuration = 2.0f;  // How long the black screen fades out (eyes opening)
    public float wakeUpDelay          = 0.5f;  // Pause between eyes open and camera rising
    public float wakeUpDuration       = 3.0f;  // Duration of the camera rise animation

    [Header("Sleep Camera State")]
    public Vector3 sleepCameraLocalPos = new Vector3(0f, 0.18f, 0.05f);
    public Vector3 sleepCameraLocalRot = new Vector3(72f, 0f, 0f);

    [Header("Stand Camera State")]
    public Vector3 standCameraLocalPos = new Vector3(0f, 1.66f, -0.1f);
    public Vector3 standCameraLocalRot = new Vector3(0f, 0f, 0f);

    [Header("Screen Fade")]
    public CanvasGroup screenFadeGroup;  // Assign ScreenFade CanvasGroup from BedroomUI

    // ------------------------------------------------------------------ //

    private bool _hasWokenUp;
    private CharacterController      _characterController;
    private AdvancedPlayerController _playerController;

    private void OnEnable()
    {
        PhoneController.OnPhoneRinging += TriggerWakeUp;
        PhoneController.OnCallAnswered += LockPlayerDuringCall;
        PhoneController.OnCallEnded    += UnlockPlayerAfterCall;
    }

    private void OnDisable()
    {
        PhoneController.OnPhoneRinging -= TriggerWakeUp;
        PhoneController.OnCallAnswered -= LockPlayerDuringCall;
        PhoneController.OnCallEnded    -= UnlockPlayerAfterCall;
    }

    private void Start()
    {
        if (playerTransform == null) return;

        _characterController = playerTransform.GetComponent<CharacterController>();
        _playerController    = playerTransform.GetComponent<AdvancedPlayerController>();

        // Place player on the bed
        TeleportPlayer(sleepPosition);

        // Camera at sleeping pose (looking at ceiling, low on pillow)
        if (cameraHolder != null)
        {
            cameraHolder.localPosition = sleepCameraLocalPos;
            cameraHolder.localRotation = Quaternion.Euler(sleepCameraLocalRot);
        }

        // Screen starts completely black — eyes are closed
        if (screenFadeGroup != null)
            screenFadeGroup.alpha = 1f;

        // Player cannot move while sleeping
        if (_playerController != null)
            _playerController.InputEnabled = false;
    }

    // ------------------------------------------------------------------ //

    private void TriggerWakeUp()
    {
        if (_hasWokenUp) return;
        _hasWokenUp = true;
        StartCoroutine(WakeUpSequence());
    }

    private void LockPlayerDuringCall()
    {
        if (_playerController != null)
            _playerController.InputEnabled = false;
    }

    private void UnlockPlayerAfterCall()
    {
        if (_playerController != null)
            _playerController.InputEnabled = true;
    }

    // ------------------------------------------------------------------ //

    /// <summary>
    /// Wake-up sequence:
    ///   Phase 1 — Eyes open: black screen fades out slowly (eyesOpenFadeDuration)
    ///   Phase 2 — Groggy pause before stirring (wakeUpDelay)
    ///   Phase 3 — Camera rises from pillow to eye level (wakeUpDuration)
    ///   Phase 4 — Player body moves to StandPosition (second half of phase 3)
    ///   Phase 5 — Input unlocked, player can walk to phone
    /// </summary>
    private IEnumerator WakeUpSequence()
    {
        if (_characterController != null) _characterController.enabled = false;
        if (_playerController   != null) _playerController.InputEnabled = false;

        // --- Phase 1: Eyes open — fade black screen out ---
        if (screenFadeGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < eyesOpenFadeDuration)
            {
                elapsed += Time.deltaTime;
                screenFadeGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / eyesOpenFadeDuration);
                yield return null;
            }
            screenFadeGroup.alpha = 0f;
        }

        // --- Phase 2: Groggy pause ---
        yield return new WaitForSeconds(wakeUpDelay);

        // --- Phase 3 & 4: Camera rises + body moves ---
        float t2 = 0f;

        Vector3 bodyStart = playerTransform != null ? playerTransform.position    : Vector3.zero;
        Vector3 bodyEnd   = standPosition   != null ? standPosition.position      : bodyStart;

        Vector3    camStartPos = sleepCameraLocalPos;
        Vector3    camEndPos   = standCameraLocalPos;
        Quaternion camStartRot = Quaternion.Euler(sleepCameraLocalRot);
        Quaternion camEndRot   = Quaternion.Euler(standCameraLocalRot);

        while (t2 < wakeUpDuration)
        {
            t2 += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, t2 / wakeUpDuration);

            // Body lifts in the second half only (more realistic stand-up feel)
            if (playerTransform != null)
                playerTransform.position = Vector3.Lerp(bodyStart, bodyEnd,
                                           Mathf.Clamp01((t - 0.45f) / 0.55f));

            if (cameraHolder != null)
            {
                cameraHolder.localPosition = Vector3.Lerp(camStartPos, camEndPos, t);
                cameraHolder.localRotation = Quaternion.Slerp(camStartRot, camEndRot, t);
            }

            yield return null;
        }

        // Snap to final values
        if (playerTransform != null) playerTransform.position     = bodyEnd;
        if (cameraHolder   != null)
        {
            cameraHolder.localPosition = camEndPos;
            cameraHolder.localRotation = camEndRot;
        }

        if (_characterController != null) _characterController.enabled = true;

        // --- Phase 5: Give player control to walk to phone ---
        if (_playerController != null)
            _playerController.InputEnabled = true;
    }

    // ------------------------------------------------------------------ //

    /// <summary>Teleports the player safely by disabling CharacterController first.</summary>
    private void TeleportPlayer(Transform target)
    {
        if (playerTransform == null || target == null) return;
        if (_characterController != null) _characterController.enabled = false;
        playerTransform.position = target.position;
        if (_characterController != null) _characterController.enabled = true;
    }
}
