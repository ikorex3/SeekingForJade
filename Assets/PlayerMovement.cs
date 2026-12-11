using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : NetworkBehaviour
{
    public static PlayerMovement LocalInstance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        LocalInstance = null;
    }

    [Header("Movement Speeds")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8.5f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Look & Physics")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float pushPower = 2.0f;
    [SerializeField] private Transform playerCamera;

    private CharacterController controller;
    private Camera cachedPlayerCamera;
    private SeekingForJade.Player.PlayerToysController toysController;
    private bool invertY = false;
    private float xRotation = 0f;
    private Vector3 verticalVelocity;
    private float jumpCooldownTimer = 0f;
    private float footstepDistanceAccumulator = 0f;
    private bool isSeated = false;
    private float seatedInputCooldown = 0f;
    private Vector3 seatedAnchorPos;
    private SeekingForJade.Environment.CourtyardBenchSeat activeBenchSeat;

    public float LocalMoveX { get; private set; }
    public float LocalMoveZ { get; private set; }
    public float HorizontalSpeed { get; private set; }
    public bool IsGrounded { get; private set; } = true;
    public bool IsSprinting { get; private set; }
    public float LookPitch => xRotation;
    public bool IsSeated => isSeated;
    public bool IsFlyMode => isFlyMode;

    private bool isFlyMode = false;

    public void SetFlyMode(bool enabled)
    {
        isFlyMode = enabled;
        verticalVelocity = Vector3.zero;
        if (controller != null && !isSeated)
        {
            controller.enabled = !isFlyMode;
        }
    }

    public void EnterSeatedState(Vector3 seatPos, Quaternion seatRot, SeekingForJade.Environment.CourtyardBenchSeat benchSeat)
    {
        isSeated = true;
        seatedInputCooldown = 0.25f;
        seatedAnchorPos = seatPos;
        activeBenchSeat = benchSeat;
        verticalVelocity = Vector3.zero;
        LocalMoveX = 0f;
        LocalMoveZ = 0f;
        HorizontalSpeed = 0f;
        IsSprinting = false;
        IsGrounded = true;

        if (controller != null) controller.enabled = false;
        transform.position = seatPos;
        transform.rotation = seatRot;
    }

    public void ExitSeatedState(Vector3 standPos)
    {
        if (!isSeated) return;
        isSeated = false;
        activeBenchSeat = null;
        verticalVelocity = Vector3.zero;
        transform.position = standPos;
        if (controller != null) controller.enabled = true;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        TryGetComponent(out toysController);
        if (playerCamera != null)
        {
            cachedPlayerCamera = playerCamera.GetComponent<Camera>();
        }
        if (cachedPlayerCamera == null)
        {
            cachedPlayerCamera = GetComponentInChildren<Camera>();
        }

        SeekingForJade.Core.GameSettingsManager.OnSettingsChanged += ApplySettings;
        ApplySettings();
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        SeekingForJade.Core.GameSettingsManager.OnSettingsChanged -= ApplySettings;
    }

    private void ApplySettings()
    {
        SeekingForJade.Core.GameSettingsManager.EnsureLoaded();
        mouseSensitivity = SeekingForJade.Core.GameSettingsManager.MouseSensitivity;
        invertY = SeekingForJade.Core.GameSettingsManager.InvertY;
        if (cachedPlayerCamera != null)
        {
            cachedPlayerCamera.fieldOfView = SeekingForJade.Core.GameSettingsManager.FieldOfView;
        }
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            if (playerCamera != null)
            {
                if (playerCamera.TryGetComponent<Camera>(out var cam))
                {
                    cam.enabled = false;
                }
                if (playerCamera.TryGetComponent<AudioListener>(out var listener))
                {
                    listener.enabled = false;
                }
            }
            return;
        }

        LocalInstance = this;

        ApplySettings();
        SeekingForJade.Environment.LobbyCameraController.SetLocalPlayerPresent(true);
        if (!SeekingForJade.UI.GameMenuController.IsGameplayBlocked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        SeekingForJade.Environment.LobbyCameraController.RefreshActiveState();
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SeekingForJade.Environment.LobbyCameraController.SetLocalPlayerPresent(false);
            SeekingForJade.Environment.LobbyCameraController.RefreshActiveState();
        }
    }

    private void Update()
    {
        if (!IsOwner) return;
        if (SeekingForJade.UI.GameMenuController.IsGameplayBlocked ||
            SeekingForJade.Player.ShopCameraController.IsInShopFocus)
        {
            LocalMoveX = 0f;
            LocalMoveZ = 0f;
            HorizontalSpeed = 0f;
            IsSprinting = false;
            if (controller != null) IsGrounded = controller.isGrounded;
            return;
        }

        var keyboard = Keyboard.current;

        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.deltaTime;
        }

        bool isRidingCart = toysController != null && toysController.IsRidingHandcart;

        var mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue() * mouseSensitivity;

            transform.Rotate(0f, mouseDelta.x, 0f);

            float pitchDelta = invertY ? -mouseDelta.y : mouseDelta.y;
            xRotation -= pitchDelta;
            xRotation = Mathf.Clamp(xRotation, -85f, 85f);

            if (playerCamera != null)
            {
                playerCamera.localEulerAngles = new Vector3(xRotation, 0f, 0f);
            }
        }

        if (isSeated)
        {
            if (seatedInputCooldown > 0f) seatedInputCooldown = Mathf.Max(0f, seatedInputCooldown - Time.deltaTime);
            transform.position = seatedAnchorPos;
            LocalMoveX = 0f;
            LocalMoveZ = 0f;
            HorizontalSpeed = 0f;
            IsSprinting = false;
            IsGrounded = true;
            verticalVelocity.y = 0f;

            if (IsOwner && seatedInputCooldown <= 0f && keyboard != null &&
                (keyboard.spaceKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
            {
                if (activeBenchSeat != null) activeBenchSeat.RequestStandLocal();
                else ExitSeatedState(seatedAnchorPos + transform.forward * 0.9f);
            }
            return;
        }

        if (isRidingCart)
        {
            LocalMoveX = 0f;
            LocalMoveZ = 0f;
            HorizontalSpeed = 0f;
            IsSprinting = false;
            IsGrounded = true;
            verticalVelocity.y = 0f;
            return;
        }

        if (isFlyMode && keyboard != null)
        {
            bool fast = keyboard.leftShiftKey.isPressed;
            float flySpeed = fast ? 26f : 12f;
            Vector3 fwd = playerCamera != null ? playerCamera.forward : transform.forward;
            Vector3 right = playerCamera != null ? playerCamera.right : transform.right;

            Vector3 dir = Vector3.zero;
            if (keyboard.wKey.isPressed) dir += fwd;
            if (keyboard.sKey.isPressed) dir -= fwd;
            if (keyboard.dKey.isPressed) dir += right;
            if (keyboard.aKey.isPressed) dir -= right;
            if (keyboard.spaceKey.isPressed) dir += Vector3.up;
            if (keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed) dir += Vector3.down;

            if (dir.sqrMagnitude > 0.001f)
            {
                transform.position += dir.normalized * (flySpeed * Time.deltaTime);
            }

            verticalVelocity = Vector3.zero;
            LocalMoveX = 0f;
            LocalMoveZ = 0f;
            HorizontalSpeed = 0f;
            IsGrounded = false;
            IsSprinting = fast;
            return;
        }

        if (keyboard != null)
        {
            bool isGrounded = controller.isGrounded;

            if (isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
            }

            float speedScale = toysController != null ? toysController.MoveSpeedMultiplier : 1f;
            float jumpScale = toysController != null ? toysController.JumpHeightMultiplier : 1f;

            bool isSprinting = keyboard.leftShiftKey.isPressed;
            float currentSpeed = (isSprinting ? sprintSpeed : walkSpeed) * speedScale;

            float x = 0f;
            float z = 0f;
            if (keyboard.wKey.isPressed) z += 1f;
            if (keyboard.sKey.isPressed) z -= 1f;
            if (keyboard.aKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed) x += 1f;

            Vector3 moveDirection = (transform.forward * z + transform.right * x).normalized;
            if (keyboard.spaceKey.wasPressedThisFrame && isGrounded && jumpCooldownTimer <= 0f)
            {
                verticalVelocity.y = Mathf.Sqrt((jumpHeight * jumpScale) * -2f * gravity);
                jumpCooldownTimer = 0.2f;
            }

            verticalVelocity.y += gravity * Time.deltaTime;

            Vector3 motion = (moveDirection * currentSpeed + verticalVelocity) * Time.deltaTime;
            controller.Move(motion);

            float sprintMult = isSprinting ? 1.6f : 1.0f;
            LocalMoveX = x * sprintMult;
            LocalMoveZ = z * sprintMult;
            HorizontalSpeed = moveDirection.sqrMagnitude > 0.001f ? currentSpeed : 0f;
            IsGrounded = isGrounded;
            IsSprinting = isSprinting && moveDirection.sqrMagnitude > 0.001f;

            if (isGrounded && moveDirection.sqrMagnitude > 0.001f && toysController != null)
            {
                float strideLength = Mathf.Clamp(1.85f * toysController.CurrentScale, 0.85f, 2.75f);
                footstepDistanceAccumulator += currentSpeed * Time.deltaTime;
                if (footstepDistanceAccumulator >= strideLength)
                {
                    footstepDistanceAccumulator -= strideLength;
                    toysController.PlayFootstepSound();
                }
            }
            else
            {
                footstepDistanceAccumulator = 0f;
            }
        }
        else
        {
            LocalMoveX = 0f;
            LocalMoveZ = 0f;
            HorizontalSpeed = 0f;
            IsSprinting = false;
            IsGrounded = controller != null ? controller.isGrounded : true;
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!IsOwner) return;

        Rigidbody body = hit.collider.attachedRigidbody;
        if (body == null || body.isKinematic) return;
        if (hit.moveDirection.y < -0.3f) return;

        Vector3 pushDir = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z);
        Vector3 force = pushDir * pushPower;
        NetworkObject netObj = hit.collider.GetComponent<NetworkObject>();
        if (netObj != null)
        {
            PushServerRpc(netObj.NetworkObjectId, force);
        }
        else
        {
            body.linearVelocity = force;
        }
    }

    [ServerRpc]
    private void PushServerRpc(ulong networkObjectId, Vector3 force)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(networkObjectId, out NetworkObject netObj))
        {
            Rigidbody rb = netObj.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = force;
            }
        }
    }
}