using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ElenaChaser : MonoBehaviour
{
    [Header("Objetivo (Rene)")]
    public Transform target;
    [Tooltip("Igual que la carrera de Rene: caminar no basta, hay que esprintar")]
    public float chaseSpeed = 6f;
    public float rotationSpeed = 10f;
    public float gravity = -20f;

    [Header("Distancia y Dano")]
    public float stoppingDistance = 0.45f;
    public float attackRange = 0.70f;
    [Tooltip("Diferencia maxima de altura para poder dar el golpe")]
    public float attackHeightTolerance = 1.2f;
    public int contactDamage = 3;
    public float damageCooldown = 1.0f;

    [Header("Empuje y aturdimiento")]
    public float stunDuration = 0.6f;

    [Header("Perder el rastro")]
    [Tooltip("Diferencia de altura para que el jugador se considere sobre un obstaculo")]
    public float loseTrackHeight = 0.6f;
    [Tooltip("Segundos que el perseguidor se queda buscando antes de volver a perseguir")]
    public float searchDuration = 3f;

    private CharacterController controller;
    private Animator animator;
    private ChalanHealth targetHealth;
    private float verticalVelocity;
    private Vector3 pushVelocity;
    private float nextDamageTime;
    private float stunTimer;
    private float searchTimer;
    private float minAttackRange;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        if (target == null)
        {
            ChalanHealth found = FindFirstObjectByType<ChalanHealth>();

            if (found != null)
            {
                target = found.transform;
            }
            else
            {
                Debug.LogError("NO SE ENCONTRÓ AL JUGADOR");
            }
        }

        if (target != null)
        {
            targetHealth = target.GetComponent<ChalanHealth>();
            if (targetHealth == null) targetHealth = target.GetComponentInParent<ChalanHealth>();
        }

        // Los dos controladores chocan antes de llegar a 0: el rango de ataque
        // tiene que ser como minimo esa distancia, si no nunca golpean.
        minAttackRange = PhysicalContactRange();
    }

    private void Update()
    {
        Vector3 horizontalMove = Vector3.zero;

        if (pushVelocity.magnitude > 0.05f)
        {
            horizontalMove = pushVelocity;
            pushVelocity = Vector3.Lerp(pushVelocity, Vector3.zero, 8f * Time.deltaTime);
        }
        else if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
        }
        else if (target != null && (targetHealth == null || !targetHealth.IsDead))
        {
            Vector3 toTarget = target.position - transform.position;
            float heightDiff = Mathf.Abs(target.position.y - transform.position.y);
            toTarget.y = 0f;
            float flatDistance = toTarget.magnitude;

            // El temporizador de busqueda baja SIEMPRE (antes se reiniciaba cada
            // frame con el desnivel y se quedaban congeladas en las cuestas).
            if (searchTimer > 0f) searchTimer -= Time.deltaTime;

            // Solo pierde el rastro si el jugador esta mucho mas alto y lejos
            // (encima de un obstaculo). El desnivel normal no debe pararlas.
            if (heightDiff > loseTrackHeight && flatDistance > 1.5f)
            {
                searchTimer = searchDuration;
            }

            if (searchTimer <= 0f)
            {
                if (flatDistance > 0.01f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(toTarget.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, rotationSpeed * Time.deltaTime);
                }

                if (flatDistance > stoppingDistance)
                {
                    horizontalMove = toTarget.normalized * chaseSpeed;
                }

                float reach = Mathf.Max(attackRange, minAttackRange);

                if (flatDistance <= reach && heightDiff < attackHeightTolerance && Time.time >= nextDamageTime)
                {
                    nextDamageTime = Time.time + damageCooldown;
                    if (targetHealth != null)
                    {
                        targetHealth.TakeDamage(contactDamage);
                    }
                }
            }
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 finalMove = horizontalMove + Vector3.up * verticalVelocity;
        controller.Move(finalMove * Time.deltaTime);

        if (animator != null)
        {
            animator.SetBool("IsMoving", horizontalMove.sqrMagnitude > 0.01f);
        }
    }

    /// <summary>
    /// Distancia minima a la que los dos controladores se tocan
    /// (radio + radio + skin width del mas ancho) + un pequeño margen.
    /// </summary>
    private float PhysicalContactRange()
    {
        float range = 0f;

        if (controller != null)
        {
            range += controller.radius * Scale(controller.transform);
        }

        if (target != null)
        {
            CharacterController other = target.GetComponent<CharacterController>();
            if (other == null) other = target.GetComponentInParent<CharacterController>();

            if (other != null)
            {
                range += other.radius * Scale(other.transform);
                range += Mathf.Max(
                    controller != null ? controller.skinWidth * Scale(controller.transform) : 0f,
                    other.skinWidth * Scale(other.transform));
            }
        }

        return range + 0.10f;
    }

    private static float Scale(Transform t)
    {
        Vector3 s = t.lossyScale;
        return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
    }

    public void GetPushed(Vector3 force)
    {
        pushVelocity = new Vector3(force.x, 0f, force.z);
        stunTimer = stunDuration;
    }
}
