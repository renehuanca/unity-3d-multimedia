using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pilar (machon) que se vuela con dinamita.
/// Jugador cerca + tecla R = mecha de unos segundos y explosion.
/// Solo se puede usar despues de quemar los documentos (requiredKey).
/// (La E se reserva para cargar la caja: PlayerCarry)
/// </summary>
public class DynamitePillar : MonoBehaviour
{
    [Header("Misiones")]
    public string requiredKey = "burn";   // dejalo vacio si no quieres requisito
    public string progressKey = "pillars";

    [Header("Interaccion")]
    public float interactRange = 2f;
    public float fuseTime = 3f;

    [Header("Objetos")]
    public GameObject intactPillar;       // pilar entero
    public GameObject rubble;             // escombros, desactivado al inicio
    public GameObject dynamiteVisual;     // dinamita pegada al pilar, desactivada al inicio
    public ParticleSystem explosion;
    public AudioSource fuseSound;
    public AudioSource explosionSound;

    [Header("UI opcional")]
    public GameObject promptUI;           // texto "Presiona R"

    private Transform player;
    private bool lit;

    private void Start()
    {
        ChalanHealth h = FindFirstObjectByType<ChalanHealth>();
        if (h != null) player = h.transform;
        if (promptUI != null) promptUI.SetActive(false);
        FixPromptText();
    }

    private void Update()
    {
        if (lit || player == null) return;

        bool allowed = string.IsNullOrEmpty(requiredKey) ||
                       (MissionManager.Instance != null && MissionManager.Instance.IsDone(requiredKey));

        // Distancia en plano (ignora la altura), asi no importa donde este el pivote del modelo
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;

        bool near = allowed && flat.magnitude <= interactRange;

        if (promptUI != null) promptUI.SetActive(near);

        if (near && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            StartCoroutine(FuseRoutine());
        }
    }

    /// <summary>
    /// Deja el texto del aviso acorde a la tecla R (por si la escena
    /// seguia diciendo "Presiona E").
    /// </summary>
    private void FixPromptText()
    {
        if (promptUI == null) return;

        TMPro.TMP_Text tmp = promptUI.GetComponent<TMPro.TMP_Text>();
        if (tmp != null)
        {
            tmp.text = "Presiona R";
            return;
        }

        UnityEngine.UI.Text txt = promptUI.GetComponent<UnityEngine.UI.Text>();
        if (txt != null) txt.text = "Presiona R";
    }

    private IEnumerator FuseRoutine()
    {
        lit = true;
        if (promptUI != null) promptUI.SetActive(false);
        if (dynamiteVisual != null) dynamiteVisual.SetActive(true);
        if (fuseSound != null) fuseSound.Play();

        yield return new WaitForSeconds(fuseTime);

        if (fuseSound != null) fuseSound.Stop();
        if (explosionSound != null) explosionSound.Play();
        if (explosion != null) explosion.Play();
        if (dynamiteVisual != null) dynamiteVisual.SetActive(false);
        if (intactPillar != null) intactPillar.SetActive(false);
        if (rubble != null) rubble.SetActive(true);

        if (MissionManager.Instance != null)
            MissionManager.Instance.Progress(progressKey);
    }
}