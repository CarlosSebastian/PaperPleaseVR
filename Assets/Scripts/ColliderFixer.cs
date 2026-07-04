using UnityEngine;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using System.Collections;
using System.Collections.Generic;

public class ColliderFixer : MonoBehaviour
{
    public HandGrabInteractable hGrab;
    public GrabInteractable grab;
    public List<Collider> explicitColliders;

    IEnumerator Start()
    {
        yield return null; // Wait 1 frame for Oculus Interactables to finish Start()
        
        if (hGrab != null)
        {
            var type = hGrab.GetType();
            System.Reflection.FieldInfo collF = null;
            while(type != null) {
                collF = type.GetField("<Colliders>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (collF != null) break;
                type = type.BaseType;
            }
            if (collF != null)
            {
                collF.SetValue(hGrab, explicitColliders.ToArray());
            }
        }
        
        if (grab != null)
        {
            var type = grab.GetType();
            System.Reflection.FieldInfo collF = null;
            while(type != null) {
                collF = type.GetField("_colliders", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (collF != null) break;
                type = type.BaseType;
            }
            if (collF != null)
            {
                collF.SetValue(grab, explicitColliders.ToArray());
            }
        }
    }
}