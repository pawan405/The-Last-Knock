using UnityEngine;

/// <summary>
/// Revolving door that spins automatically when the player enters the trigger zone.
/// Place this on the door pivot GameObject. Door panels should be children of this object.
/// </summary>
public class RevolvingDoor : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float idleSpeed = 0f;
    public float activeSpeed = 90f;
    public float acceleration = 120f;
    public float deceleration = 60f;

    [Header("Trigger Detection")]
    public float triggerRadius = 2.5f;
    public LayerMask playerLayer = ~0;
    public string playerTag = "Player";

    [Header("Audio")]
    public AudioSource doorAudio;
    public AudioClip spinSound;
    [Range(0f, 1f)]
    public float spinVolume = 0.4f;

    private float currentSpeed = 0f;
    private bool playerNearby = false;
    private bool audioPlaying = false;

    private const string RotationAxis = "y";

    void Update()
    {
        DetectPlayer();
        UpdateRotationSpeed();
        Rotate();
        HandleAudio();
    }

    /// <summary>Detects if the player is within the trigger radius using OverlapSphere.</summary>
    void DetectPlayer()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, triggerRadius, playerLayer);
        playerNearby = false;

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag(playerTag) || hit.GetComponent<AdvancedPlayerController>() != null)
            {
                playerNearby = true;
                break;
            }
        }
    }

    /// <summary>Smoothly accelerates or decelerates the door rotation speed.</summary>
    void UpdateRotationSpeed()
    {
        float targetSpeed = playerNearby ? activeSpeed : idleSpeed;

        if (currentSpeed < targetSpeed)
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
        else
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, deceleration * Time.deltaTime);
    }

    void Rotate()
    {
        if (currentSpeed > 0.01f)
            transform.Rotate(Vector3.up, currentSpeed * Time.deltaTime, Space.World);
    }

    /// <summary>Plays spinning sound when door is active, stops when idle.</summary>
    void HandleAudio()
    {
        if (doorAudio == null || spinSound == null) return;

        bool shouldPlay = currentSpeed > 1f;

        if (shouldPlay && !audioPlaying)
        {
            doorAudio.clip = spinSound;
            doorAudio.loop = true;
            doorAudio.volume = spinVolume;
            doorAudio.Play();
            audioPlaying = true;
        }
        else if (!shouldPlay && audioPlaying)
        {
            doorAudio.Stop();
            audioPlaying = false;
        }

        if (audioPlaying)
            doorAudio.volume = Mathf.Lerp(doorAudio.volume, spinVolume * (currentSpeed / activeSpeed), Time.deltaTime * 5f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = playerNearby ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, triggerRadius);
    }
}
