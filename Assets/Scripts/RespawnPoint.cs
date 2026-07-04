using UnityEngine;

/// <summary>
/// Guarda la posicion/rotacion inicial del objeto agarrable y lo devuelve
/// a ese estado cuando toca algo que NO esta permitido.
///
/// Permitido (no provoca respawn):
///  - Superficies con el tag "ZonaValida" (cajon, Suelo_caseta, etc.)
///  - Otros objetos agarrables (que tambien tienen RespawnPoint)
///  - Las manos / controladores / interactores de Oculus
///
/// Cualquier otro contacto devuelve el objeto a su posicion inicial.
///
/// Este script se coloca en el mismo objeto que el Grabbable. La deteccion
/// de colision se hace sobre el Rigidbody (que puede estar en un padre).
/// </summary>
public class RespawnPoint : MonoBehaviour
{
    [Tooltip("Tag que marca las superficies donde el objeto SI puede estar.")]
    public string validTag = "ZonaValida";

    [Tooltip("Transform de referencia para respawn relativo (ej. cajonSpawnPoint). Si es nulo, usa coordenadas mundiales.")]
    public Transform relativeTo;

    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private Vector3 _localStartPosition;
    private Quaternion _localStartRotation;
    private Rigidbody _rb;

    private void Awake()
    {
        FindRigidbody();

        Transform t = _rb != null ? _rb.transform : transform;
        _startPosition = t.position;
        _startRotation = t.rotation;
    }

    private void FindRigidbody()
    {
        if (_rb != null) return;

        _rb = GetComponent<Rigidbody>();
        if (_rb == null)
            _rb = GetComponentInChildren<Rigidbody>();
        if (_rb == null)
            _rb = GetComponentInParent<Rigidbody>();

        // La deteccion de colision debe vivir en el objeto del Rigidbody.
        // Si el Rigidbody esta en un padre o hijo distinto, le añadimos un
        // detector que reenvia las colisiones a este RespawnPoint.
        if (_rb != null && _rb.gameObject != gameObject)
        {
            var relay = _rb.GetComponent<RespawnCollisionRelay>();
            if (relay == null)
                relay = _rb.gameObject.AddComponent<RespawnCollisionRelay>();
            relay.owner = this;
        }
    }

    // Se llama si el Rigidbody esta en ESTE mismo objeto.
    private void OnCollisionEnter(Collision collision)
    {
        HandleContact(collision.collider);
    }

    /// <summary>
    /// Evalua un contacto. Si lo tocado no esta permitido o es el suelo, hace respawn.
    /// Llamado tanto por OnCollisionEnter local como por el relay.
    /// </summary>
    public void HandleContact(Collider other)
    {
        if (other == null)
            return;

        if (IsFloor(other))
        {
            Debug.Log($"[RespawnPoint] {gameObject.name} (RB: {_rb?.name}) RESPAWNED: touched floor '{other.name}' (parent: '{other.transform.parent?.name}')");
            Respawn();
            return;
        }

        if (IsAllowed(other))
            return;

        Debug.Log($"[RespawnPoint] {gameObject.name} (RB: {_rb?.name}) RESPAWNED: touched non-allowed object '{other.name}' (parent: '{other.transform.parent?.name}', tag: '{other.tag}')");
        Respawn();
    }

    private bool IsFloor(Collider other)
    {
        if (other == null)
            return false;

        Transform t = other.transform;
        while (t != null)
        {
            string n = t.name;
            if (n.IndexOf("Suelo_caseta", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Plane", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("caseta_cajon.006", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("caseta_cajon.007", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            t = t.parent;
        }
        return false;
    }

    private bool IsAllowed(Collider other)
    {
        if (other == null)
            return true;

        // 0) Permitido explícitamente si es parte del entorno de la oficina (escritorio, cajón, libros, sellos, etc.)
        Transform t = other.transform;
        while (t != null)
        {
            string name = t.name;
            if (name.IndexOf("cajon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("caja", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("mango", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("tinta", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("sello", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Rechazada", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Permitida", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Book", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Calendar", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Button", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            t = t.parent;
        }

        // 1) Superficie marcada como valida (cajon / suelo)
        if (!string.IsNullOrEmpty(validTag))
        {
            try
            {
                if (other.CompareTag(validTag))
                    return true;
            }
            catch (System.Exception)
            {
                // Si el tag no está definido en el proyecto, simplemente lo ignoramos
            }
        }

        // 2) Otro objeto agarrable (tiene RespawnPoint en si o en un padre)
        if (other.GetComponentInParent<RespawnPoint>() != null)
            return true;

        // 3) Manos / controladores / interactores de Oculus.
        //    Estos objetos suelen no tener collider solido, pero por si acaso
        //    los reconocemos por nombre en su jerarquia.
        t = other.transform;
        while (t != null)
        {
            string n = t.name;
            if (n.Contains("Hand") || n.Contains("Controller") ||
                n.Contains("OVR")  || n.Contains("Interactor"))
                return true;
            t = t.parent;
        }

        return false;
    }

    /// <summary>
    /// Actualiza la posicion y rotacion inicial con la posicion actual.
    /// Util si el objeto es teletransportado o reposicionado despues de Awake.
    /// </summary>
    public void ResetStartPoint()
    {
        ResetStartPoint(relativeTo);
    }

    /// <summary>
    /// Actualiza la posicion y rotacion inicial de forma relativa a un Transform.
    /// </summary>
    public void ResetStartPoint(Transform relativeToTransform)
    {
        FindRigidbody();

        Transform t = _rb != null ? _rb.transform : transform;
        relativeTo = relativeToTransform;

        if (relativeTo != null)
        {
            _localStartPosition = relativeTo.InverseTransformPoint(t.position);
            _localStartRotation = Quaternion.Inverse(relativeTo.rotation) * t.rotation;
        }
        else
        {
            _startPosition = t.position;
            _startRotation = t.rotation;
        }
    }

    /// <summary>
    /// Actualiza la posicion y rotacion inicial con valores especificos.
    /// </summary>
    public void ResetStartPoint(Vector3 position, Quaternion rotation)
    {
        relativeTo = null;
        _startPosition = position;
        _startRotation = rotation;
    }

    /// <summary>
    /// Devuelve el objeto a su posicion y rotacion inicial, reseteando su fisica.
    /// </summary>
    public void Respawn()
    {
        // Forzar liberacion del objeto si el jugador lo esta agarrando para evitar bugs de Oculus VR
        var grabInteractable = GetComponentInChildren<Oculus.Interaction.Grabbable>();
        if (grabInteractable != null)
        {
            bool wasActive = grabInteractable.enabled;
            grabInteractable.enabled = false;
            grabInteractable.enabled = wasActive;
        }

        Vector3 targetPos = _startPosition;
        Quaternion targetRot = _startRotation;

        if (relativeTo != null)
        {
            targetPos = relativeTo.TransformPoint(_localStartPosition);
            targetRot = relativeTo.rotation * _localStartRotation;
            
            // Emparentar al mismo padre que el punto de referencia para que viaje con él (ej. la "Caja" del cajón)
            transform.SetParent(relativeTo.parent != null ? relativeTo.parent : relativeTo, true);
        }

        if (_rb != null)
        {
            // Solo detener velocidad si no es kinematic para evitar advertencias de Unity
            if (!_rb.isKinematic)
            {
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            _rb.position = targetPos;
            _rb.rotation = targetRot;
            _rb.transform.position = targetPos;
            _rb.transform.rotation = targetRot;
        }
        else
        {
            transform.position = targetPos;
            transform.rotation = targetRot;
        }

        Physics.SyncTransforms();
    }

    private void Update()
    {
        // Si el objeto está siendo agarrado por el jugador, no hacemos respawn automático
        var grabInteractable = GetComponentInChildren<Oculus.Interaction.Grabbable>();
        if (grabInteractable != null && grabInteractable.SelectingPointsCount > 0)
            return;

        Transform t = _rb != null ? _rb.transform : transform;
        if (t.position.y < 0.5f)
        {
            Debug.Log($"[RespawnPoint] {gameObject.name} (RB: {_rb?.name}) RESPAWNED: fell below Y threshold (Y: {t.position.y})");
            Respawn();
        }
    }
}
