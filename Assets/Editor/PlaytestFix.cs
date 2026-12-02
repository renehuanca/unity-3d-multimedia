using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Arreglos del playtest, aplicados desde Unity para que no se pierdan:
///  1. Pescados: aparecen delante del jugador (0.30 m) y se reciclan.
///  2. Elenas: parámetros de ataque que sí llegan a golpear.
///  3. Nivel 2: ExitZone sin recarga (FIN del juego).
/// Uso: Tools > Playtest - Arreglos   o   -executeMethod PlaytestFix.Run
/// </summary>
public static class PlaytestFix
{
    const string Nivel1 = "Assets/Scenes/Nivel1.unity";
    const string Nivel2 = "Assets/Scenes/Nivel2.unity";
    const string ElenaPrefab = "Assets/Prefabs/ElenaChaser.prefab";
    const string RenePrefab = "Assets/Prefabs/rene-obj.prefab";

    [MenuItem("Tools/Playtest - Arreglos")]
    public static void Run()
    {
        FixFood(Nivel1, "Nivel1");
        FixFood(Nivel2, "Nivel2");
        FixExitZone(Nivel2);
        FixPrefabs();

        AssetDatabase.SaveAssets();
        Debug.Log("[PlaytestFix] Arreglos aplicados y guardados.");
    }

    // ------------------------------------------------------------------
    // 1. PECES
    // ------------------------------------------------------------------
    static void FixFood(string path, string label)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool dirty = false;

        foreach (FoodSpawner fs in Object.FindObjectsByType<FoodSpawner>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            fs.spawnDistance = 0.30f;    // delante del jugador
            fs.despawnDistance = 0.10f;  // se recicla si te alejas
            fs.floatHeight = 0.50f;
            fs.maxFood = 1;
            fs.healthyChance = 0.5f;     // mitad sana / mitad venenosa
            fs.respawnDelay = 1.5f;
            EditorUtility.SetDirty(fs);
            dirty = true;
            Debug.Log("[PlaytestFix] " + label + ": FoodSpawner listo (0.30/0.10, 50%).");
        }

        foreach (Food f in Object.FindObjectsByType<Food>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            f.pickupRange = 0.28f;
            EditorUtility.SetDirty(f);
            dirty = true;
        }

        if (dirty) EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------
    // 3. FINAL DEL JUEGO
    // ------------------------------------------------------------------
    static void FixExitZone(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool dirty = false;

        foreach (ExitZone ez in Object.FindObjectsByType<ExitZone>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // Sin siguiente escena: no hay recarga, se queda la victoria
            ez.nextSceneName = "";
            ez.isFinal = true;
            ez.transitionDelay = 2.5f;
            EditorUtility.SetDirty(ez);
            dirty = true;
            Debug.Log("[PlaytestFix] Nivel2: ExitZone en modo FINAL (sin recarga).");
        }

        if (dirty) EditorSceneManager.SaveScene(scene);
    }

    // ------------------------------------------------------------------
    // 2. ELENAS (prefabs)
    // ------------------------------------------------------------------
    static void FixPrefabs()
    {
        // Elena: que el rango de ataque llegue de verdad
        GameObject elena = AssetDatabase.LoadAssetAtPath<GameObject>(ElenaPrefab);
        if (elena == null)
        {
            Debug.LogError("[PlaytestFix] Falta " + ElenaPrefab);
        }
        else
        {
            foreach (ElenaChaser ec in elena.GetComponents<ElenaChaser>())
            {
                SerializedObject so = new SerializedObject(ec);
                SetFloat(so, "stoppingDistance", 0.45f);
                SetFloat(so, "attackRange", 0.70f);
                SetFloat(so, "attackHeightTolerance", 1.2f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ec);
            }
            EditorUtility.SetDirty(elena);
            Debug.Log("[PlaytestFix] ElenaChaser.prefab: ataque 0.70 / altura 1.2");
        }

        // Rene: skin width del CharacterController (0.08 en local = 0.4 m de
        // mundo: flotaba y nunca dejaba llegar a las Elenas)
        GameObject rene = AssetDatabase.LoadAssetAtPath<GameObject>(RenePrefab);
        if (rene == null)
        {
            Debug.LogError("[PlaytestFix] Falta " + RenePrefab);
        }
        else
        {
            CharacterController cc = rene.GetComponent<CharacterController>();
            if (cc != null)
            {
                SerializedObject so = new SerializedObject(cc);
                SetFloat(so, "m_SkinWidth", 0.01f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cc);
            }
            EditorUtility.SetDirty(rene);
            Debug.Log("[PlaytestFix] rene-obj.prefab: skinWidth=0.01");
        }
    }

    static void SetFloat(SerializedObject so, string property, float value)
    {
        SerializedProperty p = so.FindProperty(property);
        if (p == null)
        {
            Debug.LogWarning("[PlaytestFix] Propiedad no encontrada: " + property);
            return;
        }
        p.floatValue = value;
    }
}
