
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Genera perseguidores (duplicados de Elena) alrededor del jugador.
/// - Cantidad configurable desde el Inspector y ajustada por la dificultad.
/// - Aparecen detras o a los lados del jugador, NUNCA justo enfrente
///   (se comprueba con el producto punto de la camara).
/// - Repone al desaparecer alguno para mantener la presion.
/// - Si un enemigo se aleja demasiado del jugador, se elimina y se repone
///   (reciclado: reaparece detras del jugador).
/// - Modo progresivo: va subiendo de la base hasta el tope de la dificultad
///   a medida que el jugador avanza (7 / 14 / 21).
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Prefab del perseguidor (ElenaChaser.prefab)")]
    public GameObject enemyPrefab;

    [Header("Cantidad configurable")]
    public int enemyCount = 4;

    [Header("Progresivo por dificultad")]
    [Tooltip("Si esta activo, la cantidad la manda DifficultyManager " +
             "(base -> tope segun avanza el jugador)")]
    public bool useDifficultyProgressive = true;
    [Tooltip("Distancia recorrida entre subida de cantidad")]
    public float progressiveStepDistance = 12f;

    [Header("Aparicion alrededor del jugador")]
    public float spawnMinDistance = 8f;
    public float spawnMaxDistance = 14f;
    [Tooltip("Nunca dentro de este angulo frontal de la camara (grados)")]
    public float frontalAngle = 70f;
    public float spawnHeight = 0.2f;

    [Header("Distancia de reposicion")]
    [Tooltip("Si Elena supera esta distancia del jugador, vuelve a aparecer")]
    public float maxDistanceFromPlayer = 30f;

    [Header("Reposicion")]
    public float respawnDelay = 3f;

    private readonly List<GameObject> alive = new List<GameObject>();
    private readonly List<CharacterController> controllers = new List<CharacterController>();
    private Transform player;

    /// <summary>Objetivo actual de enemigos en pantalla.</summary>
    public int CurrentTarget
    {
        get
        {
            if (!useDifficultyProgressive) return enemyCount;
            return Mathf.Clamp(
                CurrentProgressive,
                DifficultyManager.ElenasBase(),
                Mathf.Max(DifficultyManager.ElenasBase(), DifficultyManager.ElenasMax()));
        }
    }

    private int CurrentProgressive
    {
        get
        {
            int baseCount = DifficultyManager.ElenasBase();
            int maxCount = DifficultyManager.ElenasMax();
            if (progressiveStepDistance <= 0f || player == null) return baseCount;

            float travelled = distanceTravelled;
            int steps = Mathf.FloorToInt(travelled / progressiveStepDistance);
            return Mathf.Min(baseCount + steps, maxCount);
        }
    }

    private float distanceTravelled;
    private Vector3 lastPlayerPos;
    private bool hasLastPos;

    private void Start()
    {
        ChalanHealth health = FindFirstObjectByType<ChalanHealth>();
        if (health != null) player = health.transform;

        if (player != null)
        {
            lastPlayerPos = player.position;
            hasLastPos = true;
        }

        // Genera la cantidad inicial de enemigos
        for (int i = 0; i < CurrentTarget; i++)
        {
            SpawnOne();
        }
    }

    private void Update()
    {
        TrackDistance();

        int target = CurrentTarget;

        // Comprueba si los enemigos estan demasiado lejos del jugador
        foreach (GameObject enemy in alive)
        {
            if (enemy != null && player != null)
            {
                float distance = Vector3.Distance(
                    enemy.transform.position,
                    player.position
                );

                // Si supera la distancia maxima, elimina al enemigo (reciclado)
                if (distance > maxDistanceFromPlayer)
                {
                    Destroy(enemy);
                }
            }
        }

        // Limpia referencias destruidas y repone hasta llegar al numero deseado
        alive.RemoveAll(e => e == null);
        controllers.RemoveAll(c => c == null);

        if (player != null && alive.Count < target && !IsInvoking(nameof(SpawnOne)))
        {
            // Espera el tiempo configurado antes de generar otro enemigo
            Invoke(nameof(SpawnOne), respawnDelay);
        }
    }

    private void TrackDistance()
    {
        if (player == null) return;

        if (!hasLastPos)
        {
            lastPlayerPos = player.position;
            hasLastPos = true;
            return;
        }

        Vector3 delta = player.position - lastPlayerPos;
        delta.y = 0f;
        distanceTravelled += delta.magnitude;
        lastPlayerPos = player.position;
    }

    private void SpawnOne()
    {
        if (enemyPrefab == null || player == null) return;

        Vector3 position = GetSpawnPosition();
        GameObject enemy = Instantiate(enemyPrefab, position, Quaternion.identity);

        // Las Elenas no se empujan entre si: si no, se bloquean en grupo
        CharacterController cc = enemy.GetComponent<CharacterController>();
        if (cc != null)
        {
            foreach (CharacterController other in controllers)
            {
                if (other != null) Physics.IgnoreCollision(cc, other, true);
            }

            controllers.Add(cc);
        }

        // La dificultad sube el dano de contacto de la Elena
        ElenaChaser chaser = enemy.GetComponent<ElenaChaser>();
        if (chaser != null)
        {
            chaser.target = player;
            chaser.contactDamage = DifficultyManager.DanoEnemigo(chaser.contactDamage);
        }

        alive.Add(enemy);
    }

    // Punto detras o a los lados del jugador, nunca en su cono frontal
    private Vector3 GetSpawnPosition()
    {
        Vector3 toPlayer = player.forward;
        Camera cam = Camera.main;
        if (cam != null)
        {
            toPlayer = cam.transform.forward;
        }
        toPlayer.y = 0f;
        toPlayer.Normalize();

        for (int attempt = 0; attempt < 12; attempt++)
        {
            float angle = Random.Range(0f, 360f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            float distance = Random.Range(spawnMinDistance, spawnMaxDistance);
            Vector3 candidate = player.position + dir * distance;

            // Producto punto: descarta posiciones dentro del cono frontal
            Vector3 flatToCandidate = candidate - player.position;
            flatToCandidate.y = 0f;
            float dot = Vector3.Dot(toPlayer, flatToCandidate.normalized);
            float minDot = Mathf.Cos(frontalAngle * Mathf.Deg2Rad);
            if (dot > minDot) continue; // demasiado frontal: se descarta

            // Pegadas al terreno: antes salian a la altura del jugador y se
            // quedaban flotando (o dentro de la ladera) en las pendientes.
            candidate.y = GroundHeight.AtOr(candidate, player.position.y) + spawnHeight;
            return candidate;
        }

        // Fallback: justo detras del jugador
        Vector3 behind = player.position - toPlayer * spawnMaxDistance;
        behind.y = GroundHeight.AtOr(behind, player.position.y) + spawnHeight;
        return behind;
    }
}
