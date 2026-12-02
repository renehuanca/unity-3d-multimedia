using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lluvia de rocas durante el derrumbe. Va en el objeto "CollapseEffects"
/// (el que CollapseSequence activa al volar el segundo pilar).
/// Busca el techo del tunel con un raycast hacia arriba, asi las rocas
/// siempre caen DENTRO del tunel, cerca de Rene.
/// Si no asignas prefab, crea cubos grises como rocas.
/// </summary>
public class FallingRocks : MonoBehaviour
{
    [Header("Roca (opcional)")]
    public GameObject rockPrefab;

    [Header("Cantidad y ritmo")]
    public float spawnInterval = 0.35f;
    public int maxRocks = 25;
    public float rockLifetime = 6f;

    [Header("Zona alrededor de Rene")]
    public float radius = 7f;
    public Vector2 sizeRange = new Vector2(0.25f, 0.7f);
    public float maxCeilingHeight = 12f;

    [Header("Dano opcional")]
    public int hitDamage = 5;

    [Header("Sonido")]
    public AudioSource rumble;

    private Transform player;
    private float timer;
    private readonly List<GameObject> rocks = new List<GameObject>();

    private void OnEnable()
    {
        ChalanHealth h = FindFirstObjectByType<ChalanHealth>();
        if (h != null) player = h.transform;
        timer = 0f;
        if (rumble != null) rumble.Play();
    }

    private void OnDisable()
    {
        if (rumble != null) rumble.Stop();
    }

    private void Update()
    {
        if (player == null) return;

        rocks.RemoveAll(r => r == null);

        timer -= Time.deltaTime;
        if (timer > 0f || rocks.Count >= maxRocks) return;

        timer = spawnInterval;
        SpawnRock();
    }

    private void SpawnRock()
    {
        Vector2 offset = Random.insideUnitCircle * radius;
        Vector3 origin = player.position + new Vector3(offset.x, 1f, offset.y);

        // Busca el techo; si no hay, esa posicion esta al aire libre y se descarta
        if (!Physics.Raycast(origin, Vector3.up, out RaycastHit hit, maxCeilingHeight)) return;

        Vector3 spawnPos = hit.point + Vector3.down * 0.3f;
        float size = Random.Range(sizeRange.x, sizeRange.y);

        GameObject rock;
        if (rockPrefab != null)
        {
            rock = Instantiate(rockPrefab, spawnPos, Random.rotation);
            rock.transform.localScale = Vector3.one * size;
        }
        else
        {
            rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.transform.position = spawnPos;
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = new Vector3(size, size * 0.8f, size * 1.1f);

            Renderer r = rock.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.30f, 0.27f, 0.25f);
        }

        if (rock.GetComponent<Rigidbody>() == null) rock.AddComponent<Rigidbody>();

        RockHit hitScript = rock.AddComponent<RockHit>();
        hitScript.player = player.GetComponent<ChalanHealth>();
        hitScript.damage = hitDamage;
        hitScript.hitRadius = size + 0.5f;

        rocks.Add(rock);
        Destroy(rock, rockLifetime);
    }
}

/// <summary>
/// Se agrega solo a cada roca. Hace dano una vez si cae encima de Rene.
/// </summary>
public class RockHit : MonoBehaviour
{
    public ChalanHealth player;
    public int damage = 5;
    public float hitRadius = 0.8f;

    private Rigidbody rb;
    private bool used;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (used || player == null || damage <= 0) return;

        // Solo hace dano mientras cae rapido
        if (rb != null && rb.linearVelocity.y > -2f) return;

        Vector3 center = player.transform.position + Vector3.up * 1f;
        if (Vector3.Distance(transform.position, center) <= hitRadius)
        {
            used = true;
            player.TakeDamage(damage);
        }
    }
}
