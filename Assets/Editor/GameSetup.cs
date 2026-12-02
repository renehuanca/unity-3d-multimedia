using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Prepara la escena para la fase de comida y perseguidores.
/// Menu: Tools > Preparar Fase Comida y Enemigos
/// Batch mode: -executeMethod GameSetup.Setup
///
/// Crea:
///  - Canvas uGUI de vida (VIDA RENE) conectado a ChalanHealth.
///  - Prefab de comida (esfera = pescado) + FoodSpawner en escena.
///  - ElenaChaser.prefab (perseguidor duplicable) + EnemySpawner en escena.
///  - Activa el Animator de mel (estaba deshabilitado: no animaba).
///  - Pone la velocidad de Elena a 6 (igual que la carrera de Rene).
/// </summary>
public static class GameSetup
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string PrefabFolder = "Assets/Prefabs";
    const string FoodPrefabPath = PrefabFolder + "/Food.prefab";
    const string EnemyPrefabPath = PrefabFolder + "/ElenaChaser.prefab";

    [MenuItem("Tools/Preparar Fase Comida y Enemigos")]
    public static void Setup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        GameObject rene = GameObject.Find("rene-obj");
        GameObject elena = GameObject.Find("elena");
        GameObject mel = GameObject.Find("mel");

        if (rene == null || elena == null || mel == null)
        {
            Debug.LogError("[GameSetup] No se encontraron rene-obj, elena o mel.");
            return;
        }

        EnsureFolder(PrefabFolder, "Assets");

        // 1. Barra de vida uGUI
        CreateHealthBar(rene);

        // 2. Animator de mel (estaba desactivado -> no animaba)
        EnableAnimator(mel);
        EnableAnimator(elena);

        // 3. Velocidad de Elena = carrera de Rene
        foreach (var ec in elena.GetComponents<ElenaChaser>())
        {
            ec.chaseSpeed = 6f;
            ec.loseTrackHeight = 0.6f;
            ec.searchDuration = 3f;
            EditorUtility.SetDirty(ec);
        }

        // 4. Prefab de comida + spawner
        GameObject foodPrefab = CreateFoodPrefab();
        CreateFoodSpawner(foodPrefab);

        // 5. Prefab de perseguidor + spawner
        GameObject enemyPrefab = CreateEnemyPrefab(elena);
        CreateEnemySpawner(enemyPrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Fase de comida y enemigos preparada.");
    }

    // ------------------------------------------------------------------
    // Barra de vida uGUI
    // ------------------------------------------------------------------

    static void CreateHealthBar(GameObject rene)
    {
        if (GameObject.Find("HealthBarCanvas") != null)
        {
            Debug.Log("[GameSetup] El canvas de vida ya existe.");
            return;
        }

        var canvasGO = new GameObject("HealthBarCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        // Importante: un Canvas creado desde script puede quedar con escala 0
        canvasGO.transform.localScale = Vector3.one;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGO.AddComponent<GraphicRaycaster>();

        // Fondo
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgRect = (RectTransform)bg.transform;
        bgRect.anchorMin = new Vector2(0f, 1f);
        bgRect.anchorMax = new Vector2(0f, 1f);
        bgRect.pivot = new Vector2(0f, 1f);
        bgRect.anchoredPosition = new Vector2(20f, -20f);
        bgRect.sizeDelta = new Vector2(320f, 36f);
        bg.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        // Relleno de vida
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        var fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);
        var fillImage = fill.GetComponent<Image>();
        fillImage.color = new Color(0.20f, 0.75f, 0.25f);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillAmount = 1f;

        // Texto
        var textGO = new GameObject("ValueText", typeof(RectTransform), typeof(Text));
        textGO.transform.SetParent(bg.transform, false);
        var textRect = (RectTransform)textGO.transform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = textGO.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 18;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = "VIDA RENE: 100 / 100";

        // Controlador
        var ui = canvasGO.AddComponent<HealthBarUI>();
        ui.health = rene.GetComponent<ChalanHealth>();
        ui.fillImage = fillImage;
        ui.valueText = text;

        Debug.Log("[GameSetup] Canvas de vida (VIDA RENE) creado.");
    }

    // ------------------------------------------------------------------
    // Animators
    // ------------------------------------------------------------------

    static void EnableAnimator(GameObject root)
    {
        foreach (var anim in root.GetComponentsInChildren<Animator>(true))
        {
            if (!anim.enabled)
            {
                anim.enabled = true;
                EditorUtility.SetDirty(anim);
                Debug.Log("[GameSetup] Animator activado en " + anim.gameObject.name + " (estaba deshabilitado).");
            }
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            EditorUtility.SetDirty(anim);
        }
    }

    // ------------------------------------------------------------------
    // Prefab de comida
    // ------------------------------------------------------------------

    static GameObject CreateFoodPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(FoodPrefabPath);
        if (existing != null)
        {
            Debug.Log("[GameSetup] Reutilizando " + FoodPrefabPath);
            return existing;
        }

        var food = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        food.name = "Food";
        food.transform.localScale = Vector3.one * 0.5f;

        // Trigger para recogerla al tocarla
        var collider = food.GetComponent<SphereCollider>();
        collider.isTrigger = true;

        food.AddComponent<Food>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(food, FoodPrefabPath);
        Object.DestroyImmediate(food);
        Debug.Log("[GameSetup] Creado " + FoodPrefabPath + " (esfera = pescado).");
        return prefab;
    }

    static void CreateFoodSpawner(GameObject foodPrefab)
    {
        if (GameObject.Find("FoodSpawner") != null)
        {
            Debug.Log("[GameSetup] FoodSpawner ya existe.");
            return;
        }

        var go = new GameObject("FoodSpawner");
        var spawner = go.AddComponent<FoodSpawner>();
        spawner.foodPrefab = foodPrefab;
        spawner.spawnDistance = 0.30f;      // delante del jugador
        spawner.despawnDistance = 0.10f;    // se recicla si te alejas
        spawner.floatHeight = 0.50f;
        spawner.maxFood = 1;
        spawner.healthyChance = 0.5f;
        EditorUtility.SetDirty(spawner);
        Debug.Log("[GameSetup] FoodSpawner creado (pescado delante del jugador, 50% sanas).");
    }

    // ------------------------------------------------------------------
    // Prefab de perseguidor
    // ------------------------------------------------------------------

    static GameObject CreateEnemyPrefab(GameObject elena)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (existing != null)
        {
            Debug.Log("[GameSetup] Reutilizando " + EnemyPrefabPath);
            return existing;
        }

        // Clon visual de elena (malla, materiales y Animator)
        var enemy = Object.Instantiate(elena);
        enemy.name = "ElenaChaser";

        // Limpieza: solo debe llevar CharacterController + ElenaChaser + Animator
        foreach (var comp in enemy.GetComponents<Component>())
        {
            if (comp is Transform || comp is CharacterController ||
                comp is ElenaChaser || comp is Animator) continue;

            if (comp is Renderer) continue; // renderers hijos se quedan

            Object.DestroyImmediate(comp);
        }
        foreach (var ec in enemy.GetComponents<ElenaChaser>())
        {
            Object.DestroyImmediate(ec);
        }

        var chaser = enemy.AddComponent<ElenaChaser>();
        chaser.chaseSpeed = 6f;
        chaser.loseTrackHeight = 0.6f;
        chaser.searchDuration = 3f;
        chaser.contactDamage = 3;

        var cc = enemy.GetComponent<CharacterController>();
        if (cc == null) cc = enemy.AddComponent<CharacterController>();

        var anim = enemy.GetComponent<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(enemy, EnemyPrefabPath);
        Object.DestroyImmediate(enemy);
        Debug.Log("[GameSetup] Creado " + EnemyPrefabPath);
        return prefab;
    }

    static void CreateEnemySpawner(GameObject enemyPrefab)
    {
        if (GameObject.Find("EnemySpawner") != null)
        {
            Debug.Log("[GameSetup] EnemySpawner ya existe.");
            return;
        }

        var go = new GameObject("EnemySpawner");
        var spawner = go.AddComponent<EnemySpawner>();
        spawner.enemyPrefab = enemyPrefab;
        spawner.enemyCount = 4;
        spawner.spawnMinDistance = 8f;
        spawner.spawnMaxDistance = 14f;
        spawner.frontalAngle = 70f;
        EditorUtility.SetDirty(spawner);
        Debug.Log("[GameSetup] EnemySpawner creado (4 perseguidores por defecto, ajustable en el Inspector).");
    }

    static void EnsureFolder(string folder, string parent)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder(parent, folder.Replace("Assets/", ""));
        }
    }
}
