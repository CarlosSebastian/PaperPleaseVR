using UnityEngine;
using Oculus.Interaction;

public class LidSnapper : MonoBehaviour
{
    [Header("Snapping Target")]
    public Transform baseTransform;
    public float snapDistance = 0.03f; // 3 cm snap distance

    [Header("Closed Offset (Relative to Base)")]
    public Vector3 snapLocalPosition = new Vector3(0f, 0.005f, 0f);
    public Vector3 snapLocalRotation = new Vector3(0f, 0f, 0f);

    private Grabbable grabbable;
    private Rigidbody rb;
    private bool isSnapped = false;

    void Start()
    {
        grabbable = GetComponent<Grabbable>();
        rb = GetComponent<Rigidbody>();

        if (baseTransform == null)
        {
            var baseGo = GameObject.Find("tinta_piso");
            if (baseGo != null) baseTransform = baseGo.transform;
        }
    }

    void Update()
    {
        if (baseTransform == null) return;

        // Check if the lid is currently grabbed
        bool isGrabbed = grabbable != null && grabbable.SelectingPointsCount > 0;

        if (isGrabbed)
        {
            if (isSnapped)
            {
                Unsnap();
            }
            return;
        }

        // Calculate closed world position and rotation
        Vector3 targetPos = baseTransform.TransformPoint(snapLocalPosition);
        Quaternion targetRot = baseTransform.rotation * Quaternion.Euler(snapLocalRotation);

        float distance = Vector3.Distance(transform.position, targetPos);

        if (distance <= snapDistance)
        {
            Snap(targetPos, targetRot);
        }
        else if (isSnapped)
        {
            // If physically pushed away while snapped, unsnap
            Unsnap();
        }
    }

    private void Snap(Vector3 targetPos, Quaternion targetRot)
    {
        transform.position = targetPos;
        transform.rotation = targetRot;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        isSnapped = true;
    }

    private void Unsnap()
    {
        isSnapped = false;
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }
}