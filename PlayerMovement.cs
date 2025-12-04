using System;
using System.Diagnostics;
using UnityEngine;
using Random = UnityEngine.Random; // Thêm dòng này để làm rõ hàm Random

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float runMultiplier = 2f;
    public float rotationSpeed = 2f;
    public float jumpHeight = 5f;

    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float staminaDecreaseRate = 20f;
    public float staminaRecoverRate = 10f;
    private float currentStamina;
    private bool isRunning = false;

    [Header("Camera Settings")]
    public Transform cameraPivot;
    public Transform cameraTransform;

    public float minVerticalAngle = -80f;
    public float maxVerticalAngle = 80f;

    public float zoomMin = 2f;
    public float zoomMax = 20f;
    public float zoomSpeed = 5f;
    private float currentZoom = 5f;

    //  Biến mới cho ML-Agents 
    [Header("AI Training Mode")]
    [Tooltip("Đánh dấu nếu đây là Player do AI điều khiển để Boss tập luyện")]
    public bool isTrainingDummy = false;
    [Tooltip("Kéo đối tượng Boss (Agent) vào đây")]
    public Transform bossTransform;
    [Tooltip("Khoảng cách mà Player AI cảm thấy 'an toàn' và đi lang thang")]
    public float safeDistance = 15f;

    private Vector3 wanderTarget;
    private float wanderTimer;
    //  Biến mới cho ML-Agents

    private CharacterController controller;
    private Animator myAnimator; // Thêm biến Animator
    private Vector3 velocity;
    private int jumpCount = 0;
    private int maxJumpCount = 2;
    private float gravity = -100f;
    private float xRotation = 0f;

    // Timer để log thông tin định kỳ
    private float logTimer = 0f;
    private float logInterval = 0.5f;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        myAnimator = GetComponent<Animator>(); //Lấy component Animator
        currentStamina = maxStamina;
        currentZoom = Vector3.Distance(cameraPivot.position, cameraTransform.position);

        if (!isTrainingDummy)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        // Chuyển đổi logic dựa trên việc đây là AI hay Người chơi
        if (isTrainingDummy)
        {
            // Chạy logic AI cho Player
            RunTrainingAI();
            logTimer = 0f; // Tắt log khi đang training
        }
        else
        {
            // Logic cho người chơi bình thường
            RotateCameraWithMouse();
            HandleZoom();
            HandleMovement();
            HandleJump();
            LogStatus();
        }

        // ApplyGravity phải được gọi ở cả hai chế độ,
        // vì cả HandleMovement và RunTrainingAI đều sử dụng 'velocity'
        ApplyGravity();
    }


    private void RotateCameraWithMouse()
    {
        float mouseX = Input.GetAxis("Mouse X") * rotationSpeed;
        float mouseY = Input.GetAxis("Mouse Y") * rotationSpeed;

        transform.Rotate(Vector3.up * mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, minVerticalAngle, maxVerticalAngle);
        if (cameraPivot != null)
            cameraPivot.localEulerAngles = new Vector3(xRotation, 0f, 0f);
    }

    private void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0f && cameraTransform != null && cameraPivot != null)
        {
            currentZoom -= scroll * zoomSpeed;
            currentZoom = Mathf.Clamp(currentZoom, zoomMin, zoomMax);
            cameraTransform.localPosition = new Vector3(0f, 0f, -currentZoom);
        }
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            jumpCount = 0;
        }
        else
        {
            velocity.y += gravity * Time.deltaTime;
        }
    }

    private void HandleMovement()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        bool shiftPressed = Input.GetKey(KeyCode.LeftShift);
        bool isMoving = Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f;

        float speed = walkSpeed;

        if (shiftPressed && isMoving && currentStamina > 20f)
        {
            isRunning = true;
        }
        if (!shiftPressed || currentStamina <= 0f || !isMoving)
        {
            isRunning = false;
        }

        if (isRunning)
        {
            speed *= runMultiplier;
            currentStamina -= staminaDecreaseRate * Time.deltaTime;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }
        else
        {
            if (!shiftPressed)
            {
                currentStamina += staminaRecoverRate * Time.deltaTime;
            }
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }

        Vector3 move = transform.right * horizontal + transform.forward * vertical;

        // Dùng move.magnitude để lấy độ lớn vận tốc (0 khi đứng yên, >0 khi chạy)
        myAnimator.SetFloat("Speed", move.magnitude);

        // Đã di chuyển ApplyGravity() ra ngoài, nên velocity luôn được cập nhật
        controller.Move((move * speed + velocity) * Time.deltaTime);
    }

    private void HandleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && jumpCount < maxJumpCount)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpCount++;
        }
    }

    private void LogStatus()
    {
        logTimer += Time.deltaTime;
        if (logTimer >= logInterval)
        {
            Vector3 horizontalVelocity = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
            float currentSpeed = horizontalVelocity.magnitude;

            //UnityEngine.Debug.Log($"Tốc độ: {currentSpeed:F2} m/s | Thể lực: {currentStamina:F0}/{maxStamina}");
            //logTimer = 0f;
        }
    }

    // --- CÁC HÀM CŨ VẪN GIỮ LẠI CHO BOSSAGENT SỬ DỤNG ---

    public float GetStaminaPercent()
    {
        return currentStamina / maxStamina;
    }

    public Vector3 GetCurrentVelocity()
    {
        //khi di chuyển leo trèo thì tính vận tốc = 0
        return new Vector3(controller.velocity.x, 0, controller.velocity.z);
    }

    public float rage = 0f; //yếu tố thứ 5 "nộ" (Không dùng cho ML-Agents nhưng cứ để lại)

    public float GetRage()
    {
        return rage;
    }

    // *** START: CÁC HÀM HOÀN TOÀN MỚI CHO ML-AGENTS ***

    /// <summary>
    /// Hàm này được BossAgent gọi để reset người chơi khi bắt đầu vòng huấn luyện mới
    /// </summary>
    public void ResetForTraining(Vector3 spawnPosition)
    {
        // Tạm thời vô hiệu hóa CharacterController để dịch chuyển vị trí
        controller.enabled = false;
        transform.position = spawnPosition;
        controller.enabled = true;

        currentStamina = maxStamina; // Hồi đầy thể lực
        velocity = Vector3.zero;
        wanderTimer = 0;
    }

    /// <summary>
    /// Logic AI đơn giản cho người chơi (dummy) tự di chuyển khi tập luyện
    /// </summary>
    private void RunTrainingAI()
    {
        if (bossTransform == null)
        {
            UnityEngine.Debug.LogError("Boss Transform chưa được gán trên " + gameObject.name);
            return;
        }

        float distanceToBoss = Vector3.Distance(transform.position, bossTransform.position);

        Vector3 moveDirection;
        bool shouldRun = false;

        if (distanceToBoss < safeDistance)
        {
            // Bị dí -> Chạy trốn!
            // Xoay người về hướng chạy
            moveDirection = (transform.position - bossTransform.position).normalized;
            transform.LookAt(transform.position + moveDirection);
            shouldRun = true;
        }
        else
        {
            // An toàn -> Đi lang thang
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0)
            {
                // Chọn một hướng ngẫu nhiên
                Vector3 randomDirection = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)).normalized;
                wanderTarget = randomDirection;
                wanderTimer = Random.Range(3f, 6f); // Đổi hướng sau 3-6 giây
            }
            moveDirection = wanderTarget;
            // Xoay người về hướng đi
            if (moveDirection.sqrMagnitude > 0.1f)
                transform.LookAt(transform.position + moveDirection);
            shouldRun = false;
        }

        // Cập nhật thể lực
        if (shouldRun && currentStamina > 0)
        {
            isRunning = true;
            currentStamina -= staminaDecreaseRate * Time.deltaTime;
        }
        else
        {
            isRunning = false;
            currentStamina += staminaRecoverRate * Time.deltaTime;
        }
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);

        // Di chuyển
        float speed = (shouldRun && currentStamina > 0) ? (walkSpeed * runMultiplier) : walkSpeed;

        // *** DÒNG MỚI 3b: Ra lệnh cho Animator ***
        // AI luôn di chuyển (chạy trốn hoặc lang thang)
        myAnimator.SetFloat("Speed", moveDirection.magnitude);

        // Đã di chuyển ApplyGravity() ra ngoài, nên velocity luôn được cập nhật
        controller.Move((moveDirection * speed + velocity) * Time.deltaTime);
    }
    // *** END: CÁC HÀM HOÀN TOÀN MỚI CHO ML-AGENTS ***
}