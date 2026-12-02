using TMPro;
using UnityEngine;

/// <summary>
/// Muestra el estado del sprint en el HUD: "SPRINT LISTO" o "SPRINT 12 s".
/// Va en un TextMeshPro dentro del HUD unificado.
/// </summary>
public class SprintHUD : MonoBehaviour
{
    [Header("Referencias")]
    public TMP_Text sprintText;
    public PlayerMovement player;

    [Header("Estilo")]
    public Color readyColor = new Color(0.35f, 1f, 0.55f);
    public Color cooldownColor = new Color(1f, 0.55f, 0.35f);
    public int fontSize = 26;

    private void Start()
    {
        if (sprintText == null) sprintText = GetComponent<TMP_Text>();
        if (player == null) player = FindFirstObjectByType<PlayerMovement>();

        if (sprintText != null) sprintText.fontSize = fontSize;
    }

    private void Update()
    {
        if (sprintText == null) return;

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerMovement>();
            if (player == null) return;
        }

        if (player.IsSprinting)
        {
            sprintText.text = $"SPRINT {player.SprintTimeLeft:0.0}s";
            sprintText.color = readyColor;
        }
        else if (player.IsSprintReady)
        {
            sprintText.text = "SPRINT LISTO  (Shift)";
            sprintText.color = readyColor;
        }
        else
        {
            sprintText.text = $"SPRINT  {player.SprintCooldownLeft:0} s";
            sprintText.color = cooldownColor;
        }
    }
}
