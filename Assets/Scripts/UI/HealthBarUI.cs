using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de vida uGUI (VIDA RENE) suscrita a los eventos de ChalanHealth.
/// Se crea desde Tools > Preparar Fase Comida y Enemigos.
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Header("Referencias (las rellena el script de editor)")]
    public ChalanHealth health;
    public Image fillImage;
    public Text valueText;

    [Header("Colores")]
    public Color fullColor = new Color(0.20f, 0.75f, 0.25f);
    public Color emptyColor = new Color(0.85f, 0.15f, 0.15f);

    private void Start()
    {
        // Red de seguridad: si el canvas se genero con escala 0, no se ve nada
        if (transform.localScale == Vector3.zero)
        {
            transform.localScale = Vector3.one;
        }

        if (health == null)
        {
            health = FindFirstObjectByType<ChalanHealth>();
        }

        if (health != null)
        {
            health.OnHealthChanged += HandleHealthChanged;
            health.OnDied += HandleDied;
            HandleHealthChanged(health.CurrentHealth, health.MaxHealth);
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnHealthChanged -= HandleHealthChanged;
            health.OnDied -= HandleDied;
        }
    }

    private void HandleHealthChanged(int current, int max)
    {
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;

        if (fillImage != null)
        {
            fillImage.fillAmount = ratio;
            fillImage.color = Color.Lerp(emptyColor, fullColor, ratio);
        }

        if (valueText != null)
        {
            valueText.text = $"VIDA RENE: {current} / {max}";
        }
    }

    private void HandleDied()
    {
        if (valueText != null)
        {
            valueText.text = "VIDA RENE: 0 / " + health.MaxHealth + "  -  DERROTADO";
        }
    }
}
