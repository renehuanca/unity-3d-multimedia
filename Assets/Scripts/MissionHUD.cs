using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Muestra la checklist de misiones en un TextMeshPro (UI -> Text - TextMeshPro).
/// </summary>
public class MissionHUD : MonoBehaviour
{
    public TMP_Text missionText;

    private void Start()
    {
        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnChanged += Refresh;
        }
        Refresh();
    }

    private void OnDestroy()
    {
        if (MissionManager.Instance != null)
        {
            MissionManager.Instance.OnChanged -= Refresh;
        }
    }

    private void Refresh()
    {
        if (missionText == null || MissionManager.Instance == null) return;

        StringBuilder sb = new StringBuilder("<b>MISIONES</b>\n");

        foreach (MissionManager.Objective o in MissionManager.Instance.objectives)
        {
            string counter = o.target > 1 ? " (" + o.current + "/" + o.target + ")" : "";

            if (o.Done)
                sb.AppendLine("<color=#7CFC7C>[X] " + o.description + counter + "</color>");
            else
                sb.AppendLine("[  ] " + o.description + counter);
        }

        missionText.text = sb.ToString();
    }
}
