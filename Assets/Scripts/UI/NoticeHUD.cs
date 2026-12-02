using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Avisos centrales del HUD ("¡Lo lograste!", "¡Cuidado!", "Sprint listo"...).
/// Uso: NoticeHUD.Show("texto")  o  NoticeHUD.Show("texto", 2.5f).
/// Si no se le asigna texto, busca el primero de la escena.
/// </summary>
public class NoticeHUD : MonoBehaviour
{
    public static NoticeHUD Instance { get; private set; }

    [Header("Texto central de avisos")]
    public TMP_Text noticeText;

    [Header("Estilo")]
    public float defaultDuration = 2.5f;
    public Color defaultColor = new Color(1f, 0.92f, 0.35f);
    public int fontSize = 46;

    private Coroutine running;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (noticeText == null)
            noticeText = GetComponentInChildren<TMP_Text>(true);

        if (noticeText != null)
        {
            noticeText.text = "";
            noticeText.fontSize = fontSize;
            noticeText.alignment = TextAlignmentOptions.Center;
            noticeText.color = defaultColor;
        }
    }

    public static void Show(string message, float duration = -1f)
    {
        if (Instance == null)
        {
            // Sin HUD en escena: igualmente se ve por consola
            Debug.Log("[Aviso] " + message);
            return;
        }
        Instance.ShowInternal(message, duration);
    }

    private void ShowInternal(string message, float duration)
    {
        if (noticeText == null) return;
        if (duration < 0f) duration = defaultDuration;

        if (running != null) StopCoroutine(running);
        running = StartCoroutine(ShowRoutine(message, duration));
    }

    private IEnumerator ShowRoutine(string message, float duration)
    {
        noticeText.text = message;
        noticeText.color = defaultColor;
        yield return new WaitForSeconds(duration);
        noticeText.text = "";
        running = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
