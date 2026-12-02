using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Diagnostico rapido de Nivel1 (alturas, terreno, posiciones).</summary>
public static class Diagnose
{
    [MenuItem("Tools/Diagnostico Nivel1")]
    public static void Run()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            "Assets/Scenes/Nivel1.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

        var terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain != null)
        {
            var td = terrain.terrainData;
            Vector3 tp = terrain.transform.position;
            Debug.Log("[Diag] Terrain pos=" + tp + " size=" + td.size);
        }
        else Debug.Log("[Diag] SIN TERRAIN");

        // --- Jugador ---
        foreach (var h in Object.FindObjectsByType<ChalanHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Debug.Log("[Diag] ChalanHealth en '" + h.name + "' pos=" + h.transform.position +
                      " respawn=" + (h.respawnPoint != null ? h.respawnPoint.name + " " + h.respawnPoint.position : "NULL"));
        }

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name.ToLower().Contains("rene"))
                Debug.Log("[Diag] Objeto '" + t.name + "' pos=" + t.position + " activo=" + t.gameObject.activeInHierarchy);
        }

        var sp = GameObject.Find("SpawnPoint");
        if (sp != null) Log("SpawnPoint", sp.transform.position);

        var boca = Object.FindFirstObjectByType<CaveMouthTrigger>(FindObjectsInactive.Include);
        if (boca != null) Log("BocaCueva", boca.transform.position);

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name.StartsWith("Campamento_")) Log(t.name, t.position);
        }

        // --- Raycast hacia abajo desde alto ---
        foreach (var p in new[] { new Vector3(0, 300, 0), new Vector3(-5, 300, 76), new Vector3(-5, 300, 15) })
        {
            if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 1000f))
                Debug.Log("[Diag] Raycast en xz(" + p.x + "," + p.z + ") golpea '" + hit.collider.name +
                          "' y=" + hit.point.y.ToString("F2"));
            else
                Debug.Log("[Diag] Raycast en xz(" + p.x + "," + p.z + ") NO golpea nada");
        }

        // --- HUD / comida / enemigos / misiones ---
        var canvas = GameObject.Find("HealthBarCanvas");
        if (canvas != null) Debug.Log("[Diag] HealthBarCanvas escala=" + canvas.transform.localScale);

        var ui = Object.FindFirstObjectByType<HealthBarUI>(FindObjectsInactive.Include);
        if (ui != null)
            Debug.Log("[Diag] HealthBarUI health=" + (ui.health != null) +
                      " fill=" + (ui.fillImage != null) +
                      (ui.fillImage != null ? " sprite=" + (ui.fillImage.sprite != null) + " type=" + ui.fillImage.type : ""));

        var fs = Object.FindFirstObjectByType<FoodSpawner>(FindObjectsInactive.Include);
        if (fs != null) Debug.Log("[Diag] FoodSpawner chance=" + fs.healthyChance + " activo=" + fs.gameObject.activeSelf);

        var fss = Object.FindFirstObjectByType<FoodSpawnStaticPoints>(FindObjectsInactive.Include);
        Debug.Log("[Diag] FoodSpawnStaticPoints " + (fss == null ? "no encontrado" : "activo=" + fss.gameObject.activeSelf));

        var es = Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        if (es != null) Debug.Log("[Diag] EnemySpawner prefab=" + (es.enemyPrefab != null) + " prog=" + es.useDifficultyProgressive);

        Debug.Log("[Diag] NoticeHUD=" + (Object.FindFirstObjectByType<NoticeHUD>(FindObjectsInactive.Include) != null) +
                  " SprintHUD=" + (Object.FindFirstObjectByType<SprintHUD>(FindObjectsInactive.Include) != null) +
                  " MenuInicio en build?=" + true);

        var mm = Object.FindFirstObjectByType<MissionManager>(FindObjectsInactive.Include);
        if (mm != null)
            foreach (var o in mm.objectives)
                Debug.Log("[Diag] Mision: " + o.key + " = " + o.description);

        Debug.Log("[Diag] CeoChaser=" + Object.FindObjectsByType<CeoChaser>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length +
                  " Campamentos=" + (GameObject.Find("Campamentos") != null));

        Debug.Log("[Diag] DONE");
    }

    static void Log(string name, Vector3 p)
    {
        float th = 0f;
        var terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain != null) th = terrain.transform.position.y + terrain.SampleHeight(p);
        Debug.Log("[Diag] " + name + " pos=" + p + " terreno=" + th.ToString("F2"));
    }
}
