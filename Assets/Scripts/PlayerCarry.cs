using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Va en Rene. E = recoger la caja mas cercana / soltarla.
/// carryPoint: un objeto vacio hijo de Rene, delante del pecho (ej. 0, 1, 0.6).
/// </summary>
public class PlayerCarry : MonoBehaviour
{
    public Transform carryPoint;
    public float pickupRange = 1.5f;
    public float dropDistance = 0.9f;

    private CarryableBox carried;

    public bool IsCarrying => carried != null;

    private void Update()
    {
        // Con el panel de evidencias abierto la E no debe recoger cajas
        if (EvidencePanel.IsOpen) return;

        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        if (carried == null) TryPickup();
        else Drop();
    }

    private void TryPickup()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.5f, pickupRange);

        CarryableBox best = null;
        float bestDist = float.MaxValue;

        foreach (Collider hit in hits)
        {
            CarryableBox box = hit.GetComponentInParent<CarryableBox>();
            if (box == null || box.IsCarried) continue;

            float d = Vector3.Distance(transform.position, box.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = box;
            }
        }

        if (best != null && carryPoint != null)
        {
            carried = best;
            carried.PickUp(carryPoint);
        }
    }

    private void Drop()
    {
        // El objeto raiz no rota (rota el modelo), asi que se suelta donde la llevaba
        Vector3 pos = carryPoint.position;
        carried.Drop(pos);
        carried = null;
    }
}
