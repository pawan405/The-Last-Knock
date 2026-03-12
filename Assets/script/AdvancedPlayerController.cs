using UnityEngine;
using UnityEngine.InputSystem;

public class AdvancedPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 6f;
    public float jumpHeight = 1.2f;
    public float gravity = -15f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 80f;
    public Transform cameraHolder;

    [Header("Head Bob")]
    public float bobFrequencyWalk = 1.8f;
    public float bobFrequencySprint = 2.8f;
    public float bobAmplitudeY = 0.06f;
    public float bobAmplitudeX = 0.035f;
    public float bobSmoothSpeed = 10f;

    [Header("Footstep Sounds")]
    public AudioSource footstepAudio;
    public AudioClip[] footstepClips;
    public float stepIntervalWalk = 0.55f;
    public float stepIntervalSprint = 0.35f;

    [Header("Breathing Idle")]
    public float breatheAmplitude = 0.008f;
    public float breatheFrequency = 0.4f;

    // Set to false to freeze all player input (during cutscenes, calls, etc.)
    public bool InputEnabled { get; set; } = true;

    private CharacterController _controller;
    private Vector3 _velocity;
    private float _xRotation;

    private float _bobTimer;
    private Vector3 _cameraDefaultLocalPos;
    private float _stepTimer;
    private bool _isSprinting;
    private bool _isMoving;

    private const float GroundedVelocityReset = -2f;
    private const float PushForce = 8f;

    private void Start()
    {
        _controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Snapshot the default eye-level camera position AFTER BedroomManager may have moved it.
        // We delay one frame so BedroomManager.Start() has already run.
        StartCoroutine(SnapshotCameraPos());
    }

    private System.Collections.IEnumerator SnapshotCameraPos()
    {
        yield return null; // wait one frame
        if (cameraHolder != null)
            _cameraDefaultLocalPos = new Vector3(0f, 1.66f, -0.1f); // known standing eye level
    }

    private void Update()
    {
        if (InputEnabled)
        {
            Move();
            MouseLook();
            HandleFootsteps();
            // Only run head bob when we have control (not during wake-up animation)
            HandleHeadBob();
        }
    }

    private void Move()
    {
        Vector2 moveInput = Vector2.zero;
        if (Keyboard.current != null)
        {
            moveInput.x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
            moveInput.y = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
        }

        _isSprinting = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        _isMoving    = moveInput.sqrMagnitude > 0.01f && _controller.isGrounded;

        float speed = _isSprinting ? sprintSpeed : walkSpeed;
        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
        _controller.Move(move * (speed * Time.deltaTime));

        if (_controller.isGrounded && _velocity.y < 0)
            _velocity.y = GroundedVelocityReset;

        bool jumpPressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (jumpPressed && _controller.isGrounded)
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _velocity.y += gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }

    private void MouseLook()
    {
        if (Mouse.current == null || cameraHolder == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity * 0.01f;
        float mouseY = mouseDelta.y * mouseSensitivity * 0.01f;

        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -80f, 80f);

        cameraHolder.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    /// <summary>Simulates realistic head bob when walking or sprinting, and subtle breathing when idle.</summary>
    private void HandleHeadBob()
    {
        if (cameraHolder == null) return;

        Vector3 targetPos = _cameraDefaultLocalPos;

        if (_isMoving && InputEnabled)
        {
            float freq = _isSprinting ? bobFrequencySprint : bobFrequencyWalk;
            _bobTimer += Time.deltaTime * freq;

            float bobY = Mathf.Sin(_bobTimer * Mathf.PI * 2f) * bobAmplitudeY;
            float bobX = Mathf.Cos(_bobTimer * Mathf.PI) * bobAmplitudeX;

            targetPos = _cameraDefaultLocalPos + new Vector3(bobX, bobY, 0f);
        }
        else
        {
            _bobTimer = 0f;
            float breatheOffset = Mathf.Sin(Time.time * breatheFrequency * Mathf.PI * 2f) * breatheAmplitude;
            targetPos = _cameraDefaultLocalPos + new Vector3(0f, breatheOffset, 0f);
        }

        cameraHolder.localPosition = Vector3.Lerp(cameraHolder.localPosition, targetPos, Time.deltaTime * bobSmoothSpeed);
    }

    /// <summary>Plays randomized footstep sounds while the player is walking or sprinting on ground.</summary>
    private void HandleFootsteps()
    {
        if (!_isMoving || footstepAudio == null || footstepClips == null || footstepClips.Length == 0)
            return;

        _stepTimer -= Time.deltaTime;

        if (_stepTimer <= 0f)
        {
            _stepTimer = _isSprinting ? stepIntervalSprint : stepIntervalWalk;
            AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
            footstepAudio.PlayOneShot(clip, Random.Range(0.8f, 1f));
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody rb = hit.collider.attachedRigidbody;

        if (rb != null && !rb.isKinematic)
        {
            Vector3 pushDir = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);
            rb.AddForce(pushDir * PushForce, ForceMode.Impulse);
        }
    }
}
