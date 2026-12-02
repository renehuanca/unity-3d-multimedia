using TMPro;
using UnityEngine;

/// <summary>
/// Cuando se completa "pillars": aviso de derrumbe, cuenta regresiva y la CEO
/// empieza a perseguir. Si llegas a la salida ("escape") a tiempo, ganas.
/// Si se acaba el tiempo, René muere y reaparece.
/// Va en el mismo objeto que MissionManager (o en uno vacio).
/// </summary>
public class CollapseSequence : MonoBehaviour
{
    [Header("Claves")]
    public string pillarsKey = "pillars";
    public string escapeKey = "escape";

    [Header("Cuenta regresiva")]
    public float countdown = 30f;
    public TMP_Text warningText;
    public AudioSource alarmSound;

    [Header("CEO (desactivada al inicio, se activa aqui)")]
    public GameObject ceo;

    [Header("Derrumbe visual opcional")]
    public GameObject collapseEffects;

    private bool running;
    private float timeLeft;
    private ChalanHealth player;

    private void Start()
    {
        player = FindFirstObjectByType<ChalanHealth>();
        if (warningText != null) warningText.gameObject.SetActive(false);

        if (MissionManager.Instance != null)
            MissionManager.Instance.OnObjectiveCompleted += OnObjectiveCompleted;
    }

    private void OnDestroy()
    {
        if (MissionManager.Instance != null)
            MissionManager.Instance.OnObjectiveCompleted -= OnObjectiveCompleted;
    }

    private void OnObjectiveCompleted(MissionManager.Objective o)
    {
        if (o.key == pillarsKey) BeginCollapse();
        else if (o.key == escapeKey) EndCollapse();
    }

    private void BeginCollapse()
    {
        running = true;
        timeLeft = countdown;

        if (warningText != null) warningText.gameObject.SetActive(true);
        if (alarmSound != null) alarmSound.Play();
        if (ceo != null) ceo.SetActive(true);
        if (collapseEffects != null) collapseEffects.SetActive(true);
    }

    private void EndCollapse()
    {
        running = false;
        if (warningText != null) warningText.gameObject.SetActive(false);
        if (alarmSound != null) alarmSound.Stop();
        if (collapseEffects != null) collapseEffects.SetActive(false);
    }

    private void Update()
    {
        if (!running) return;

        timeLeft -= Time.deltaTime;

        if (warningText != null)
        {
            warningText.text = "¡DERRUMBE! ¡SAL DE LA MINA!\n" + Mathf.CeilToInt(Mathf.Max(timeLeft, 0f)) + " s";
        }

        if (timeLeft <= 0f)
        {
            // Se acabo el tiempo: René muere, reaparece y se reinicia la cuenta
            if (player != null) player.TakeDamage(9999);
            timeLeft = countdown;
        }
    }
}