using UnityEngine;

public class DrawerLimit : MonoBehaviour
{
    [Header("Drawer Limits (Absolute Local Z)")]
    public float minLocalZ = -0.16f;
    public float maxLocalZ = 0.41f;
    
    private Vector3 startLocalPos;
    private Quaternion startLocalRot;
    private Rigidbody rb;

    void Start()
    {
        // Force the starting position to be fully closed at runtime (maxLocalZ is closed)
        transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, maxLocalZ);

        startLocalPos = transform.localPosition;
        startLocalRot = transform.localRotation;
        rb = GetComponent<Rigidbody>();
        
        if (rb != null)
        {
            // Set kinematic so it acts as a solid unmoving wall for other objects.
            rb.isKinematic = true;
        }

        // Find the root booth container (Caseta_con_cajon_sep)
        Transform rootBooth = transform.parent;
        while (rootBooth != null && rootBooth.parent != null && rootBooth.name != "Caseta_con_cajon_sep")
        {
            rootBooth = rootBooth.parent;
        }

        if (rootBooth != null)
        {
            Collider[] drawerColliders = GetComponentsInChildren<Collider>(true);
            Collider[] boothColliders = rootBooth.GetComponentsInChildren<Collider>(true);

            foreach (Collider drawerCol in drawerColliders)
            {
                foreach (Collider boothCol in boothColliders)
                {
                    // Don't ignore collision with yourself/other parts of the drawer
                    if (boothCol.transform.IsChildOf(transform))
                        continue;

                    Physics.IgnoreCollision(drawerCol, boothCol, true);
                }
            }
        }
    }

    void LateUpdate()
    {
        Vector3 localPos = transform.localPosition;
        
        // Clamp the local Z coordinate directly
        localPos.z = Mathf.Clamp(localPos.z, minLocalZ, maxLocalZ);
        
        // Apply back and enforce rotation
        transform.localPosition = new Vector3(startLocalPos.x, startLocalPos.y, localPos.z);
        transform.localRotation = startLocalRot;
    }


/// <summary>
    /// Resets the drawer to its closed position (maxLocalZ). Call before spawning documents.
    /// </summary>
    public void ResetToClosedPosition()
    {
        Vector3 closedPos = new Vector3(startLocalPos.x, startLocalPos.y, maxLocalZ);
        transform.localPosition = closedPos;
        transform.localRotation = startLocalRot;

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = transform.position;
            rb.rotation = transform.rotation;
        }

        Physics.SyncTransforms();
    }
}