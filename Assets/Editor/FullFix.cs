using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arreglo global de Nivel1 / Nivel2 / SampleScene.
/// Menu: Tools > Arreglar Todo (Niveles)
/// Batch: -executeMethod FullFix.Run
///
/// Fase 1 (bugs criticos):
///  1. HealthBarCanvas con escala (0,0,0) -> (1,1,1)
///  2. Imagen de relleno Filled sin sprite -> sprite blanco + Filled horizontal
///  3. Nivel2: CeoChaser duplicado "mel (2)" eliminado
///  4. Nivel1: Meli eliminado + EnemySpawner con ElenaChaser (Elenas 7/14/21)
///  5. Un solo spawner de comida (FoodSpawnStaticPoints desactivado) y 50/50
///  6. respawnPoint de ChalanHealth asignado al SpawnPoint de la escena
///  7. SampleScene: NextLevelTrigger -> Nivel2
///  8. Mision "Busca la cueva" + BocaCueva en Nivel1
///  9. HUD unificado: avisos centrales + indicador de sprint
/// 10. Campamentos solidos que marcan el camino al campamento -> cueva
/// </summary>
public static class FullFix
{
    const string Nivel1Path = "Assets/Scenes/Nivel1.unity";
    const string Nivel2Path = "Assets/Scenes/Nivel2.unity";
    const string SamplePath = "Assets/Scenes/SampleScene.unity";
    const string EnemyPrefabPath = "Assets/Prefabs/ElenaChaser.prefab";

    /// <summary>
    /// Al pulsar Play en el editor se entra siempre por el menu principal
    /// (y desde ahi al Nivel 1).
    /// </summary>
    [InitializeOnLoadMethod]
    static void StartFromMenu()
    {
        var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MenuInicio.unity");
        if (menu != null) EditorSceneManager.playModeStartScene = menu;
    }

    /// <summary>Activa/desactiva que Play arranque en el menu principal.</summary>
    [MenuItem("Tools/Empezar Play desde el Menu")]
    static void ToggleStartFromMenu()
    {
        if (EditorSceneManager.playModeStartScene != null)
        {
            EditorSceneManager.playModeStartScene = null;
            Debug.Log("[FullFix] Play: se abrira la escena que tengas abierta.");
        }
        else
        {
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MenuInicio.unity");
            EditorSceneManager.playModeStartScene = menu;
            Debug.Log("[FullFix] Play: siempre arrancara en MenuInicio.");
        }
    }

    [MenuItem("Tools/Arreglar Todo (Niveles)")]
    public static void Run()
    {
        FixNivel1();
        FixNivel2();
        FixSampleScene();
        CleanupAssets();
        AssetDatabase.SaveAssets();
        Debug.Log("[FullFix] TODO ARREGLADO.");
    }

    // =================================================================
    // NIVEL 1
    // =================================================================
    static void FixNivel1()
    {
        var scene = EditorSceneManager.OpenScene(Nivel1Path, OpenSceneMode.Single);
        Debug.Log("[FullFix] === Nivel1 ===");

        FixHudCanvas();
        FixFillImage();

        // --- Jugador: Nivel1 no tenia a Rene ---
        EnsurePlayer();
        FixCinemachineTarget();

        // --- 4. En Nivel 1 NO hay Meli: fuera los CeoChaser ---
        foreach (var ceo in Object.FindObjectsByType<CeoChaser>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            Debug.Log("[FullFix] Nivel1: eliminando " + ceo.gameObject.name + " (Meli no va en el Nivel 1).");
            DestroyEnemyObject(ceo.gameObject);
        }
        foreach (var tgt in Object.FindObjectsByType<CeoTarget>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            DestroyEnemyObject(tgt.gameObject);
        }

        // --- 4b. EnemySpawner con Elenas (progresivo por dificultad) ---
        EnsureEnemySpawner();

        // --- 5. Un solo spawner de comida ---
        DisableStaticFood();
        SetFoodChance();

        // --- 6. respawnPoint ---
        FixRespawnPoints();

        // --- 8. Mision "Busca la cueva" + BocaCueva ---
        EnsureCaveMissionOnly();
        EnsureCaveMouthTrigger();

        // --- 9. HUD unificado ---
        EnsureHudExtras();

        // --- 10. Campamentos solidos que marcan el camino ---
        BuildCamps();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[FullFix] Nivel1 guardado.");
    }

    // =================================================================
    // NIVEL 2
    // =================================================================
    static void FixNivel2()
    {
        var scene = EditorSceneManager.OpenScene(Nivel2Path, OpenSceneMode.Single);
        Debug.Log("[FullFix] === Nivel2 ===");

        FixHudCanvas();
        FixFillImage();

        // --- Jugador (por si acaso) ---
        EnsurePlayer();
        FixCinemachineTarget();

        // --- 3. Solo UNA Meli ---
        var ceos = Object.FindObjectsByType<CeoChaser>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                   .OrderBy(c => c.gameObject.name == "mel" ? 0 : 1)
                   .ToList();

        for (int i = 1; i < ceos.Count; i++)
        {
            Debug.Log("[FullFix] Nivel2: eliminando Meli duplicada " + ceos[i].gameObject.name);
            DestroyEnemyObject(ceos[i].gameObject);
        }

        // Meli principal: lenta, dano 30, inmune a F (CeoTarget), animando
        var mel = Object.FindFirstObjectByType<CeoChaser>(FindObjectsInactive.Exclude);
        if (mel != null)
        {
            mel.enabled = true;
            mel.walkSpeed = 1.1f;
            mel.contactDamage = 30;
            EditorUtility.SetDirty(mel);

            if (mel.GetComponent<CeoTarget>() == null)
                mel.gameObject.AddComponent<CeoTarget>();

            foreach (var anim in mel.GetComponentsInChildren<Animator>(true))
            {
                anim.enabled = true;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                EditorUtility.SetDirty(anim);
            }
            Debug.Log("[FullFix] Nivel2: Meli principal configurada (lenta, 30 dano, inmune a F, animando).");
        }

        // --- 5. Un solo spawner de comida ---
        DisableStaticFood();
        SetFoodChance();

        // --- 6. respawnPoint ---
        FixRespawnPoints();

        // --- 9. HUD unificado ---
        EnsureHudExtras();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[FullFix] Nivel2 guardado.");
    }

    // =================================================================
    // SAMPLE SCENE
    // =================================================================
    static void FixSampleScene()
    {
        EditorSceneManager.OpenScene(SamplePath, OpenSceneMode.Single);
        Debug.Log("[FullFix] === SampleScene ===");

        foreach (var t in Object.FindObjectsByType<NextLevelTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.nextLevelName != "Nivel2")
            {
                Debug.Log("[FullFix] SampleScene: NextLevelTrigger " + t.nextLevelName + " -> Nivel2");
                t.nextLevelName = "Nivel2";
                EditorUtility.SetDirty(t);
            }
        }

        FixRespawnPoints();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    // =================================================================
    // HUD
    // =================================================================

    /// <summary>El canvas del HUD estaba con escala (0,0,0): no se veia nada.</summary>
    static void FixHudCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.name != "HealthBarCanvas") continue;

            RectTransform rt = c.transform as RectTransform;
            if (rt == null) continue;

            if (rt.localScale != Vector3.one)
            {
                Debug.Log("[FullFix] " + c.name + ": escala " + rt.localScale + " -> (1,1,1)");
                rt.localScale = Vector3.one;
            }
            EditorUtility.SetDirty(rt);
        }
    }

    /// <summary>Imagen Filled sin sprite: el relleno no se dibujaba.</summary>
    static void FixFillImage()
    {
        Sprite white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (white == null) white = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        foreach (var img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (img.type != Image.Type.Filled) continue;

            bool changed = false;

            if (img.sprite == null && white != null)
            {
                img.sprite = white;
                changed = true;
            }
            if (img.fillMethod != Image.FillMethod.Horizontal)
            {
                img.fillMethod = Image.FillMethod.Horizontal;
                changed = true;
            }
            if (img.fillAmount <= 0f)
            {
                img.fillAmount = 1f;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(img);
                Debug.Log("[FullFix] Imagen Filled arreglada en " + img.gameObject.name);
            }
        }
    }

    /// <summary>
    /// Anade al canvas del HUD: texto central de avisos (NoticeHUD) e
    /// indicador de sprint (SprintHUD), con el mismo estilo que el resto.
    /// </summary>
    static void EnsureHudExtras()
    {
        var canvas = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .FirstOrDefault(c => c.name == "HealthBarCanvas");
        if (canvas == null)
        {
            Debug.LogWarning("[FullFix] No hay HealthBarCanvas para el HUD.");
            return;
        }

        // --- Avisos centrales ---
        if (canvas.GetComponentInChildren<NoticeHUD>(true) == null)
        {
            var go = new GameObject("NoticeText", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.62f);
            rt.anchorMax = new Vector2(0.5f, 0.62f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1400f, 140f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = 54f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.color = new Color(1f, 0.92f, 0.35f);
            tmp.richText = true;
            tmp.raycastTarget = false;

            var notice = go.AddComponent<NoticeHUD>();
            notice.noticeText = tmp;
            EditorUtility.SetDirty(notice);
            Debug.Log("[FullFix] NoticeHUD anadido al HUD.");
        }

        // --- Sprint ---
        if (canvas.GetComponentInChildren<SprintHUD>(true) == null)
        {
            var go = new GameObject("SprintText", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(24f, 22f);
            rt.sizeDelta = new Vector2(460f, 44f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = "SPRINT LISTO  (Shift)";
            tmp.fontSize = 26f;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = new Color(0.35f, 1f, 0.55f);
            tmp.raycastTarget = false;

            var sprint = go.AddComponent<SprintHUD>();
            sprint.sprintText = tmp;
            EditorUtility.SetDirty(sprint);
            Debug.Log("[FullFix] SprintHUD anadido al HUD.");
        }
    }

    // =================================================================
    // ENEMIGOS
    // =================================================================

    /// <summary>
    /// Borra un enemigo aunque venga de un prefab (desempaqueta antes de
    /// borrar para no dejar la instancia medio rota).
    /// </summary>
    static void DestroyEnemyObject(GameObject go)
    {
        if (go == null) return;

        if (PrefabUtility.IsPartOfPrefabInstance(go))
        {
            var root = PrefabUtility.GetNearestPrefabInstanceRoot(go);
            if (root != null) go = root;
        }

        Object.DestroyImmediate(go);
    }

    static void EnsureEnemySpawner()
    {
        var spawner = Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        if (spawner == null)
        {
            var go = new GameObject("EnemySpawner");
            spawner = go.AddComponent<EnemySpawner>();
            Debug.Log("[FullFix] Nivel1: EnemySpawner creado.");
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (prefab != null) spawner.enemyPrefab = prefab;

        spawner.useDifficultyProgressive = true;   // 7 / 14 / 21 segun dificultad y avance
        spawner.enemyCount = 7;
        spawner.progressiveStepDistance = 12f;
        spawner.spawnMinDistance = 8f;
        spawner.spawnMaxDistance = 14f;
        spawner.frontalAngle = 70f;
        spawner.maxDistanceFromPlayer = 30f;
        spawner.respawnDelay = 3f;
        spawner.enabled = true;

        EditorUtility.SetDirty(spawner);
        Debug.Log("[FullFix] Nivel1: EnemySpawner con Elenas progresivas 7/14/21.");
    }

    // =================================================================
    // COMIDA
    // =================================================================

    static void DisableStaticFood()
    {
        foreach (var f in Object.FindObjectsByType<FoodSpawnStaticPoints>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Debug.Log("[FullFix] " + f.gameObject.name + " desactivado (spawner unico = FoodSpawner).");
            f.gameObject.SetActive(false);
        }
    }

    static void SetFoodChance()
    {
        foreach (var f in Object.FindObjectsByType<FoodSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            f.healthyChance = 0.5f;   // mitad sana (+20) / mitad venenosa (-20)
            EditorUtility.SetDirty(f);
            Debug.Log("[FullFix] " + f.name + ": 50% sana / 50% venenosa.");
        }
        foreach (var f in Object.FindObjectsByType<FoodSpawnStaticPoints>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            f.healthyChance = 0.5f;
            EditorUtility.SetDirty(f);
        }
    }

    // =================================================================
    // JUGADOR
    // =================================================================

    static void FixRespawnPoints()
    {
        Transform spawn = null;
        var sp = GameObject.Find("SpawnPoint");
        if (sp != null) spawn = sp.transform;

        foreach (var h in Object.FindObjectsByType<ChalanHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (h.respawnPoint == null && spawn != null)
            {
                h.respawnPoint = spawn;
                EditorUtility.SetDirty(h);
                Debug.Log("[FullFix] " + h.name + ": respawnPoint -> SpawnPoint.");
            }
        }
    }

    // =================================================================
    // MISION "BUSCA LA CUEVA"
    // =================================================================

    /// <summary>
    /// En el Nivel 1 solo se juega "Busca la cueva": las demas misiones
    /// (cajas, quemar, pilares) son contenido del Nivel 2 y aqui no se
    /// pueden completar, asi que se quitan del HUD.
    /// </summary>
    static void EnsureCaveMissionOnly()
    {
        var mm = Object.FindFirstObjectByType<MissionManager>(FindObjectsInactive.Include);
        if (mm == null)
        {
            Debug.LogWarning("[FullFix] No hay MissionManager en Nivel1.");
            return;
        }

        bool has = mm.objectives.Any(o => o != null && o.key == "cave");
        int removed = mm.objectives.RemoveAll(o => o == null || o.key != "cave");

        if (!has)
        {
            mm.objectives.Insert(0, new MissionManager.Objective
            {
                key = "cave",
                description = "Busca la cueva",
                target = 1,
                current = 0
            });
        }

        if (removed > 0 || !has)
        {
            EditorUtility.SetDirty(mm);
            Debug.Log("[FullFix] Nivel1: misiones = " +
                      string.Join(", ", mm.objectives.Select(o => o.key)) +
                      " (fuera " + removed + " misiones del Nivel 2).");
        }
    }

    // =================================================================
    // JUGADOR
    // =================================================================

    /// <summary>
    /// Nivel1 no tenia a Rene. Se instancia rene-obj.prefab sobre el
    /// SpawnPoint (en el suelo real) y se cablea el respawn.
    /// </summary>
    static void EnsurePlayer()
    {
        var health = Object.FindFirstObjectByType<ChalanHealth>(FindObjectsInactive.Include);
        Transform spawn = null;
        var sp = GameObject.Find("SpawnPoint");
        if (sp != null) spawn = sp.transform;

        if (health != null)
        {
            // Ya hay jugador: no se toca su posicion ni la del SpawnPoint
            Debug.Log("[FullFix] Jugador ya presente en " + health.name + ".");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/rene-obj.prefab");
        if (prefab == null)
        {
            Debug.LogError("[FullFix] No existe Assets/Prefabs/rene-obj.prefab");
            return;
        }

        Vector3 pos = spawn != null ? spawn.position : Vector3.zero;
        pos = GroundAt(pos) + Vector3.up * 0.15f;

        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = pos;
        player.transform.rotation = Quaternion.identity;

        if (spawn != null)
        {
            spawn.position = pos;
            EditorUtility.SetDirty(spawn);
        }

        var h = player.GetComponent<ChalanHealth>();
        if (h != null && spawn != null)
        {
            h.respawnPoint = spawn;
            EditorUtility.SetDirty(h);
        }

        // PlayerCarry solo donde hay cajas que transportar
        Debug.Log("[FullFix] Rene instanciado en " + pos + " en " +
                  UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + ".");
    }

    /// <summary>
    /// La camara en tercera persona (Cinemachine) no tenia objetivo:
    /// se le apunta al pivot de camara de Rene.
    /// Solo la camara con ThirdPersonFollow: la de la cinematica (dolly)
    /// se queda como estaba.
    /// </summary>
    static void FixCinemachineTarget()
    {
        var pm = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (pm == null || pm.cameraPivot == null) return;

        foreach (var cm in Object.FindObjectsByType<Component>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cm == null || cm.GetType().FullName != "Unity.Cinemachine.CinemachineCamera") continue;

            bool isThirdPerson = cm.GetComponent(
                "Unity.Cinemachine.CinemachineThirdPersonFollow") != null;

            var so = new SerializedObject(cm);
            var target = so.FindProperty("Target.TrackingTarget");
            if (target == null) continue;

            if (isThirdPerson && target.objectReferenceValue == null)
            {
                target.objectReferenceValue = pm.cameraPivot;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(cm);
                Debug.Log("[FullFix] Camara en tercera persona -> pivot de camara de Rene.");
            }
            else if (!isThirdPerson && target.objectReferenceValue != null)
            {
                // Camara de la cinematica: no debe seguir al jugador
                target.objectReferenceValue = null;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(cm);
                Debug.Log("[FullFix] Camara de cinematica: objetivo quitado.");
            }
        }
    }

    /// <summary>
    /// Boca de la cueva: donde estan las puertas de madera de la mina.
    /// Al llegar: mision "cave" completada + aviso.
    /// </summary>
    static void EnsureCaveMouthTrigger()
    {
        var existing = Object.FindFirstObjectByType<CaveMouthTrigger>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.missionKey = "cave";
            existing.message = "¡Lo lograste!";
            existing.nextSceneName = "Nivel2";
            EditorUtility.SetDirty(existing);
            Debug.Log("[FullFix] BocaCueva ya existe; aviso y transicion actualizados.");
            return;
        }

        // Busca las puertas de la mina para saber donde esta la boca
        var gates = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("PT_Modular_Gate_Wood"))
            .ToList();

        Vector3 pos;
        if (gates.Count > 0)
        {
            Vector3 avg = Vector3.zero;
            foreach (var g in gates) avg += g.position;
            avg /= gates.Count;
            pos = avg;
        }
        else
        {
            pos = new Vector3(-5f, 0f, 70f);
        }

        pos = GroundAt(pos);

        var go = new GameObject("BocaCueva");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;

        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(10f, 6f, 1.5f);
        box.center = new Vector3(0f, 3f, 0f);

        var trigger = go.AddComponent<CaveMouthTrigger>();
        trigger.missionKey = "cave";
        trigger.message = "¡Lo lograste!";
        trigger.nextSceneName = "Nivel2";
        trigger.delay = 2.5f;

        EditorUtility.SetDirty(trigger);
        Debug.Log("[FullFix] BocaCueva creada en " + pos + " (puertas encontradas: " + gates.Count + ").");
    }

    // =================================================================
    // CAMPAMENTOS SOLIDOS QUE MARCAN EL CAMINO
    // =================================================================

    /// <summary>
    /// Campamentos entre el punto de aparicion y la boca de la cueva.
    /// Todos llevan collider (solidos) y estan ladeados para no tapar el paso.
    /// </summary>
    static void BuildCamps()
    {
        if (GameObject.Find("Campamentos") != null)
        {
            Debug.Log("[FullFix] Campamentos ya construidos.");
            return;
        }

        Transform spawn = null;
        var sp = GameObject.Find("SpawnPoint");
        if (sp != null) spawn = sp.transform;

        // Destino: boca de la cueva
        Vector3 destino = new Vector3(-5f, 0f, 70f);
        var boca = Object.FindFirstObjectByType<CaveMouthTrigger>(FindObjectsInactive.Include);
        if (boca != null) destino = boca.transform.position;

        Vector3 origen = spawn != null ? spawn.position : Vector3.zero;

        var root = new GameObject("Campamentos");

        int numCamps = 4;
        for (int i = 1; i <= numCamps; i++)
        {
            float t = i / (float)(numCamps + 1);
            Vector3 basePos = Vector3.Lerp(origen, destino, t);
            // Ladeado: el campamento no tapa el paso
            Vector3 lado = Vector3.Cross(destino - origen, Vector3.up).normalized;
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.right;
            Vector3 pos = basePos + lado * 4.5f;
            pos = GroundAt(pos);

            CreateCamp(root.transform, pos, i);
        }

        Debug.Log("[FullFix] " + numCamps + " campamentos solidos creados en camino campamento -> cueva.");
    }

    static void CreateCamp(Transform parent, Vector3 pos, int index)
    {
        var camp = new GameObject("Campamento_" + index);
        camp.transform.SetParent(parent, false);
        camp.transform.position = pos;
        camp.transform.rotation = Quaternion.identity;

        // --- Tienda (cubo inclinado = carpa) con collider solido ---
        var tent = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tent.name = "Tienda";
        tent.transform.SetParent(camp.transform, false);
        tent.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        tent.transform.localRotation = Quaternion.Euler(0f, RandomRotation(), 0f);
        tent.transform.localScale = new Vector3(2.6f, 2.2f, 2.6f);
        Paint(tent, new Color(0.55f, 0.42f, 0.26f));

        // --- Fogata: piedras (cilindro) + fuego ---
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "AnilloFuego";
        ring.transform.SetParent(camp.transform, false);
        ring.transform.localPosition = new Vector3(2.4f, 0.25f, 1.6f);
        ring.transform.localScale = new Vector3(1.0f, 0.25f, 1.0f);
        Paint(ring, new Color(0.35f, 0.33f, 0.31f));

        var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fire.name = "Llama";
        fire.transform.SetParent(camp.transform, false);
        fire.transform.localPosition = new Vector3(2.4f, 0.75f, 1.6f);
        fire.transform.localScale = new Vector3(0.6f, 0.8f, 0.6f);
        Object.DestroyImmediate(fire.GetComponent<Collider>());
        Paint(fire, new Color(1f, 0.55f, 0.12f));

        var lightGo = new GameObject("LuzFuego");
        lightGo.transform.SetParent(camp.transform, false);
        lightGo.transform.localPosition = new Vector3(2.4f, 1.4f, 1.6f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.25f);
        light.range = 9f;
        light.intensity = 2.2f;

        // --- Leña / caja de suministros, tambien solida ---
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "CajaSuministros";
        box.transform.SetParent(camp.transform, false);
        box.transform.localPosition = new Vector3(-1.9f, 0.4f, 1.9f);
        box.transform.localRotation = Quaternion.Euler(0f, RandomRotation(), 0f);
        box.transform.localScale = new Vector3(0.9f, 0.8f, 0.9f);
        Paint(box, new Color(0.42f, 0.30f, 0.18f));

        // --- Señal visual para orientar al jugador hacia la cueva ---
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Señal";
        post.transform.SetParent(camp.transform, false);
        post.transform.localPosition = new Vector3(0f, 1.0f, -2.2f);
        post.transform.localScale = new Vector3(0.14f, 1.0f, 0.14f);
        Paint(post, new Color(0.30f, 0.22f, 0.14f));

        var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sign.name = "Flecha";
        sign.transform.SetParent(camp.transform, false);
        sign.transform.localPosition = new Vector3(0f, 1.9f, -2.2f);
        sign.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        sign.transform.localScale = new Vector3(1.1f, 0.4f, 0.12f);
        Paint(sign, new Color(0.85f, 0.75f, 0.45f));

        EditorUtility.SetDirty(camp);
    }

    static float RandomRotation() => Random.Range(0f, 360f);

    static void Paint(GameObject go, Color color)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var mat = new Material(shader) { color = color };
        r.sharedMaterial = mat;
        EditorUtility.SetDirty(r);
    }

    /// <summary>Coloca el objeto sobre el terreno (o lo deja a altura 0).</summary>
    static Vector3 GroundAt(Vector3 pos)
    {
        var terrain = Object.FindFirstObjectByType<Terrain>(FindObjectsInactive.Include);
        if (terrain != null && terrain.terrainData != null)
        {
            float h = terrain.SampleHeight(pos);
            pos.y = terrain.transform.position.y + h;
        }
        else
        {
            if (Physics.Raycast(pos + Vector3.up * 500f, Vector3.down, out RaycastHit hit, 2000f))
                pos.y = hit.point.y;
            else
                pos.y = 0f;
        }
        return pos;
    }

    // =================================================================
    // LIMPIEZA
    // =================================================================

    static void CleanupAssets()
    {
        // Escena vacia que no esta en Build Settings
        if (AssetDatabase.DeleteAsset("Assets/Scenes/Level2Scene.unity"))
            Debug.Log("[FullFix] Borrada Assets/Scenes/Level2Scene.unity (vacia, fuera de Build).");

        // Carpetas de recuperacion
        if (AssetDatabase.IsValidFolder("Assets/_Recovery"))
        {
            AssetDatabase.DeleteAsset("Assets/_Recovery");
            Debug.Log("[FullFix] Borrada Assets/_Recovery.");
        }
    }
}
