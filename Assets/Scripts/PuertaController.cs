using UnityEngine;

public class PuertaController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Offset applied to the starting local position when the door is open.")]
    public Vector3 openLocalOffset = new Vector3(0f, 0f, 6.24f);
    
    [Tooltip("Speed at which the door opens and closes.")]
    public float speed = 2f;

    private Vector3 closedLocalPos;
    private Vector3 targetLocalPos;

    void Start()
    {
        closedLocalPos = transform.localPosition;
        targetLocalPos = closedLocalPos;
    }

    void Update()
    {
        // Smoothly interpolate towards the target position
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetLocalPos, speed * Time.deltaTime);
    }

    [ContextMenu("Open")]
    public void Open()
    {
        targetLocalPos = closedLocalPos + openLocalOffset;
        Debug.Log("[PuertaController] Opening door. Target local position: " + targetLocalPos);
    }

    [ContextMenu("Close")]
    public void Close()
    {
        targetLocalPos = closedLocalPos;
        Debug.Log("[PuertaController] Closing door. Target local position: " + targetLocalPos);
    }
}
