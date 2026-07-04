using UnityEngine;
using Oculus.Interaction;

public class DrawerCollisionBlocker : MonoBehaviour
{
    private Collider blockerCollider;
    private GameObject playerGo;

    void Start()
    {
        blockerCollider = GetComponent<Collider>();
        if (blockerCollider != null)
        {
            blockerCollider.isTrigger = true; // Forzar a que sea Trigger para evitar atascos y jitter
        }
        
        // Buscar el Rig del jugador para orientar la expulsión hacia él
        playerGo = GameObject.Find("OVRCameraRigInteraction");
    }

    void Update()
    {
        if (blockerCollider == null) return;

        // Doble capa de seguridad: ordenar a PhysX ignorar colisiones físicas con documentos
        var grabbables = FindObjectsOfType<Grabbable>();
        foreach (var g in grabbables)
        {
            if (g == null) continue;
            
            if (IsAllowedDocument(g))
            {
                var colliders = g.GetComponentsInChildren<Collider>(true);
                foreach (var col in colliders)
                {
                    if (col != null && !col.isTrigger)
                    {
                        Physics.IgnoreCollision(blockerCollider, col, true);
                    }
                }
            }
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.isTrigger) return;

        var rb = other.attachedRigidbody;
        if (rb != null && !rb.isKinematic)
        {
            var grabbable = rb.GetComponent<Grabbable>();
            if (grabbable != null)
            {
                // Si el jugador lo tiene en su mano, no aplicar fuerza de resistencia
                if (grabbable.SelectingPointsCount > 0) return;

                // Si NO es un documento del NPC, lo expulsamos verticalmente hacia arriba e inclinado hacia la caseta
                if (!IsAllowedDocument(grabbable))
                {
                    // 1. Calcular posición local Y respecto a este blocker
                    Vector3 localPos = transform.InverseTransformPoint(other.transform.position);

                    // Si ya está en la superficie superior del colisionador (localPos.y > 0.0f), cesar el empuje
                    if (localPos.y > 0.0f)
                    {
                        // Frenar suavemente la velocidad de subida residual para evitar rebotes o despegues en el aire
                        if (rb.velocity.y > 0f)
                        {
                            Vector3 vel = rb.velocity;
                            vel.y *= 0.5f;
                            rb.velocity = vel;
                        }
                        return;
                    }

                    // 2. Calcular vector de dirección inclinado hacia el jugador
                    Vector3 pushDir = Vector3.up; // Empuje base hacia arriba
                    
                    if (playerGo != null)
                    {
                        // Obtener dirección horizontal XZ hacia el jugador
                        Vector3 dirToPlayer = playerGo.transform.position - transform.position;
                        dirToPlayer.y = 0f; // Proyectar a plano horizontal
                        dirToPlayer = dirToPlayer.normalized;
                        
                        // Combinamos 60% arriba y 40% dirección jugador (inclinación mayor hacia el jugador)
                        pushDir = (Vector3.up * 1.0f + dirToPlayer * 0.7f).normalized;
                    }
                    else
                    {
                        // Fallback: empujar hacia atrás local del cajón (hacia la caseta)
                        Vector3 dirBack = -transform.forward;
                        dirBack.y = 0f;
                        pushDir = (Vector3.up * 1.0f + dirBack.normalized * 0.7f).normalized;
                    }

                    // 3. Aplicar fuerza de aceleración suave en la dirección inclinada
                    rb.AddForce(pushDir * 12.0f, ForceMode.Acceleration);

                    // 4. Limitar velocidad máxima de subida para evitar efecto "torpedo" (máx 0.5 m/s)
                    if (rb.velocity.y > 0.5f)
                    {
                        rb.velocity = new Vector3(rb.velocity.x, 0.5f, rb.velocity.z);
                    }

                    // 5. Amortiguar movimientos laterales suavemente (0.95f permite que conserve inercia horizontal hacia el suelo de la caseta)
                    Vector3 currentVel = rb.velocity;
                    currentVel.x *= 0.95f;
                    currentVel.z *= 0.95f;
                    rb.velocity = currentVel;
                }
            }
        }
    }

    private bool IsAllowedDocument(Grabbable g)
    {
        if (g == null) return false;
        
        Transform t = g.transform;
        
        if (t.GetComponentInChildren<DynamicDAI>(true) != null) return true;
        if (t.GetComponentInChildren<DynamicWorkPass>(true) != null) return true;
        if (t.GetComponentInChildren<DynamicEntryPermit>(true) != null) return true;
        if (t.GetComponentInChildren<DynamicPassport>(true) != null) return true;
        if (t.GetComponentInParent<PasaporteTagger>() != null) return true;
        
        return false;
    }
}
