
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Genera comida flotante (esferas que hacen de pescado) en puntos
/// especificos del tunel.
/// 50% sana (+20 HP) / 50% venenada (-20 HP).
/// Repone la comida al recogerla o caducar para mantener el juego vivo.
/// </summary>
public class FoodSpawnStaticPoints : MonoBehaviour
{
    [Header("Prefab de comida (esfera)")]
    public GameObject foodPrefab;

    [Header("Puntos de aparicion dentro del tunel")]
    public Transform[] spawnPoints;

    [Header("Cantidad y probabilidad")]
    public int maxFood = 6;
    [Range(0f, 1f)] public float healthyChance = 0.5f;
    public float respawnDelay = 4f;

    private readonly List<GameObject> alive = new List<GameObject>();
    private float nextCheckTime;

    private void Start()
    {
        // Genera la comida inicial
        for (int i = 0; i < maxFood; i++)
        {
            SpawnOne();
        }

        nextCheckTime = Time.time + respawnDelay;
    }

    private void Update()
    {
        if (Time.time < nextCheckTime) return;
        nextCheckTime = Time.time + respawnDelay;

        // Limpia referencias destruidas y cuenta la comida viva
        alive.RemoveAll(food => food == null);

        // Repone la comida que falte
        for (int i = alive.Count; i < maxFood; i++)
        {
            SpawnOne();
        }
    }

    private void SpawnOne()
    {
        if (foodPrefab == null || spawnPoints == null ||
            spawnPoints.Length == 0) return;

        // Selecciona un punto aleatorio que no este ocupado
        List<Transform> availablePoints = new List<Transform>();

        foreach (Transform point in spawnPoints)
        {
            if (point == null) continue;

            bool occupied = false;

            foreach (GameObject food in alive)
            {
                if (food != null &&
                    Vector3.Distance(food.transform.position, point.position) < 0.5f)
                {
                    occupied = true;
                    break;
                }
            }

            if (!occupied)
                availablePoints.Add(point);
        }

        if (availablePoints.Count == 0) return;

        Transform selectedPoint = availablePoints[
            Random.Range(0, availablePoints.Count)
        ];

        GameObject foodObject = Instantiate(
            foodPrefab,
            selectedPoint.position,
            selectedPoint.rotation
        );

        alive.Add(foodObject);

        Food comp = foodObject.GetComponent<Food>();
        bool poisoned = Random.value > healthyChance;

        if (comp != null)
        {
            comp.type = poisoned
                ? Food.FoodType.Poisoned
                : Food.FoodType.Healthy;
        }

        // Colorear: verde = sana, morada = venenada
        Renderer foodRenderer = foodObject.GetComponent<Renderer>();

        if (foodRenderer != null)
        {
            foodRenderer.material.color = poisoned
                ? new Color(0.55f, 0.15f, 0.75f)
                : new Color(0.20f, 0.80f, 0.25f);
        }
    }
}
