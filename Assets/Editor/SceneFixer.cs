using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Herramienta de reparacion de SampleScene.
/// Menu: Tools > Arreglar Escena
/// Batch mode: -executeMethod SceneFixer.Fix
///
/// Arregla:
///  1. ElenaChaser duplicados (solo debe quedar uno en elena) y scripts colgando de hijos.
///  2. SkinnedMeshRenderers vacios y Rigidbodies que chocan con los CharacterController.
///  3. SpawnPoin: se saca de dentro de rene-obj (antes se movia con el jugador),
///     se coloca en la raiz con posicion fija y se llama SpawnPoint.
///  4. CharacterController de elena y mel calibrado sobre las medidas reales del modelo.
///  5. Mel: escala uniforme, CeoChaser activo y lento, daño 30.
///  6. AnimatorController enemigo (Idle/Walk retargeteados de Rene) en elena y mel.
/// </summary>
public static class SceneFixer
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string EnemyControllerPath = "Assets/Animations/Enemies/AnimatorController_enemy.controller";

    [MenuItem("Tools/Arreglar Escena")]
    public static void Fix()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        GameObject rene = GameObject.Find("rene-obj");
        GameObject elena = GameObject.Find("elena");
        GameObject mel = GameObject.Find("mel");

        if (rene == null || elena == null || mel == null)
        {
            Debug.LogError("[SceneFixer] No se encontraron rene-obj, elena o mel en la escena.");
            return;
        }

        // --- 1 y 2. Limpieza de componentes ---
        RemoveDuplicatedChasers(elena);
        RemoveScriptsOnChildren(elena);
        RemoveScriptsOnChildren(mel);
        RemoveEmptyRenderers(elena);
        RemoveEmptyRenderers(mel);
        RemoveRigidbodies(rene);
        RemoveRigidbodies(elena);
        RemoveRigidbodies(mel);

        // --- 3. SpawnPoint ---
        FixSpawnPoint(rene);

        // --- 4. Escala uniforme de mel ---
        mel.transform.localScale = new Vector3(150f, 150f, 150f);

        // --- 5. CharacterController calibrado sobre el tamano real del modelo ---
        float playerRadius = WorldRadius(rene);
        float elenaRadius = FitCharacterController(elena);
        float melRadius = FitCharacterController(mel);

        // --- 6. Comportamiento de enemigos ---
        ConfigureElena(elena, rene, playerRadius, elenaRadius);
        ConfigureMel(mel, rene, playerRadius, melRadius);

        // --- 7. Animaciones retargeteadas de Rene ---
        AnimatorController enemyController = EnsureEnemyController();
        SetupAnimator(elena, enemyController, "Assets/Player/elena.fbx");
        SetupAnimator(mel, enemyController, "Assets/Player/MaterialsAndTexturesMel/mel.fbx");

        // Rene: el movimiento lo controla PlayerMovement + CharacterController,
        // asi que la root motion del Animator debe estar desactivada.
        var reneAnim = rene.GetComponent<Animator>();
        if (reneAnim != null && reneAnim.applyRootMotion)
        {
            reneAnim.applyRootMotion = false;
            EditorUtility.SetDirty(reneAnim);
            Debug.Log("[SceneFixer] rene-obj: Apply Root Motion desactivado.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[SceneFixer] Escena reparada y guardada.");
    }

    // ------------------------------------------------------------------
    // Limpieza
    // ------------------------------------------------------------------

    static void RemoveDuplicatedChasers(GameObject elena)
    {
        var chasers = elena.GetComponents<ElenaChaser>();
        for (int i = 1; i < chasers.Length; i++)
        {
            Debug.Log("[SceneFixer] Eliminando ElenaChaser duplicado " + (i + 1) + " de " + chasers.Length + ".");
            Object.DestroyImmediate(chasers[i]);
        }
    }

    // Si algun script de enemigo quedo como hijo de los modelos, se elimina.
    static void RemoveScriptsOnChildren(GameObject root)
    {
        foreach (var ec in root.GetComponentsInChildren<ElenaChaser>(true))
        {
            if (ec.gameObject != root)
            {
                Debug.Log("[SceneFixer] Eliminando ElenaChaser colgando de " + ec.gameObject.name + ".");
                Object.DestroyImmediate(ec);
            }
        }
        foreach (var cc in root.GetComponentsInChildren<CeoChaser>(true))
        {
            if (cc.gameObject != root)
            {
                Debug.Log("[SceneFixer] Eliminando CeoChaser colgando de " + cc.gameObject.name + ".");
                Object.DestroyImmediate(cc);
            }
        }
        foreach (var ct in root.GetComponentsInChildren<CeoTarget>(true))
        {
            if (ct.gameObject != root)
            {
                Debug.Log("[SceneFixer] Eliminando CeoTarget colgando de " + ct.gameObject.name + ".");
                Object.DestroyImmediate(ct);
            }
        }
    }

    static void RemoveEmptyRenderers(GameObject root)
    {
        foreach (var smr in root.GetComponents<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null)
            {
                Debug.Log("[SceneFixer] Eliminando SkinnedMeshRenderer vacio en " + root.name + ".");
                Object.DestroyImmediate(smr);
            }
        }
    }

    static void RemoveRigidbodies(GameObject root)
    {
        foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true))
        {
            Debug.Log("[SceneFixer] Eliminando Rigidbody en " + rb.gameObject.name + " (choca con el CharacterController).");
            Object.DestroyImmediate(rb);
        }
    }

    // ------------------------------------------------------------------
    // SpawnPoint
    // ------------------------------------------------------------------

    static void FixSpawnPoint(GameObject rene)
    {
        Transform spawn = rene.transform.Find("SpawnPoin");
        if (spawn == null)
        {
            var found = GameObject.Find("SpawnPoint");
            if (found != null) spawn = found.transform;
        }

        if (spawn == null)
        {
            spawn = new GameObject("SpawnPoint").transform;
            spawn.position = rene.transform.position + Vector3.up * 0.05f;
            Debug.Log("[SceneFixer] SpawnPoint creado en " + spawn.position);
        }
        else
        {
            // Antes era hijo de rene-obj y se movia con el jugador.
            spawn.SetParent(null);
            spawn.position = rene.transform.position + Vector3.up * 0.05f;
            spawn.rotation = Quaternion.identity;
            spawn.localScale = Vector3.one;
            spawn.name = "SpawnPoint";
            Debug.Log("[SceneFixer] SpawnPoint movido a la raiz, posicion fija " + spawn.position);
        }

        var health = rene.GetComponent<ChalanHealth>();
        if (health != null)
        {
            health.respawnPoint = spawn;
            EditorUtility.SetDirty(health);
        }
    }

    // ------------------------------------------------------------------
    // CharacterController
    // ------------------------------------------------------------------

    // Radio del CharacterController de un objeto, en unidades de mundo.
    static float WorldRadius(GameObject root)
    {
        var cc = root.GetComponent<CharacterController>();
        if (cc == null) return 0.125f;
        Vector3 s = root.transform.lossyScale;
        return cc.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
    }

    // Ajusta el CharacterController al tamano real del modelo (bounds de los renderers)
    // y devuelve el radio final en unidades de mundo.
    static float FitCharacterController(GameObject root)
    {
        var cc = root.GetComponent<CharacterController>();
        if (cc == null) cc = root.AddComponent<CharacterController>();

        var renderers = root.GetComponentsInChildren<Renderer>()
            .Where(r => r.enabled && r.gameObject.activeInHierarchy)
            .ToArray();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("[SceneFixer] " + root.name + " no tiene renderers activos; se deja el CC como esta.");
            return WorldRadius(root);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        Vector3 s = root.transform.lossyScale;
        float sx = Mathf.Abs(s.x); if (sx < 1e-5f) sx = 1f;
        float sy = Mathf.Abs(s.y); if (sy < 1e-5f) sy = 1f;
        float sz = Mathf.Abs(s.z); if (sz < 1e-5f) sz = 1f;

        float worldHeight = bounds.size.y;
        // Los brazos en T ensanchan mucho X; se usa la menor de las dos medidas horizontales.
        float worldRadius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.55f,
                                        worldHeight * 0.10f, worldHeight * 0.25f);

        cc.slopeLimit = 30f;
        cc.height = worldHeight * 0.95f / sy;
        cc.radius = worldRadius / Mathf.Max(sx, sz);
        Vector3 localCenter = root.transform.InverseTransformPoint(bounds.center);
        cc.center = new Vector3(0f, localCenter.y, 0f);
        cc.skinWidth = Mathf.Max(cc.radius * 0.08f, 0.0001f);
        cc.stepOffset = cc.height * 0.08f;   // bajo: que no trepe los cubos
        cc.minMoveDistance = 0f;
        EditorUtility.SetDirty(cc);

        Debug.Log(string.Format(
            "[SceneFixer] {0}: modelo alto={1:F2} ancho={2:F2} fondo={3:F2} (escala {4:F0}x{5:F0}x{6:F0}) -> CC local alto={7:F4} radio={8:F4} center={9} | radio mundo={10:F3}",
            root.name, worldHeight, bounds.size.x, bounds.size.z, sx, sy, sz,
            cc.height, cc.radius, cc.center, worldRadius));

        return worldRadius;
    }

    // ------------------------------------------------------------------
    // Enemigos
    // ------------------------------------------------------------------

    static void ConfigureElena(GameObject elena, GameObject rene, float playerRadius, float elenaRadius)
    {
        foreach (var ec in elena.GetComponents<ElenaChaser>())
        {
            ec.target = rene.transform;
            ec.contactDamage = 3;
            ec.chaseSpeed = 1.6f;
            ec.stoppingDistance = playerRadius + elenaRadius + 0.05f;
            ec.attackRange = ec.stoppingDistance + 0.10f;
            EditorUtility.SetDirty(ec);
            Debug.Log(string.Format("[SceneFixer] ElenaChaser: stopping={0:F2} attack={1:F2} dano=3",
                ec.stoppingDistance, ec.attackRange));
        }
    }

    static void ConfigureMel(GameObject mel, GameObject rene, float playerRadius, float melRadius)
    {
        var ceo = mel.GetComponent<CeoChaser>();
        if (ceo == null) ceo = mel.AddComponent<CeoChaser>();

        ceo.enabled = true;
        ceo.target = rene.transform;
        ceo.walkSpeed = 1.1f;      // mas lenta que Elena (1.6)
        ceo.contactDamage = 30;
        ceo.stoppingDistance = playerRadius + melRadius + 0.05f;
        ceo.attackRange = ceo.stoppingDistance + 0.10f;
        EditorUtility.SetDirty(ceo);

        if (mel.GetComponent<CeoTarget>() == null)
        {
            mel.AddComponent<CeoTarget>();
            Debug.Log("[SceneFixer] CeoTarget anadido a mel (marca para que F no le afecte).");
        }

        Debug.Log(string.Format("[SceneFixer] CeoChaser ACTIVO: walkSpeed=1.1 stopping={0:F2} attack={1:F2} dano=30",
            ceo.stoppingDistance, ceo.attackRange));
    }

    // ------------------------------------------------------------------
    // Animaciones (retarget de los clips humanoides de Rene)
    // ------------------------------------------------------------------

    static AnimatorController EnsureEnemyController()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyControllerPath);
        if (existing != null)
        {
            Debug.Log("[SceneFixer] Reutilizando " + EnemyControllerPath);
            return existing;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Animations/Enemies"))
        {
            AssetDatabase.CreateFolder("Assets/Animations", "Enemies");
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(EnemyControllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        AnimationClip idle = LoadClip("Assets/Animations/Player/rene-obj@Idle.fbx");
        AnimationClip walk = LoadClip("Assets/Player/rene-obj@Walking.fbx");

        if (idle == null || walk == null)
        {
            Debug.LogError("[SceneFixer] No se encontraron los clips Idle/Walking de Rene.");
            return controller;
        }

        var sm = controller.layers[0].stateMachine;

        var idleState = sm.AddState("Idle");
        idleState.motion = idle;

        var walkState = sm.AddState("Walk");
        walkState.motion = walk;

        sm.defaultState = idleState;

        var toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        toWalk.hasExitTime = false;
        toWalk.duration = 0.15f;

        var toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[SceneFixer] Creado " + EnemyControllerPath + " (Idle <-> Walk por IsMoving).");
        return controller;
    }

    static AnimationClip LoadClip(string fbxPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }

    static void SetupAnimator(GameObject root, RuntimeAnimatorController controller, string fbxPath)
    {
        var anim = root.GetComponent<Animator>();
        if (anim == null) anim = root.AddComponent<Animator>();

        if (anim.avatar == null)
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null)
            {
                anim.avatar = avatar;
            }
            else
            {
                Debug.LogWarning("[SceneFixer] Avatar no encontrado en " + fbxPath);
            }
        }

        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;   // el movimiento lo hace el CharacterController
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        EditorUtility.SetDirty(anim);
        Debug.Log("[SceneFixer] " + root.name + ": Animator configurado con " + EnemyControllerPath);
    }
}
