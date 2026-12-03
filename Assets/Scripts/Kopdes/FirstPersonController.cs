using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Rig parts")]
    public Transform eyePoint;      // empty child at head height, camera is parented here in first person
    public GameObject bodyModel;    // the humanoid mesh - hidden in first person
    public Animator animator;       // optional: found on bodyModel automatically if left empty
    public float happyIdleInterval = 15f; // aerial view only: play HappyIdle occasionally

    [Header("Movement / look")]
    public float moveSpeed = 5f;
    public float lookSensitivity = 2f;
    public float gravity = 20f;

    [Header("Footsteps (guard only - customers never call this)")]
    public float footstepInterval = 0.42f;
    float nextFootstepTime;

    [Header("Catch system - no gun, no projectile")]
    public KeyCode catchKey = KeyCode.F;
    public float catchRange = 50f;
    public LayerMask catchMask = ~0;
    [Tooltip("Set at runtime by GameplaySceneBootstrapper - it lives under UICanvas in MainGameplay.")]
    public GameObject catchPromptPanel;
    public float catchCooldown = 0.25f;

    CharacterController controller;
    Camera cam;
    float verticalLook;
    float verticalVelocity;
    float nextCatchTime;
    bool active;
    float nextHappyTime;
    Thief targetedThief;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        ApplyVisuals(false); // aerial view: body visible
        SetIdle();
        if (catchPromptPanel != null) catchPromptPanel.SetActive(false);
    }

    // Called by CameraModeManager once the camera transition has finished.
    public void Enter(Camera c)
    {
        cam = c;
        active = true;
        verticalLook = 0f;
        ApplyVisuals(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Called by CameraModeManager the moment the player leaves first person.
    public void Exit()
    {
        active = false;
        targetedThief = null;
        if (catchPromptPanel != null) catchPromptPanel.SetActive(false);
        ApplyVisuals(false);
        SetIdle(); // must come AFTER ApplyVisuals: the model was inactive until that line
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ApplyVisuals(bool firstPerson)
    {
        if (bodyModel != null) bodyModel.SetActive(!firstPerson);
    }

    void SetIdle()
    {
        nextHappyTime = Time.time + happyIdleInterval;
        if (animator == null && bodyModel != null) animator = bodyModel.GetComponentInChildren<Animator>(true);
        if (animator == null) return;
        animator.SetBool("isIdle", true);
        animator.SetBool("isWalking", false);
        animator.ResetTrigger("playHappy");
    }

    void Update()
    {
        if (!active && animator != null && Time.time >= nextHappyTime)
        {
            nextHappyTime = Time.time + happyIdleInterval;
            animator.SetTrigger("playHappy");
        }

        if (!active) return;

        Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0f, Input.GetAxis("Vertical"));
        Vector3 move = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * moveSpeed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity -= gravity * Time.deltaTime;
        move.y = verticalVelocity;
        controller.Move(move * Time.deltaTime);

        if (controller.isGrounded && input.sqrMagnitude > 0.01f && Time.time >= nextFootstepTime)
        {
            nextFootstepTime = Time.time + footstepInterval;
            AudioManager.Instance?.PlayFootstep(transform);
        }

        float mouseX = Input.GetAxis("Mouse X") * lookSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * lookSensitivity;
        transform.Rotate(Vector3.up * mouseX);
        verticalLook = Mathf.Clamp(verticalLook - mouseY, -80f, 80f);
        eyePoint.localEulerAngles = new Vector3(verticalLook, 0f, 0f);

        UpdateCatchTarget();

        if (targetedThief != null && Time.time >= nextCatchTime &&
            (Input.GetKeyDown(catchKey) || Input.GetMouseButtonDown(0)))
        {
            nextCatchTime = Time.time + catchCooldown;
            targetedThief.Caught(); // plays the catch SFX at the thief and notifies DayManager
            targetedThief = null;
            if (catchPromptPanel != null) catchPromptPanel.SetActive(false);
        }
    }

    // The thief under the crosshair is the catch target. A prompt panel is shown beside the
    // crosshair for as long as one is targetable; the player presses F or left click to catch.
    void UpdateCatchTarget()
    {
        targetedThief = null;

        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, catchRange, catchMask, QueryTriggerInteraction.Ignore))
                targetedThief = hit.collider.GetComponentInParent<Thief>();
        }

        if (catchPromptPanel != null) catchPromptPanel.SetActive(targetedThief != null);
    }
}
