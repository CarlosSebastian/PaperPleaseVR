using UnityEngine;

/// <summary>
/// Hace que un cartel (texto) siga a un objeto (followTarget) manteniendose
/// a una altura fija encima de el, y que SIEMPRE mire hacia la camara del jugador
/// (billboard vertical), para que quede legible aunque el objeto se voltee o se mueva.
/// Ideal para un aviso constante anclado al libro de reglas.
/// </summary>
[DefaultExecutionOrder(1000)]
public class FollowBillboardTag : MonoBehaviour
{
    [Tooltip("Objeto al que sigue el cartel (ej: el libro de reglas).")]
    public Transform followTarget;

    [Tooltip("Desfase en el mundo respecto al objeto (por defecto, un poco por encima).")]
    public Vector3 worldOffset = new Vector3(0f, 0.28f, 0f);

    [Tooltip("Si es true, el cartel se mantiene vertical (no se inclina hacia arriba/abajo).")]
    public bool keepUpright = true;

    private Transform _cam;

    void LateUpdate()
    {
        // Seguir la posicion del objeto
        if (followTarget != null)
            transform.position = followTarget.position + worldOffset;

        // Mirar a la camara del jugador
        if (_cam == null && Camera.main != null)
            _cam = Camera.main.transform;
        if (_cam == null) return;

        Vector3 dir = transform.position - _cam.position;
        if (keepUpright) dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
    }
}
