using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;

/// <summary>
/// Salida de la mina / boca de la cueva (Collider en Is Trigger).
/// Solo cuenta si ya se volaron los pilares.
/// Al salir: aviso "¡Lo lograste!".
/// - Si hay siguiente escena: transicion a ella.
/// - Si es el FINAL del juego (isFinal, o no hay siguiente escena):
///   se queda la pantalla de victoria con "FIN" y ENTER vuelve al menu.
/// </summary>
public class ExitZone : MonoBehaviour
{
    public string requiredKey = "pillars";
    public string progressKey = "escape";

    [Header("Transicion al siguiente nivel")]
    [Tooltip("Escena de Build Settings. VACIO = no cambia (fin del juego)")]
    public string nextSceneName = "";
    [Tooltip("Segundos de espera tras el aviso antes de cargar")]
    public float transitionDelay = 2.5f;
    public string successMessage = "¡Lo lograste!";

    [Header("Victoria / fin del juego")]
    public GameObject victoryPanel;       // panel con el mensaje final, desactivado al inicio
    [Tooltip("Fin del juego: pantalla de victoria permanente + ENTER para volver al menu")]
    public bool isFinal = false;

    [Header("Mina sellada")]
    public GameObject sealWall;           // montón de rocas que tapa la entrada, desactivado al inicio
    public ParticleSystem sealDust;
    public AudioSource sealSound;

    private bool used;
    private bool ending;


    [Header("Cinemática final")]
    public PlayableDirector finalCinematic;

    private bool cinematicPlaying;

    private void Awake()
    {
        if (finalCinematic != null) finalCinematic.playOnAwake = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (other.GetComponentInParent<ChalanHealth>() == null) return;

        MissionManager mm = MissionManager.Instance;
        if (mm == null || !mm.IsDone(requiredKey)) return;

        used = true;
        mm.Progress(progressKey);

        // La mina se sella detrás de René
        if (sealWall != null) sealWall.SetActive(true);
        if (sealDust != null) sealDust.Play();
        if (sealSound != null) sealSound.Play();

        bool final = isFinal ||
             (victoryPanel != null && string.IsNullOrEmpty(nextSceneName));

        if (final)
        {
            BeginEnding();
        }
        else
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);

            if (!string.IsNullOrEmpty(successMessage))
                NoticeHUD.Show(successMessage, transitionDelay);

            if (!string.IsNullOrEmpty(nextSceneName))
                Invoke(nameof(LoadNext), transitionDelay);
        }
    }

    private void LoadNext()
    {
        SceneManager.LoadScene(nextSceneName);
    }

    // ------------------------------------------------------------------
    // FIN DEL JUEGO
    // ------------------------------------------------------------------

    private void BeginEnding()
    {
        ending = true;

        // Se para todo: no mas movimiento ni perseguidores
        foreach (PlayerMovement pm in Object.FindObjectsByType<PlayerMovement>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None)) pm.enabled = false;

        foreach (CameraController cam in Object.FindObjectsByType<CameraController>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None)) cam.enabled = false;

        foreach (EnemySpawner sp in Object.FindObjectsByType<EnemySpawner>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None)) sp.enabled = false;

        foreach (ElenaChaser ec in Object.FindObjectsByType<ElenaChaser>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None)) ec.enabled = false;

        foreach (CeoChaser ceo in Object.FindObjectsByType<CeoChaser>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None)) ceo.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (finalCinematic != null)
        {
            cinematicPlaying = true;
            finalCinematic.stopped += OnFinalCinematicFinished;
            finalCinematic.Play();
        }
        else
        {
            ShowVictoryScreen();
        }
    }

    /// <summary>Texto "FIN" debajo del mensaje de victoria (se crea una vez).</summary>
    private void ShowFinText()
    {
        if (victoryPanel.transform.Find("FIN") != null) return;

        GameObject go = new GameObject("FIN", typeof(RectTransform));
        go.transform.SetParent(victoryPanel.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -80f);
        rt.sizeDelta = new Vector2(1000f, 110f);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = "FIN\nPulsa ENTER para volver al menu";
        tmp.fontSize = 32f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.color = new Color(1f, 0.92f, 0.35f);
    }

    private void Update()
    {
        if (!ending) return;

        if (cinematicPlaying)
        {
            if (finalCinematic != null && finalCinematic.duration > 0f &&
                finalCinematic.time >= finalCinematic.duration - 0.05f)
            {
                finalCinematic.Stop();
                OnFinalCinematicFinished(finalCinematic);
            }
            return;
        }

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        bool confirm = (kb != null && kb.enterKey.wasPressedThisFrame) ||
                       (mouse != null && mouse.leftButton.wasPressedThisFrame);

        if (confirm) SceneManager.LoadScene("MenuInicio");
    }
    private void OnFinalCinematicFinished(PlayableDirector director)
    {
        if (!cinematicPlaying) return;
        if (director != null) director.stopped -= OnFinalCinematicFinished;
        cinematicPlaying = false;
        ShowVictoryScreen();
    }

    private void ShowVictoryScreen()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            ShowFinText();
        }
    }
}
