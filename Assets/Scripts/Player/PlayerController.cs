using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed   = 5f;
    public float sprintSpeed = 9f;
    public float gravity     = -20f;
    public float jumpHeight  = 1.2f;

    [Header("Mouse Look")]
    public float     mouseSensitivity    = 2f;
    public float     verticalClampAngle = 80f;
    public Transform cameraTransform;

    private CharacterController controller;
    private Vector3 velocity;
    private float   verticalRotation;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        // Курсор блокується MenuManager після натискання «ГРАТИ» — тут нічого не робимо
    }

    void Update()
    {
        // Рух і погляд вимкнені поки гра не активна (меню, пауза, кінець)
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive()) return;

        if (Cursor.lockState == CursorLockMode.Locked)
            HandleMouseLook();

        HandleMovement();
    }

    void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        verticalRotation -= mouseY;
        verticalRotation  = Mathf.Clamp(verticalRotation, -verticalClampAngle, verticalClampAngle);

        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    void HandleMovement()
    {
        bool grounded = controller.isGrounded;
        if (grounded && velocity.y < 0f)
            velocity.y = -2f;

        float h      = Input.GetAxis("Horizontal");
        float v      = Input.GetAxis("Vertical");
        bool  sprint = Input.GetKey(KeyCode.LeftShift);
        bool  jump   = Input.GetButtonDown("Jump");

        float   speed = sprint ? sprintSpeed : walkSpeed;
        Vector3 move  = transform.right * h + transform.forward * v;
        if (move.magnitude > 1f) move.Normalize();

        controller.Move(move * speed * Time.deltaTime);

        if (jump && grounded)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}
