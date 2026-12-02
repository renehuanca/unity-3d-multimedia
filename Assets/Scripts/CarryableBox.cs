using UnityEngine;

/// <summary>
/// Caja con documentos. Necesita Collider y Rigidbody.
/// La carga el jugador con PlayerCarry (tecla E).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarryableBox : MonoBehaviour
{
    public bool IsCarried { get; private set; }

    private Rigidbody rb;
    private Collider[] colliders;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    public void PickUp(Transform carryPoint)
    {
        IsCarried = true;
        rb.isKinematic = true;
        foreach (Collider c in colliders) c.enabled = false;

        transform.SetParent(carryPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Drop(Vector3 position)
    {
        transform.SetParent(null);
        transform.position = position;
        transform.rotation = Quaternion.identity;

        foreach (Collider c in colliders) c.enabled = true;
        rb.isKinematic = false;
        IsCarried = false;
    }
}
