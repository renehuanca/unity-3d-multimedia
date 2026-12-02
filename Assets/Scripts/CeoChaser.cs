using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(CeoTarget))]
public class CeoChaser : MonoBehaviour
{
    [Header("Objetivo (Rene)")]
    public Transform target;
    public float walkSpeed = 1.1f;
    public float rotationSpeed = 6f;
    public float gravity = -20f;

    [Header("Distancia y Colision entre Enemigos")]
    public float stoppingDistance = 0.45f;
    public float attackRange = 0.70f;
    [Tooltip("Diferencia maxima de altura para poder dar el golpe")]
    public float attackHeightTolerance = 1.2f;
    public float enemySeparationRadius = 0.25f;
    public float enemySeparationForce = 1.5f;

    [Header("Dano fuerte al tocar")]
    public int contactDamage = 30;
    public float damageCooldown = 1.2f;

    private CharacterController controller;
    private Animator animator;
    private ChalanHealth targetHealth;
    private Vector3 velocity;
    private float nextDamageTime;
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
            if (found != null) target = found.transform;
        }

        if (target != null)
        {
            targetHealth = target.GetComponent<ChalanHealth>();
            if (targetHealth == null) targetHealth = target.GetComponentInParent<ChalanHealth>();
        }

        // La dificultad escala el dano de Meli (base 30)
        contactDamage = DifficultyManager.DanoEnemigo(contactDamage);

        // Los dos controladores chocan antes de llegar a 0: el rango de ataque
        // tiene que ser como minimo esa distancia, si no nunca golpea.
        minAttackRange = PhysicalContactRange();
    }

    private void Update()
    {
        if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        Vector3 separation = GetSeparationVector();
        Vector3 horizontalMove = separation;
        bool isChasing = false;

        if (target != null && (targetHealth == null || !targetHealth.IsDead))
        {
            Vector3 toTarget = target.position - transform.position;
            float heightDiff = target.position.y - transform.position.y;
            toTarget.y = 0f;
            float flatDistance = toTarget.magnitude;

            if (flatDistance > 0.01f)
            {
                Quaternion lookRot = Quaternion.LookRotation(toTarget.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, rotationSpeed * Time.deltaTime);
            }

            if (flatDistance > stoppingDistance)
            {
                horizontalMove += toTarget.normalized * walkSpeed;
                isChasing = true;
            }

            if (flatDistance <= Mathf.Max(attackRange, minAttackRange) &&
                Mathf.Abs(heightDiff) < attackHeightTolerance && Time.time >= nextDamageTime)
            {
                nextDamageTime = Time.time + damageCooldown;
                if (targetHealth != null)
                {
                    targetHealth.TakeDamage(contactDamage);
                }
            }
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move((horizontalMove + Vector3.up * velocity.y) * Time.deltaTime);

        if (animator != null)
        {
            animator.SetBool("IsMoving", isChasing);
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

        return range + 0.15f;
    }

    private static float Scale(Transform t)
    {
        Vector3 s = t.lossyScale;
        return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
    }

    private Vector3 GetSeparationVector()
    {
        Vector3 repulse = Vector3.zero;
        Collider[] hits = Physics.OverlapSphere(transform.position, enemySeparationRadius);
        foreach (Collider hit in hits)
        {
            if (hit.transform == transform) continue;
            if (hit.GetComponent<ElenaChaser>() != null || hit.GetComponent<CeoChaser>() != null)
            {
                Vector3 away = transform.position - hit.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.0001f)
                {
                    repulse += away.normalized * enemySeparationForce;
                }
            }
        }
        return repulse;
    }
}