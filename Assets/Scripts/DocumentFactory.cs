using UnityEngine;

public class DocumentFactory : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject daiPrefab;
    public GameObject passportPrefab;
    public GameObject workPassPrefab;
    public GameObject entryPermitPrefab;

    [Header("Current Instances (Debug)")]
    public GameObject currentDAI;
    public GameObject currentPassport;
    public GameObject currentWorkPass;
    public GameObject currentEntryPermit;
    
    // Rastreamos los hijos que podrían ser cambiados de padre por el Cajón
    private GameObject currentDAIVisual;
    private GameObject currentPassportVisual;
    private GameObject currentWorkPassVisual;
    private GameObject currentEntryPermitVisual;

    /// <summary>
    /// Instantiates fresh documents that the NPC has and returns their Transforms.
    /// </summary>
    public (Transform daiTransform, Transform passportTransform, Transform workPassTransform, Transform entryPermitTransform) SpawnDocuments(NPCData data)
    {
        ClearDocuments(); // Ensure previous are destroyed just in case

        if (data == null)
        {
            return (null, null, null, null);
        }

        if (data.hasIDCard && !data.forgotIDCard && daiPrefab != null)
        {
            currentDAI = Instantiate(daiPrefab);
            var grab = currentDAI.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentDAIVisual = grab.gameObject;
        }

        if (data.hasPassport && !data.forgotPassport && passportPrefab != null)
        {
            currentPassport = Instantiate(passportPrefab);
            var grab = currentPassport.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentPassportVisual = grab.gameObject;
        }

        if (data.hasWorkPass && !data.forgotWorkPass && workPassPrefab != null)
        {
            currentWorkPass = Instantiate(workPassPrefab);
            var grab = currentWorkPass.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentWorkPassVisual = grab.gameObject;
        }

        if (data.hasEntryPermit && !data.forgotEntryPermit && entryPermitPrefab != null)
        {
            currentEntryPermit = Instantiate(entryPermitPrefab);
            var grab = currentEntryPermit.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentEntryPermitVisual = grab.gameObject;
        }

        return (currentDAI != null ? currentDAI.transform : null, 
                currentPassport != null ? currentPassport.transform : null,
                currentWorkPass != null ? currentWorkPass.transform : null,
                currentEntryPermit != null ? currentEntryPermit.transform : null);
    }

    /// <summary>
    /// Destroys the current documents completely, clearing the desk.
    /// </summary>
    public void ClearDocuments()
    {
        // Destruir explícitamente los hijos visuales por si el cajón les cambió el parent
        if (currentDAIVisual != null) Destroy(currentDAIVisual);
        if (currentDAI != null) Destroy(currentDAI);

        if (currentPassportVisual != null) Destroy(currentPassportVisual);
        if (currentPassport != null) Destroy(currentPassport);

        if (currentWorkPassVisual != null) Destroy(currentWorkPassVisual);
        if (currentWorkPass != null) Destroy(currentWorkPass);

        if (currentEntryPermitVisual != null) Destroy(currentEntryPermitVisual);
        if (currentEntryPermit != null) Destroy(currentEntryPermit);

        currentDAI = null;
        currentDAIVisual = null;
        currentPassport = null;
        currentPassportVisual = null;
        currentWorkPass = null;
        currentWorkPassVisual = null;
        currentEntryPermit = null;
        currentEntryPermitVisual = null;
    }

    /// <summary>
    /// Spawns a document that was initially forgotten by the NPC.
    /// </summary>
    public Transform SpawnMissingDocument(NPCData data, string docType)
    {
        if (data == null) return null;

        if (docType == "DAI" && daiPrefab != null)
        {
            currentDAI = Instantiate(daiPrefab);
            var grab = currentDAI.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentDAIVisual = grab.gameObject;
            return currentDAI.transform;
        }

        if (docType == "Passport" && passportPrefab != null)
        {
            currentPassport = Instantiate(passportPrefab);
            var grab = currentPassport.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentPassportVisual = grab.gameObject;
            return currentPassport.transform;
        }

        if (docType == "WorkPass" && workPassPrefab != null)
        {
            currentWorkPass = Instantiate(workPassPrefab);
            var grab = currentWorkPass.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentWorkPassVisual = grab.gameObject;
            return currentWorkPass.transform;
        }

        if (docType == "EntryPermit" && entryPermitPrefab != null)
        {
            currentEntryPermit = Instantiate(entryPermitPrefab);
            var grab = currentEntryPermit.GetComponentInChildren<Oculus.Interaction.Grabbable>();
            if (grab != null) currentEntryPermitVisual = grab.gameObject;
            return currentEntryPermit.transform;
        }

        return null;
    }
}
