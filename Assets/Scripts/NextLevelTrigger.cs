
using UnityEngine;
using UnityEngine.SceneManagement;

public class NextLevelTrigger : MonoBehaviour
{
    [Header("Siguiente nivel")]
    public string nextLevelName;

    [Header("Aviso antes de cambiar de escena")]
    public string message = "¡Lo lograste!";
    public float delay = 2.5f;

    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used) return;

        // Comprueba si quien entra en la zona es el jugador
        if (other.GetComponentInParent<ChalanHealth>() != null)
        {
            used = true;

            if (!string.IsNullOrEmpty(message))
                NoticeHUD.Show(message, delay);

            if (!string.IsNullOrEmpty(nextLevelName))
                Invoke(nameof(LoadNext), delay);
        }
    }

    private void LoadNext()
    {
        // Carga el siguiente nivel
        UnityEngine.SceneManagement.SceneManager.LoadScene(nextLevelName);
    }
}
