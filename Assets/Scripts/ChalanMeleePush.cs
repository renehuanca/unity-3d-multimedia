using UnityEngine;
using UnityEngine.InputSystem;

public class ChalanMeleePush : MonoBehaviour
{
    [Header("Configuracion de Golpe")]
    public float pushRange = 0.6f;
    public float pushForce = 3.5f;
    public float cooldown = 0.4f;

    private float nextAttackTime;

    private void Update()
    {
        bool pressedF = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;

        if (pressedF && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + cooldown;
            PerformPush();
        }
    }

    private void PerformPush()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        Collider[] hits = Physics.OverlapSphere(origin, pushRange);

        foreach (Collider hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;

            // Si es la CEO (Meli), ignorar por completo
            if (hit.GetComponentInParent<CeoTarget>() != null) continue;

            ElenaChaser elena = hit.GetComponentInParent<ElenaChaser>();
            if (elena != null)
            {
                Vector3 pushDir = (elena.transform.position - transform.position);
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;

                elena.GetPushed(pushDir.normalized * pushForce);
                Debug.Log("¡Rene empujo a Elena!");
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, pushRange);
    }
}