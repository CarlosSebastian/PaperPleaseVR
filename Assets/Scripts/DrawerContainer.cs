using UnityEngine;
using System.Collections.Generic;

public class DrawerContainer : MonoBehaviour
{
    [Header("Anchoring Settings")]
    [Tooltip("The root drawer transform (Cajon)")]
    public Transform attachTo; 

    // The explicit floor of the drawer used for bounds checking
    private Transform drawerFloor;

    private class AnchorData
    {
        public Vector3 localPosition;
        public Quaternion localRotation;
    }

    // Tracks documents that are currently locked to the drawer
    private Dictionary<Rigidbody, AnchorData> anchors = new Dictionary<Rigidbody, AnchorData>();

    void Start()
    {
        if (attachTo == null) 
        {
            GameObject cajon = GameObject.Find("Cajon");
            if (cajon != null) attachTo = cajon.transform;
            else attachTo = transform.parent;
        }
        if (attachTo == null) return;

        // Find the specific floor as requested by the user
        Transform[] allTransforms = attachTo.GetComponentsInChildren<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t.name == "cajon_doble_agarradera.002")
            {
                drawerFloor = t;
                break;
            }
        }
    }

    void FixedUpdate()
    {
        if (attachTo == null || drawerFloor == null) return;

        DocumentFactory docFactory = FindObjectOfType<DocumentFactory>();
        if (docFactory != null)
        {
            ProcessDocument(docFactory.currentDAI);
            ProcessDocument(docFactory.currentPassport);
            ProcessDocument(docFactory.currentWorkPass);
            ProcessDocument(docFactory.currentEntryPermit);
        }
    }
    
    private void ProcessDocument(GameObject doc)
    {
        if (doc == null) return;

        Rigidbody rb = doc.GetComponentInChildren<Rigidbody>();
        if (rb == null) return;

        // If the document is being held by the VR player, it is made kinematic by Meta XR.
        // We MUST break the anchor so the player can lift it freely.
        if (rb.isKinematic)
        {
            if (anchors.ContainsKey(rb)) anchors.Remove(rb);
            return;
        }

        // Is the document physically resting near the floor of the drawer?
        float yDiff = rb.position.y - drawerFloor.position.y;
        bool isRestingOnFloor = yDiff >= -0.05f && yDiff <= 0.20f;
        
        // Ensure it's roughly within the X/Z bounds of the drawer (approx 0.6 units radius from center)
        Vector2 docXZ = new Vector2(rb.position.x, rb.position.z);
        Vector2 floorXZ = new Vector2(drawerFloor.position.x, drawerFloor.position.z);
        bool isInsideBounds = Vector2.Distance(docXZ, floorXZ) < 0.6f;

        if (isRestingOnFloor && isInsideBounds)
        {
            if (!anchors.ContainsKey(rb))
            {
                // Only create the anchor if the document has settled (velocity is very low)
                // This prevents snapping while it is falling into the drawer.
                if (rb.velocity.sqrMagnitude < 0.05f)
                {
                    anchors[rb] = new AnchorData
                    {
                        localPosition = attachTo.InverseTransformPoint(rb.position),
                        localRotation = Quaternion.Inverse(attachTo.rotation) * rb.rotation
                    };
                }
            }
            else
            {
                // IT IS ANCHORED! Lock its position and rotation to perfectly track the drawer.
                AnchorData data = anchors[rb];
                
                // MovePosition safely teleports the rigidbodies without clipping them through walls
                rb.MovePosition(attachTo.TransformPoint(data.localPosition));
                rb.MoveRotation(attachTo.rotation * data.localRotation);
                
                // Force velocity to zero to kill any sliding/rolling/bouncing physics!
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            // If it was pushed out, fell out, or otherwise escaped bounds, break the anchor
            if (anchors.ContainsKey(rb))
            {
                anchors.Remove(rb);
                if (rb.IsSleeping()) rb.WakeUp();
            }
        }
    }
}
