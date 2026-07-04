using UnityEngine;
using Oculus.Interaction;

public class FreezeRigidbodyWhenReleased : MonoBehaviour
{
    [Header("Parenting al contenedor")]
    [Tooltip("Si al asentarse el objeto esta dentro del contenedor (cajon), se hace hijo de el para viajar con el al cerrar/abrir.")]
    public bool parentToContainerWhenSettled = true;

    [Tooltip("Nombre del objeto contenedor (la 'Caja' del cajon). Se busca una vez al iniciar.")]
    public string containerName = "Caja";

    [Tooltip("Margen vertical extra (m) por encima de las paredes para seguir considerando que esta 'dentro'. Sube esto si el DAI sobresale del cajon.")]
    public float verticalMargin = 0.15f;

    private Grabbable grabbable;
    private Rigidbody rb;
    private bool wasGrabbed = false;
    private float releaseTime = 0f;
    private bool isFreezing = false;
    private Transform originalParent;

    private Transform container;       // la Caja
    private Bounds containerLocalBounds; // volumen interno en espacio local de la Caja
    private bool hasContainer = false;

    void Start()
    {
        grabbable = GetComponent<Grabbable>();
        rb = GetComponent<Rigidbody>();
        originalParent = transform.parent;
        if (rb != null) rb.isKinematic = true;

        FindContainer();
    }

    void FindContainer()
    {
        if (string.IsNullOrEmpty(containerName)) return;
        GameObject[] all = UnityEngine.Object.FindObjectsOfType<GameObject>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == containerName)
            {
                container = all[i].transform;
                break;
            }
        }
        if (container == null) return;

        // Calcular el volumen del contenedor a partir de los colliders de sus paredes,
        // en el espacio LOCAL de la Caja (asi sigue siendo valido cuando el cajon se mueve).
        Collider[] walls = container.GetComponentsInChildren<Collider>(true);
        bool init = false;
        Bounds b = new Bounds();
        for (int i = 0; i < walls.Length; i++)
        {
            // 8 esquinas del bounds mundial de cada pared -> a local de la Caja
            Bounds wb = walls[i].bounds;
            Vector3[] corners = new Vector3[8];
            Vector3 mn = wb.min; Vector3 mx = wb.max;
            corners[0] = new Vector3(mn.x, mn.y, mn.z);
            corners[1] = new Vector3(mx.x, mn.y, mn.z);
            corners[2] = new Vector3(mn.x, mx.y, mn.z);
            corners[3] = new Vector3(mn.x, mn.y, mx.z);
            corners[4] = new Vector3(mx.x, mx.y, mn.z);
            corners[5] = new Vector3(mx.x, mn.y, mx.z);
            corners[6] = new Vector3(mn.x, mx.y, mx.z);
            corners[7] = new Vector3(mx.x, mx.y, mx.z);
            for (int c = 0; c < 8; c++)
            {
                Vector3 local = container.InverseTransformPoint(corners[c]);
                if (!init) { b = new Bounds(local, Vector3.zero); init = true; }
                else b.Encapsulate(local);
            }
        }
        if (init)
        {
            containerLocalBounds = b;
            hasContainer = true;
        }
    }

    bool IsInsideContainer()
    {
        if (!hasContainer) return false;
        Vector3 local = container.InverseTransformPoint(transform.position);
        Bounds b = containerLocalBounds;
        // Expandir el tope hacia arriba con el margen, para tolerar que el DAI sobresalga un poco.
        if (local.x < b.min.x || local.x > b.max.x) return false;
        if (local.z < b.min.z || local.z > b.max.z) return false;
        if (local.y < b.min.y - 0.02f || local.y > b.max.y + verticalMargin) return false;
        return true;
    }

    void Update()
    {
        if (grabbable == null || rb == null) return;

        bool isGrabbed = grabbable.SelectingPointsCount > 0;

        if (isGrabbed)
        {
            wasGrabbed = true;
            isFreezing = false;
            rb.isKinematic = false;

            if (parentToContainerWhenSettled && transform.parent != originalParent)
                transform.SetParent(originalParent, true);
        }
        else if (wasGrabbed)
        {
            wasGrabbed = false;
            releaseTime = Time.time;
            isFreezing = true;
        }

        if (isFreezing)
        {
            rb.isKinematic = false;
            float elapsed = Time.time - releaseTime;

            bool isIntersecting = CheckIntersection();
            if (!isIntersecting && ((elapsed > 0.5f && rb.velocity.sqrMagnitude < 0.01f) || elapsed > 2.0f))
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                isFreezing = false;

                // Si quedo DENTRO del volumen de la Caja, emparentarse para viajar con el cajon.
                if (parentToContainerWhenSettled && IsInsideContainer())
                    transform.SetParent(container, true);
            }
        }
    }

    private bool CheckIntersection()
    {
        BoxCollider box = GetComponentInChildren<BoxCollider>();
        if (box == null) return false;

        Vector3 center = box.transform.TransformPoint(box.center);
        Vector3 halfExtents = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f;
        halfExtents.x = Mathf.Max(0.001f, halfExtents.x - 0.002f);
        halfExtents.y = Mathf.Max(0.001f, halfExtents.y - 0.002f);
        halfExtents.z = Mathf.Max(0.001f, halfExtents.z - 0.002f);

        Collider[] overlaps = Physics.OverlapBox(center, halfExtents, box.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        foreach (var other in overlaps)
        {
            if (other.gameObject == gameObject || other.transform.IsChildOf(transform) || other.isTrigger)
                continue;
            return true;
        }
        return false;
    }
}
