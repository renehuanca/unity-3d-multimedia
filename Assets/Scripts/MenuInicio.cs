using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu principal.
/// - IniciarJuego(): fija la dificultad elegida y entra al Nivel 1.
///   Como la dificultad vive en PlayerPrefs, vale tambien para el Nivel 2.
/// - SeleccionarDificultad(0/1/2): boton del menu.
/// Si no hay botones en la escena, el propio script los crea.
/// </summary>
public class MenuInicio : MonoBehaviour
{
    [Header("Opcional: texto que muestra la dificultad actual")]
    public TMPro.TMP_Text difficultyLabel;

    [Header("Si esta activo y no hay botones, los crea el solo")]
    public bool autoCreateUI = true;

    [Header("Donde se colocan los botones (vacio = se crea un Canvas)")]
    public RectTransform difficultyContainer;

    private static readonly string[] Nombres = { "FACIL", "NORMAL", "DIFICIL" };
    private Image[] botones;

    private void Start()
    {
        RefreshLabel();

        if (autoCreateUI && difficultyContainer == null &&
            FindFirstObjectByType<DifficultyMenuButton>() == null)
        {
            CreateUI();
        }
    }

    /// <summary>Lo llaman los botones del inspector: 0, 1 o 2.</summary>
    public void SeleccionarDificultad(int index)
    {
        DifficultyManager.SetFromIndex(index);
        RefreshLabel();
    }

    /// <summary>Versión sin argumentos para onClick() de un solo boton.</summary>
    public void DificultadFacil() => SeleccionarDificultad(0);
    public void DificultadNormal() => SeleccionarDificultad(1);
    public void DificultadDificil() => SeleccionarDificultad(2);

    public void IniciarJuego()
    {
        // La dificultad elegida aqui se aplica a Nivel 1 y Nivel 2
        PlayerPrefs.Save();
        SceneManager.LoadScene("Nivel1");
    }

    public void Salir()
    {
        Application.Quit();
    }

    private void RefreshLabel()
    {
        if (difficultyLabel != null)
            difficultyLabel.text = "ELIGE LA DIFICULTAD\n<color=#FFD34D>" + DifficultyManager.Nombre + "</color>";

        if (botones == null) return;
        int sel = DifficultyManager.Index;
        for (int i = 0; i < botones.Length && i < 3; i++)
        {
            if (botones[i] == null) continue;
            botones[i].color = (i == sel)
                ? new Color(0.20f, 0.45f, 0.22f, 0.98f)
                : new Color(0.14f, 0.14f, 0.18f, 0.95f);
        }
    }

    // ------------------------------------------------------------------
    // Construccion automatica de la UI de dificultad
    // ------------------------------------------------------------------
    private void CreateUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("MenuCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        GameObject panel = new GameObject("DificultadPanel", typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(660, 210);

        difficultyContainer = rect;

        // Titulo (tambien sirve para mostrar la dificultad elegida)
        var titulo = TMP_Create(panel.transform, "ELIGE LA DIFICULTAD",
            new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(700, 74), 30);
        difficultyLabel = titulo;

        botones = new Image[3];
        float[] x = { -215f, 0f, 215f };
        for (int i = 0; i < 3; i++)
        {
            GameObject btnGo = new GameObject("Btn_" + Nombres[i],
                typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(panel.transform, false);

            RectTransform bRect = btnGo.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.5f, 0.5f);
            bRect.anchorMax = new Vector2(0.5f, 0.5f);
            bRect.pivot = new Vector2(0.5f, 0.5f);
            bRect.anchoredPosition = new Vector2(x[i], -48f);
            bRect.sizeDelta = new Vector2(200, 58);

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(0.14f, 0.14f, 0.18f, 0.95f);
            botones[i] = img;

            TMP_Create(btnGo.transform, Nombres[i],
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 52), 26);

            int captured = i;
            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() => SeleccionarDificultad(captured));

            btnGo.AddComponent<DifficultyMenuButton>();
        }

        RefreshLabel();
    }

    private static TMPro.TMP_Text TMP_Create(Transform parent, string text,
        Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
    {
        GameObject go = new GameObject("TXT", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = offset;
        r.sizeDelta = size;

        TMPro.TMP_Text tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
        tmp.color = Color.white;
        return tmp;
    }
}

/// <summary>Marcador para saber que los botones ya estan creados.</summary>
public class DifficultyMenuButton : MonoBehaviour { }
