using UnityEngine;

public class InterrogationManager : MonoBehaviour
{
    public NPCManager npcManager;
    public SimpleDialogUI playerDialog;
    public SimpleDialogUI npcDialog;
    public InterrogationMenuUI interrogationMenu;

    private string[] successDialogs = {
        "Ah, mi error. Aquí está.",
        "Perdón, se me quedó en el bolsillo. Tome.",
        "Qué despistado soy, aquí lo tiene.",
        "Cierto, disculpe, se traspapeló. Aquí está.",
        "Lo siento mucho, aquí tiene el documento."
    };

    private string[] failDialogs = {
        "Se lo comió mi perro.",
        "Me lo robaron justo antes de entrar.",
        "¿Documento? Nadie me dijo que necesitaba uno.",
        "Lo dejé en la otra chaqueta, ¿no me puede dejar pasar así?",
        "Se me cayó por el inodoro esta mañana."
    };

    private string[] beginNPCDialogs = {
        "Aquí tiene los papeles",
        "Le entrego los documentos",
        "Un momento... Aqui está"
    };

    private bool isRequesting = false;

    private System.Collections.IEnumerator NPCGreetingSequence()
    {
        NPCData data = npcManager.currentNPC.npcData;
        if (data == null)
        {
            isRequesting = false;
            yield break;
        }

        string npcName = (string.IsNullOrEmpty(data.firstName) && string.IsNullOrEmpty(data.lastName))
                ? "Ciudadano"
            : $"{data.firstName} {data.lastName}".Trim();


        if (npcDialog != null) 
        {
            string frase = beginNPCDialogs[Random.Range(0, beginNPCDialogs.Length)];
            yield return npcDialog.ShowDialog($"[{npcName}] {frase}", 2.5f);
        }
    }

public void initialInteraction()
    {
        // Cerrar el menu de interrogacion al llegar un nuevo NPC (antes de que hable o entregue documentos)
        if (interrogationMenu != null) interrogationMenu.CloseMenu();

        if (npcManager != null && npcManager.currentNPC != null)
            StartCoroutine(NPCGreetingSequence());
    }

    public void OnRequestMissingDocuments()
    {
        Debug.LogWarning("[InterrogationManager] OnRequestMissingDocuments is deprecated. Use OnRequestSpecificDocument.");
        if (npcManager != null && npcManager.currentNPC != null && npcManager.currentNPC.npcData != null)
        {
            NPCData data = npcManager.currentNPC.npcData;
            if (!data.hasPassport || data.forgotPassport) OnRequestSpecificDocument("Passport");
            else if (!data.hasIDCard || data.forgotIDCard) OnRequestSpecificDocument("DAI");
            else if (data.hasWorkPass && data.forgotWorkPass) OnRequestSpecificDocument("WorkPass");
            else if (data.hasEntryPermit && data.forgotEntryPermit) OnRequestSpecificDocument("EntryPermit");
            else OnRequestSpecificDocument("Passport"); // fallback default
        }
    }

    public void OnRequestSpecificDocument(string docType)
    {
        if (isRequesting) return;
        StartCoroutine(RequestSpecificDocRoutine(docType));
    }

    private System.Collections.IEnumerator RequestSpecificDocRoutine(string docType)
    {
        isRequesting = true;

        if (npcManager == null || npcManager.currentNPC == null)
        {
            Debug.LogWarning("[Interrogation] No hay NPC en la ventanilla.");
            isRequesting = false;
            yield break;
        }

        NPCData data = npcManager.currentNPC.npcData;
        if (data == null) 
        {
            isRequesting = false;
            yield break;
        }

        string npcName = (string.IsNullOrEmpty(data.firstName) && string.IsNullOrEmpty(data.lastName)) 
            ? "Ciudadano" 
            : $"{data.firstName} {data.lastName}".Trim();

        string docNameSpanish = "";
        bool alreadyDelivered = false;
        bool forgotIt = false;
        bool hasIt = false;
        bool canProvide = !data.illegalImmigrant;

        if (docType == "Passport")
        {
            docNameSpanish = "pasaporte";
            hasIt = data.hasPassport;
            forgotIt = data.forgotPassport;
            alreadyDelivered = data.hasPassport && !data.forgotPassport;
        }
        else if (docType == "DAI")
        {
            docNameSpanish = "DAI";
            hasIt = data.hasIDCard;
            forgotIt = data.forgotIDCard;
            alreadyDelivered = data.hasIDCard && !data.forgotIDCard;
        }
        else if (docType == "WorkPass")
        {
            docNameSpanish = "permiso de trabajo";
            hasIt = data.hasWorkPass;
            forgotIt = data.forgotWorkPass;
            alreadyDelivered = data.hasWorkPass && !data.forgotWorkPass;
        }
        else if (docType == "EntryPermit")
        {
            docNameSpanish = "permiso de entrada";
            hasIt = data.hasEntryPermit;
            forgotIt = data.forgotEntryPermit;
            alreadyDelivered = data.hasEntryPermit && !data.forgotEntryPermit;
        }

        // 1. Decir la frase del inspector
        if (playerDialog != null)
            yield return playerDialog.ShowDialog($"[Tú] ¿Me das tu {docNameSpanish}?", 2.5f);
        else
            yield return new WaitForSeconds(3.0f);

        // 2. Evaluar estados del documento
        if (alreadyDelivered)
        {
            if (npcDialog != null)
                yield return npcDialog.ShowDialog($"[{npcName}] Ya se lo entregué, inspector.", 3.0f);
        }
        else if (hasIt && forgotIt)
        {
            if (canProvide)
            {
                string msg = successDialogs[Random.Range(0, successDialogs.Length)];
                
                if (docType == "Passport") 
                { 
                    data.forgotPassport = false; 
                    data.hasPassport = true;
                }
                else if (docType == "DAI") 
                { 
                    data.forgotIDCard = false; 
                    data.hasIDCard = true;
                }
                else if (docType == "WorkPass") 
                { 
                    data.forgotWorkPass = false; 
                    data.hasWorkPass = true;
                }
                else if (docType == "EntryPermit") 
                { 
                    data.forgotEntryPermit = false; 
                    data.hasEntryPermit = true;
                }

                if (npcManager.documentFactory != null)
                {
                    Transform docTransform = npcManager.documentFactory.SpawnMissingDocument(data, docType);
                    if (docTransform != null)
                    {
                        Vector3 offset = Vector3.zero;
                        if (docType == "Passport") offset = npcManager.passportDropOffset;
                        else if (docType == "DAI") offset = npcManager.daiDropOffset;
                        else if (docType == "WorkPass") offset = npcManager.workPassDropOffset;
                        else if (docType == "EntryPermit") offset = npcManager.entryPermitDropOffset;

                        npcManager.TeleportDocument(docTransform, offset);
                        UpdateDynamicDocumentView(docType, data);
                    }
                }
                
                if (npcDialog != null) 
                    yield return npcDialog.ShowDialog($"[{npcName}] {msg}", 3.5f);
            }
            else
            {
                string msg = failDialogs[Random.Range(0, failDialogs.Length)];
                if (npcDialog != null) 
                    yield return npcDialog.ShowDialog($"[{npcName}] {msg}", 3.5f);
            }
        }
        else
        {
            if (npcDialog != null)
                yield return npcDialog.ShowDialog($"[{npcName}] No tengo ese documento.", 3.0f);
        }

        isRequesting = false;
    }

    private void UpdateDynamicDocumentView(string docType, NPCData data)
    {
        if (docType == "Passport")
        {
            DynamicPassport passport = FindObjectOfType<DynamicPassport>();
            if (passport != null) passport.UpdatePassport(data.passport);
        }
        else if (docType == "DAI")
        {
            DynamicDAI dai = FindObjectOfType<DynamicDAI>();
            if (dai != null) dai.UpdateDAI(data);
        }
        else if (docType == "WorkPass")
        {
            DynamicWorkPass workPass = FindObjectOfType<DynamicWorkPass>();
            if (workPass != null) workPass.UpdateWorkPass(data);
        }
        else if (docType == "EntryPermit")
        {
            DynamicEntryPermit entryPermit = FindObjectOfType<DynamicEntryPermit>();
            if (entryPermit != null) entryPermit.UpdateEntryPermit(data);
        }
    }

    public void OnFindInconsistencies()
    {
        if (interrogationMenu != null)
        {
            interrogationMenu.ToggleMainMenu();
        }
        else
        {
            Debug.LogWarning("InterrogationMenuUI no está asignado.");
        }
    }
}
