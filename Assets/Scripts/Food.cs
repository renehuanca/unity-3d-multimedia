using UnityEngine;

/// <summary>
/// Comida flotante (de momento una esfera que hace de pescado).
/// Sana: cura +20 HP. Venenada: resta 20 HP.
/// Se recoje al tocarla con el CharacterController del jugador.
/// </summary>
public class Food : MonoBehaviour
{
    public enum FoodType { Healthy, Poisoned }

    [Header("Tipo de comida")]
    public FoodType type = FoodType.Healthy;

    [Header("Efecto")]
    public int healthyAmount = 20;
    public int poisonAmount = 20;

    [Header("Movimiento flotante")]
    public float floatAmplitude = 0.15f;
    public float floatSpeed = 1.5f;
    public float rotateSpeed = 60f;

    [Header("Vida util")]
    public float lifeTime = 25f;

    [Header("Recogida")]
    [Tooltip("Distancia horizontal maxima (desde el centro del jugador) para comérselo. " +
             "Evita que se coma el pez en el mismo instante en que aparece delante.")]
    public float pickupRange = 0.28f;

    private Vector3 basePosition;
    private float phase;

    private void Start()
    {
        basePosition = transform.position;
        phase = Random.Range(0f, Mathf.PI * 2f);
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        // Flota y gira para resultar visible
        float offset = Mathf.Sin(Time.time * floatSpeed + phase) * floatAmplitude;
        transform.position = basePosition + Vector3.up * offset;
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    // El pez nace ya tocando al jugador: OnTriggerStay permite comérselo
    // en cuanto se acerca de verdad (OnTriggerEnter no volveria a saltar).
    private void OnTriggerStay(Collider other)
    {
        TryCollect(other);
    }

    private void TryCollect(Collider other)
    {
        // Solo le afecta al jugador (quien lleva ChalanHealth)
        ChalanHealth health = other.GetComponentInParent<ChalanHealth>();
        if (health == null) return;

        // Distancia horizontal: al aparecer esta a 0.30 m y NO se come
        Vector3 delta = transform.position - other.transform.position;
        delta.y = 0f;
        if (delta.sqrMagnitude > pickupRange * pickupRange) return;

        if (type == FoodType.Healthy)
        {
            health.Heal(healthyAmount);
            Debug.Log("Comida sana: +" + healthyAmount + " HP");
        }
        else
        {
            health.TakeDamage(poisonAmount);
            Debug.Log("Comida venenosa: -" + poisonAmount + " HP");
        }

        Destroy(gameObject);
    }
}
