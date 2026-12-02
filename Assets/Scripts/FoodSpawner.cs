using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Genera comida flotante (pescados) DELANTE del jugador.
/// - Aparece a spawnDistance (0.30 m) por delante, en el cono frontal.
/// - Si el jugador se aleja mas de despawnDistance (0.10 m) del punto donde
///   nacio el pez, el pez desaparece y reaparece delante (reciclado).
/// - Mitad sana (+20 HP) / mitad venenada (-20 HP).
/// Lleva su PROPIA lista, asi no se mezcla con FoodSpawnStaticPoints.
/// </summary>
public class FoodSpawner : MonoBehaviour
{
    [Header("Prefab de comida")]
    public GameObject foodPrefab;

    [Header("Distancias (metros)")]
    [Tooltip("Distancia a la que nace el pez por delante del jugador")]
    public float spawnDistance = 0.30f;
    [Tooltip("Si el jugador se aleja mas que esto del punto donde nacio el pez, el pez desaparece")]
    public float despawnDistance = 0.10f;
    [Tooltip("Altura sobre el suelo donde flota el pez")]
    public float floatHeight = 0.50f;

    [Header("Cantidad y probabilidad")]
    [Tooltip("Peces vivos a la vez (con 0.30 m de radio solo cabe uno delante)")]
    public int maxFood = 1;
    [Range(0f, 1f)] public float healthyChance = 0.5f;
    public float respawnDelay = 1.5f;

    private class Item
    {
        public GameObject go;
        public Vector3 origin;   // posicion del jugador al nacer el pez
    }

    private readonly List<Item> alive = new List<Item>();
    private Transform player;
    private float nextCheckTime;

    private void Start()
    {
        FindPlayer();

        for (int i = 0; i < maxFood; i++) SpawnOne();

        nextCheckTime = Time.time + respawnDelay;
    }

    private void Update()
    {
        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }

        // Peces que quedan detras del jugador: desaparecen y se reciclan delante
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            Item it = alive[i];

            if (it.go == null)
            {
                alive.RemoveAt(i);
                continue;
            }

            if (Vector3.Distance(player.position, it.origin) > despawnDistance)
            {
                Destroy(it.go);
                alive.RemoveAt(i);
            }
        }

        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + respawnDelay;

        if (alive.Count < maxFood) SpawnOne();
    }

    private void FindPlayer()
    {
        if (player != null) return;

        ChalanHealth health = FindFirstObjectByType<ChalanHealth>();
        if (health != null) player = health.transform;
    }

    private void SpawnOne()
    {
        if (foodPrefab == null || player == null) return;

        Vector3 position = SpawnPosition();

        GameObject food = Instantiate(foodPrefab, position, Quaternion.identity);

        // Ancla = donde estaba el jugador al nacer el pez: si se aleja mas de
        // despawnDistance de ese punto, el pez desaparece y reaparece delante.
        alive.Add(new Item { go = food, origin = player.position });

        Food comp = food.GetComponent<Food>();
        bool poisoned = Random.value > healthyChance;

        if (comp != null)
        {
            comp.type = poisoned ? Food.FoodType.Poisoned : Food.FoodType.Healthy;
        }

        // Verde = sana, morada = venenada
        Renderer foodRenderer = food.GetComponent<Renderer>();
        if (foodRenderer != null)
        {
            foodRenderer.material.color = poisoned
                ? new Color(0.55f, 0.15f, 0.75f)
                : new Color(0.20f, 0.80f, 0.25f);
        }
    }

    /// <summary>Punto delante del jugador, pegado al suelo.</summary>
    private Vector3 SpawnPosition()
    {
        Camera cam = Camera.main;

        Vector3 forward = cam != null ? cam.transform.forward : player.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = player.forward;
        forward.Normalize();

        // Ligero desvio lateral para que no salga siempre en el mismo punto
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 flat = player.position
                     + forward * spawnDistance
                     + right * Random.Range(-0.10f, 0.10f);

        float ground = GroundHeight.AtOr(flat, player.position.y);
        flat.y = ground + floatHeight;

        return flat;
    }
}
