using UnityEngine;

/// <summary>
/// Altura del suelo bajo un punto.
/// 1) Raycast hacia abajo (suelo, rocas, cubos, interior de la mina...).
///    Salta los pescados y al jugador para no "engancharse" a ellos.
/// 2) Si no hay nada debajo, el terreno activo.
/// 3) Si tampoco hay terreno, se devuelve NaN (lo resuelve quien lo llama).
/// </summary>
public static class GroundHeight
{
    public static float At(Vector3 point)
    {
        Vector3 origin = point + Vector3.up * 40f;
        float remaining = 120f;

        for (int i = 0; i < 8; i++)
        {
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, remaining,
                                 ~0, QueryTriggerInteraction.Ignore))
            {
                break;
            }

            origin = hit.point + Vector3.down * 0.02f;
            remaining -= hit.distance;

            // No usar como suelo: el jugador, las Elenas...
            if (hit.collider is CharacterController) continue;

            // Techos y paredes: solo sirven las superficies de apoyo
            if (hit.normal.y < 0.4f) continue;

            return hit.point.y;
        }

        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null && terrain.terrainData != null)
        {
            Vector3 tp = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;

            if (point.x >= tp.x && point.x <= tp.x + size.x &&
                point.z >= tp.z && point.z <= tp.z + size.z)
            {
                return terrain.SampleHeight(point) + tp.y;
            }
        }

        return float.NaN;
    }

    /// <summary>Altura del suelo; si no se conoce, devuelve el valor de reserva.</summary>
    public static float AtOr(Vector3 point, float fallback)
    {
        float h = At(point);
        return float.IsNaN(h) ? fallback : h;
    }
}
