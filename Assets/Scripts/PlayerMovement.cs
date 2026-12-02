using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    private CharacterController controller;
    private Vector2 moveInput;

    public float gravity = -9.8f;
    private float verticalVelocity;

    public Transform modelTransform;
    public Transform cameraPivot;
    private Animator animator;

    private bool isRunning;
    private bool isMoving;
    public float walkSpeed = 3f;
    public float runSpeed = 6f;

    public float jumpForce = 5f;

    [Header("Sprint: 3 s de duracion, 15 s de enfriamiento")]
    [Tooltip("Segundos que dura cada sprint")]
    public float sprintDuration = 3f;
    [Tooltip("Segundos que hay que esperar para volver a esprintar")]
    public float sprintCooldown = 15f;

    private float sprintTimeLeft;   // tiempo restante de sprint activo
    private float cooldownLeft;     // tiempo restante de enfriamiento
    private bool sprintHeld;        // el jugador mantiene pulsado

    /// <summary>true si ahora mismo se esta esprintando</summary>
    public bool IsSprinting => sprintTimeLeft > 0f;
    /// <summary>true si el sprint ya esta listo para usarse</summary>
    public bool IsSprintReady => cooldownLeft <= 0f;
    /// <summary>0..1. 1 = listo, 0 = recargando</summary>
    public float SprintReady01 => sprintCooldown <= 0f ? 1f : Mathf.Clamp01(1f - cooldownLeft / sprintCooldown);
    /// <summary>Segundos restantes de enfriamiento</summary>
    public float SprintCooldownLeft => Mathf.Max(0f, cooldownLeft);
    /// <summary>Segundos restantes del sprint activo</summary>
    public float SprintTimeLeft => Mathf.Max(0f, sprintTimeLeft);

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        cooldownLeft = 0f;
        sprintTimeLeft = 0f;
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }

    // Update is called once per frame
    void Update()
    {
        TickSprint();

        float currentSpeed = (IsSprinting && isMoving) ? runSpeed : walkSpeed;

        if (controller.isGrounded && verticalVelocity<0)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 forward = cameraPivot.forward;
        Vector3 right = cameraPivot.right;
        forward.y = 0;
        right.y = 0;
        forward.Normalize();
        right.Normalize();

        Vector3 desiredMoveDir = (forward * moveInput.y + right * moveInput.x);

        if (desiredMoveDir.magnitude > 0.1f)
        {
            Quaternion targetRotaion = Quaternion.LookRotation(desiredMoveDir);
            modelTransform.rotation = Quaternion.Slerp(modelTransform.rotation, targetRotaion, 15f * Time.deltaTime);
        }
        
        Vector3 velocity = desiredMoveDir * currentSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        UpdateAnimations();
    }

    /// <summary>
    /// Regla: solo se puede esprintar 1 vez cada 15 s, y cada uso dura 3 s.
    /// Si sueltas el boton antes de tiempo, el sprint termina y empieza el enfriamiento.
    /// </summary>
    private void TickSprint()
    {
        if (sprintTimeLeft > 0f)
        {
            sprintTimeLeft -= Time.deltaTime;

            // Termina el sprint por tiempo agotado o porque el jugador lo solto
            if (sprintTimeLeft <= 0f || (!sprintHeld && sprintTimeLeft < sprintDuration))
            {
                sprintTimeLeft = 0f;
                isRunning = false;
                cooldownLeft = sprintCooldown;
            }
        }
        else if (cooldownLeft > 0f)
        {
            cooldownLeft -= Time.deltaTime;
            if (cooldownLeft < 0f) cooldownLeft = 0f;

            // Si seguia pulsando, no reactiva hasta que este listo
            if (cooldownLeft <= 0f && sprintHeld)
            {
                StartSprint();
            }
        }
        else if (sprintHeld)
        {
            StartSprint();
        }
    }

    private void StartSprint()
    {
        sprintTimeLeft = sprintDuration;
        isRunning = true;
    }

    public void OnSprint(InputAction.CallbackContext context)
    {
        sprintHeld = context.ReadValueAsButton();

        if (sprintHeld)
        {
            // Pulsar con el sprint listo lo activa ya
            if (sprintTimeLeft <= 0f && cooldownLeft <= 0f)
            {
                StartSprint();
            }
        }
        else
        {
            // Soltar antes de tiempo corta el sprint y arranca el enfriamiento
            if (sprintTimeLeft > 0f)
            {
                sprintTimeLeft = 0f;
                isRunning = false;
                cooldownLeft = sprintCooldown;
            }
        }
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && controller.isGrounded)
        {
            verticalVelocity = jumpForce;
            animator.SetTrigger("Jump");
        }
    }

    public void OnDance(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            animator.SetTrigger("Dance");
        }
    }

    public void UpdateAnimations()
    {
        isMoving = moveInput.magnitude > 0.1f;

        animator.SetBool("IsMoving", isMoving);
        animator.SetBool("IsRunning", IsSprinting && isMoving);
        animator.SetBool("Grounded", controller.isGrounded);
        animator.SetFloat("VerticalVelocity", verticalVelocity);
    }

}
