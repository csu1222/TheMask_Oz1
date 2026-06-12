using Unity.Cinemachine;
using UnityEngine;

public class PlayerController : MonoBehaviour
{   
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 9f;

    [Header("Camera")]
    [SerializeField] private Transform mainCameraTransform;

    [Header("Weapon Settings")]
    [SerializeField] private Transform firePoint;

    [Header("Aim Settings")]
    [SerializeField] private CinemachineCamera regularCamera;
    [SerializeField] private CinemachineCamera aimCamera;

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("조준/발사 정밀 설정")]
    [SerializeField] private LayerMask excludeLayers;

    [Header("Animation Settings")]
    [SerializeField] private float animationSmoothTime = 0.1f;

    public float rotationSpeed = 10f;
    
    private Rigidbody rb;
    private PlayerAnimation playerAnim; 
    private PlayerEquipment playerEquipment; // ★ 추가
    
    private float horizontalInput;
    private float verticalInput;
    private bool isRunning;
    private float currentMoveSpeed;
    private float nextFireTime = 0f;
    private bool isAiming = false;
    private bool canMove = true;
    private bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerAnim = GetComponent<PlayerAnimation>(); 
        playerEquipment = GetComponent<PlayerEquipment>(); // ★ 캐싱
        rb.freezeRotation = true;

        if (mainCameraTransform == null && Camera.main != null)
        {
            mainCameraTransform = Camera.main.transform;
        }
    }

    void Start()
    {
        SetCursorState(true);
    }

    void Update()
    {
        if (canMove) 
        {
            HandleWeaponToggle(); // 1번 키 입력
            HandleMoveInput();
            
            // 무장 상태일 때만 사격/조준 가능
            if (playerEquipment.IsArmed)
            {
                CheckFire();
                HandleAimInput();
            }
            else if (isAiming)
            {
                ForceReleaseAim();
            }

            HandleJump();
        }
        else
        {
            playerAnim.UpdateMoveAnimation(0f, 0f, false, animationSmoothTime);
        }
    }

    void FixedUpdate()
    {
        CheckGroundStatus();
        HandleMovement();
        HandleRotate();
        HandleWeaponPitch();
    }

    private void HandleWeaponToggle()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            bool isArmed = playerEquipment.ToggleWeapon();
            playerAnim.SetArmedState(isArmed);
        }
    }

    private void HandleMoveInput()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
        isRunning = Input.GetKey(KeyCode.LeftShift);
    }

    private void HandleMovement()
    {
        // ★ WeaponData에 정의된 조준 속도를 실시간 적용
        float currentAimWalkSpeed = playerEquipment.CurrentWeapon != null ? playerEquipment.CurrentWeapon.aimWalkSpeed : 2.5f;
        currentMoveSpeed = isAiming ? currentAimWalkSpeed : (isRunning && verticalInput > 0 ? runSpeed : walkSpeed);

        bool hasInput = Mathf.Abs(horizontalInput) > 0.01f || Mathf.Abs(verticalInput) > 0.01f;
        Vector3 moveDir = Vector3.zero;

        if (hasInput)
        {
            moveDir = (transform.forward * verticalInput + transform.right * horizontalInput).normalized;
        }
        else
        {
            currentMoveSpeed = 0f;
        }
        
        rb.linearVelocity = new Vector3(moveDir.x * currentMoveSpeed, rb.linearVelocity.y, moveDir.z * currentMoveSpeed);

        if (canMove)
            playerAnim.UpdateMoveAnimation(horizontalInput, verticalInput, isRunning, animationSmoothTime);
        else
            playerAnim.UpdateMoveAnimation(0f, 0f, false, animationSmoothTime);
    }

    private void HandleRotate()
    {
        if (mainCameraTransform == null) return;

        Vector3 cameraForward = mainCameraTransform.forward;
        cameraForward.y = 0f;

        if (cameraForward.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(cameraForward);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.fixedDeltaTime * rotationSpeed);
        }
    }

    private void HandleWeaponPitch()
    {
        if (firePoint == null || mainCameraTransform == null) return;

        float cameraPitch = mainCameraTransform.eulerAngles.x;
        if (cameraPitch > 180f) cameraPitch -= 360f;

        firePoint.localRotation = Quaternion.Euler(cameraPitch, firePoint.localRotation.eulerAngles.y, firePoint.localRotation.eulerAngles.z);
    }

    private void HandleAimInput()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        if (Input.GetMouseButton(1))
        {
            if (!isAiming)
            {
                isAiming = true;
                regularCamera.Priority = 10;
                aimCamera.Priority = 15; 
            }
        }
        else
        {
            if (isAiming) ForceReleaseAim();
        }
    }

    private void ForceReleaseAim()
    {
        isAiming = false;
        regularCamera.Priority = 15;
        aimCamera.Priority = 10;
    }

    private void CheckGroundStatus()
    {
        if (groundCheckPoint == null) return;
        isGrounded = Physics.CheckSphere(groundCheckPoint.position, groundCheckRadius, groundLayer);
        playerAnim.SetGrounded(isGrounded);
    }

    private void HandleJump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            playerAnim.PlayJump();
        }
    }

    private void CheckFire()
    {
        WeaponData weapon = playerEquipment.CurrentWeapon;
        if (weapon == null) return; // 무기 데이터가 없으면 발사 불가

        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            if (mainCameraTransform == null || firePoint == null) return;

            Ray cameraRay = new Ray(mainCameraTransform.position, mainCameraTransform.forward);
            
            // ★ WeaponData의 사거리(maxDistance) 적용
            Vector3 targetPoint = Physics.Raycast(cameraRay, out RaycastHit hit, weapon.maxDistance, ~excludeLayers) 
                ? hit.point 
                : cameraRay.GetPoint(weapon.maxDistance);

            GameObject bullet = BulletManager.Instance.GetBullet();
            if (bullet == null) return;

            bullet.transform.position = firePoint.position;
            bullet.transform.rotation = Quaternion.LookRotation((targetPoint - firePoint.position).normalized);

            if (bullet.TryGetComponent<Bullet>(out var bulletScript))
            {
                bulletScript.ResetTrail();
                bulletScript.SetDamage(weapon.damage);
            }

            nextFireTime = Time.time + weapon.fireRate;
        }
    }

    private void SetCursorState(bool lockCursor)
    {
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;
    }

    public void SetMovementActive(bool active)
    {
        canMove = active;
        if (!active && rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheckPoint == null) return;
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
    }
}