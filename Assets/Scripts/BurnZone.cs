using UnityEngine;

/// <summary>
/// Barril o fogata con un Collider en modo Is Trigger.
/// Al soltar una caja dentro, se quema y suma al objetivo "boxes".
/// Cuando se quema la ultima, se completa "burn" y se activa el fuego grande.
/// </summary>
public class BurnZone : MonoBehaviour
{
    [Header("Claves de MissionManager")]
    public string boxesKey = "boxes";
    public string burnKey = "burn";

    [Header("Efectos")]
    public ParticleSystem burnPuff;      // humo/chispas por cada caja
    public GameObject bigFire;           // fuego grande, desactivado al inicio
    public AudioSource burnSound;

    private void OnTriggerEnter(Collider other)
    {
        CarryableBox box = other.GetComponentInParent<CarryableBox>();
        if (box == null || box.IsCarried) return;

        Destroy(box.gameObject);

        if (burnPuff != null) burnPuff.Play();
        if (burnSound != null) burnSound.Play();

        MissionManager mm = MissionManager.Instance;
        if (mm == null) return;

        mm.Progress(boxesKey);

        if (mm.IsDone(boxesKey))
        {
            mm.Progress(burnKey);
            if (bigFire != null) bigFire.SetActive(true);
        }
    }
}
