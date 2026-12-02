using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Boca de la cueva (Collider en Is Trigger) = FIN DEL NIVEL 1.
/// Al llegar el jugador:
///  1. completa la mision "cave" (Busca la cueva)
///  2. muestra el aviso "¡Lo lograste!"
///  3. carga el siguiente nivel (Nivel2)
/// </summary>
[RequireComponent(typeof(Collider))]
public class CaveMouthTrigger : MonoBehaviour
{
    [Header("Mision")]
    public string missionKey = "cave";

    [Header("Aviso y transicion")]
    public string message = "¡Lo lograste!";
    public string nextSceneName = "Nivel2";
    public float delay = 2.5f;

    private bool used;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;
        if (other.GetComponentInParent<ChalanHealth>() == null) return;

        used = true;

        if (MissionManager.Instance != null && !string.IsNullOrEmpty(missionKey))
        {
            MissionManager.Instance.Progress(missionKey);
        }

        if (!string.IsNullOrEmpty(message))
            NoticeHUD.Show(message, delay);

        if (!string.IsNullOrEmpty(nextSceneName))
            Invoke(nameof(LoadNext), delay);
    }

    private void LoadNext()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
