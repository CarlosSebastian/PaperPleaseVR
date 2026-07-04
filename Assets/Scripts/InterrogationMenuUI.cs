using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;

public class InterrogationMenuUI : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public enum MenuMode { MainMenu, Inspector, RequestSubMenu }
    public MenuMode currentMode = MenuMode.MainMenu;

    public UnityEngine.UI.VerticalLayoutGroup rootLayout;
    public Transform buttonContainer;
    public InterrogationManager interrogationManager;
    
    public Button closeButton;
    public Button inspectButton;
    public TextMeshProUGUI statusText;
    
    public Color normalColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
    public Color selectedColor = new Color(0.2f, 0.8f, 0.2f, 0.9f);

    private List<string> selectedDocuments = new List<string>();
    private Dictionary<string, Button> docButtons = new Dictionary<string, Button>();
    public Button backButton;

    private bool isComparingFields = false;
    private string selectedFieldLeft = null;
    private string selectedFieldRight = null;
    private Dictionary<string, Button> fieldButtonsLeft = new Dictionary<string, Button>();
    private Dictionary<string, Button> fieldButtonsRight = new Dictionary<string, Button>();

    private string selectedRequestDocType = null; // Tipo de documento seleccionado en el submenú de reclamación

    void Start()
    {
        isComparingFields = false;
        selectedFieldLeft = null;
        selectedFieldRight = null;
        selectedRequestDocType = null;

        SetupOculusInteractionComponents();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        if (closeButton != null) 
        {
            closeButton.onClick.AddListener(CloseMenu);
        }
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackToMainMenuClicked);
        }
        if (inspectButton != null) 
        {
            inspectButton.onClick.AddListener(OnInspectClicked);
        }
    }

    private void AddTouchComponents(GameObject go, Vector3 size)
    {
        if (go.GetComponent<BoxCollider>() == null)
        {
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
        }
        if (go.GetComponent<TouchButton>() == null)
        {
            TouchButton tb = go.AddComponent<TouchButton>();
            tb.targetButton = go.GetComponent<Button>();
        }
    }

    private void SetInspectButtonText(string text)
    {
        if (inspectButton != null)
        {
            var tmp = inspectButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = text;
        }
    }

    [ContextMenu("Simular Clic en Cerrar (X)")]
    public void CloseMenu()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        var mic = FindObjectOfType<MicrophoneController>();
        if (mic != null) mic.SetState(false);
    }

    public void OpenMainMenu()
    {
        currentMode = MenuMode.MainMenu;
        isComparingFields = false;
        selectedFieldLeft = null;
        selectedFieldRight = null;
        selectedRequestDocType = null;
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
        RefreshMenu();
        var mic = FindObjectOfType<MicrophoneController>();
        if (mic != null) mic.SetState(true);
    }

    public void ToggleMainMenu()
    {
        if (canvasGroup == null) return;
        
        if (canvasGroup.alpha > 0)
        {
            CloseMenu();
        }
        else
        {
            OpenMainMenu();
        }
    }

    public void RefreshMenu()
    {
        if (rootLayout != null) rootLayout.childAlignment = TextAnchor.UpperCenter;

        if (buttonContainer != null) buttonContainer.gameObject.SetActive(true);
        if (closeButton != null) closeButton.gameObject.SetActive(true);
        
        // Mostrar o ocultar el botón Atrás del Header según el modo actual
        if (backButton != null) backButton.gameObject.SetActive(currentMode != MenuMode.MainMenu);
        
        // El botón de inspeccionar pertenece al modo inspector y al modo de pedir documento
        if (inspectButton != null)
        {
            inspectButton.gameObject.SetActive(currentMode == MenuMode.Inspector || currentMode == MenuMode.RequestSubMenu);
            if (currentMode == MenuMode.Inspector)
            {
                SetInspectButtonText("Inspeccionar");
            }
            else if (currentMode == MenuMode.RequestSubMenu)
            {
                SetInspectButtonText("Pedir");
            }
        }

        // Limpiar botones anteriores
        foreach (Transform child in buttonContainer)
        {
            Destroy(child.gameObject);
        }
        docButtons.Clear();
        if (!isComparingFields)
        {
            selectedDocuments.Clear();
        }

        if (statusText != null) 
        {
            statusText.text = "";
            RectTransform rt = statusText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, 0.25f);
            rt.anchorMax = new Vector2(0.9f, 0.45f);
        }
        if (inspectButton != null) inspectButton.interactable = false;

        if (interrogationManager == null || interrogationManager.npcManager == null || interrogationManager.npcManager.currentNPC == null)
            return;

        if (currentMode == MenuMode.MainMenu)
        {
            CreateMainMenuButtons();
        }
        else if (currentMode == MenuMode.Inspector)
        {
            if (isComparingFields)
            {
                CreateFieldsComparisonView();
            }
            else
            {
                CreateInspectorButtons();
            }
        }
        else if (currentMode == MenuMode.RequestSubMenu)
        {
            CreateRequestSubMenuButtons();
        }
    }

    private void CreateMainMenuButtons()
    {
        CreateGenericButton("Pedir documento", new Color(0.8f, 0.5f, 0.2f, 1f), OnPedirDocumentoClicked);
        CreateGenericButton("Modo Inspector", new Color(0.2f, 0.5f, 0.8f, 1f), OnInspectorModeClicked);
    }

    private void OnPedirDocumentoClicked()
    {
        currentMode = MenuMode.RequestSubMenu;
        selectedRequestDocType = null;
        RefreshMenu();
    }

    private void CreateRequestSubMenuButtons()
    {
        CreateRequestDocButton("Pedir Pasaporte", "Passport");
        CreateRequestDocButton("Pedir DAI", "DAI");
        CreateRequestDocButton("Pedir Permiso de Trabajo", "WorkPass");
        CreateRequestDocButton("Pedir Permiso de Entrada", "EntryPermit");

        if (inspectButton != null)
        {
            inspectButton.interactable = !string.IsNullOrEmpty(selectedRequestDocType);
        }
    }

    private void CreateRequestDocButton(string labelText, string docType)
    {
        GameObject btnObj = new GameObject("BtnRequest_" + docType, typeof(RectTransform));
        btnObj.transform.SetParent(buttonContainer, false);
        
        UnityEngine.UI.LayoutElement le = btnObj.AddComponent<UnityEngine.UI.LayoutElement>();
        le.minHeight = 0.08f;

        Image img = btnObj.AddComponent<Image>();
        Color orangeColor = new Color(0.8f, 0.5f, 0.2f, 1f);
        img.color = (selectedRequestDocType == docType) ? selectedColor : orangeColor;
        
        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => OnRequestDocClicked(docType));

        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(btnObj.transform, false);
        
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 0.04f;
        tmp.fontStyle = FontStyles.Bold;
        
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(0f, 0.08f);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(0.01f, 0.01f);
        textRect.offsetMax = new Vector2(-0.01f, -0.01f);

        docButtons[docType] = btn;
    }

    private void OnRequestDocClicked(string docType)
    {
        if (selectedRequestDocType == docType)
        {
            // Deseleccionar
            selectedRequestDocType = null;
            if (docButtons.ContainsKey(docType))
            {
                docButtons[docType].GetComponent<Image>().color = new Color(0.8f, 0.5f, 0.2f, 1f);
            }
        }
        else
        {
            // Deseleccionar el anterior si lo había
            if (!string.IsNullOrEmpty(selectedRequestDocType))
            {
                string old = selectedRequestDocType;
                if (docButtons.ContainsKey(old))
                {
                    docButtons[old].GetComponent<Image>().color = new Color(0.8f, 0.5f, 0.2f, 1f);
                }
            }

            // Seleccionar el nuevo
            selectedRequestDocType = docType;
            if (docButtons.ContainsKey(docType))
            {
                docButtons[docType].GetComponent<Image>().color = selectedColor;
            }
        }

        if (inspectButton != null)
        {
            inspectButton.interactable = !string.IsNullOrEmpty(selectedRequestDocType);
        }
    }

    private void OnRequestDocSpecificClicked(string docType)
    {
        CloseMenu();
        selectedRequestDocType = null;
        if (interrogationManager != null)
        {
            interrogationManager.OnRequestSpecificDocument(docType);
        }
    }

    private void OnBackToMainMenuClicked()
    {
        if (currentMode == MenuMode.Inspector && isComparingFields)
        {
            isComparingFields = false;
            selectedFieldLeft = null;
            selectedFieldRight = null;
            RefreshMenu();
        }
        else
        {
            currentMode = MenuMode.MainMenu;
            isComparingFields = false;
            selectedFieldLeft = null;
            selectedFieldRight = null;
            selectedRequestDocType = null;
            RefreshMenu();
        }
    }

    private void CreateInspectorButtons()
    {
        NPCData data = interrogationManager.npcManager.currentNPC.npcData;
        if (data == null) return;

        // Comprobar qué documentos ha entregado el NPC actualmente
        if (data.hasPassport && !data.forgotPassport) CreateDocumentButton("Pasaporte");
        if (data.hasIDCard && !data.forgotIDCard) CreateDocumentButton("DAI");
        if (data.hasEntryPermit) CreateDocumentButton("Permiso de Entrada");
        if (data.hasWorkPass) CreateDocumentButton("Permiso de Trabajo");

        // Siempre inyectar las tres opciones estáticas adicionales
        CreateDocumentButton("Calendario");
        CreateDocumentButton("NPC");
        CreateDocumentButton("Reglamento");

        // Las opciones ya seleccionadas previamente se colorean adecuadamente (en caso de redibujo).
        foreach (string doc in selectedDocuments)
        {
            if (docButtons.ContainsKey(doc))
            {
                docButtons[doc].GetComponent<Image>().color = selectedColor;
            }
        }
    }

    private void CreateGenericButton(string textStr, Color bgColor, UnityEngine.Events.UnityAction action)
    {
        GameObject btnObj = new GameObject("MenuBtn_" + textStr, typeof(RectTransform));
        btnObj.transform.SetParent(buttonContainer, false);
        
        UnityEngine.UI.LayoutElement le = btnObj.AddComponent<UnityEngine.UI.LayoutElement>();
        le.minHeight = 0.08f;

        UnityEngine.UI.Image img = btnObj.AddComponent<UnityEngine.UI.Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => StartCoroutine(ButtonFlashRoutine(img, action)));

        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = textStr;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 0.04f;
        tmp.fontStyle = FontStyles.Bold;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(0.01f, 0.01f); // Padding
        textRect.offsetMax = new Vector2(-0.01f, -0.01f);

    }

    private System.Collections.IEnumerator ButtonFlashRoutine(UnityEngine.UI.Image img, UnityEngine.Events.UnityAction action)
    {
        img.color = selectedColor;
        yield return new WaitForSeconds(0.2f);
        action.Invoke();
    }

    private void CreateDocumentButton(string docName)
    {
        GameObject btnObj = new GameObject("Btn_" + docName, typeof(RectTransform));
        btnObj.transform.SetParent(buttonContainer, false);
        
        UnityEngine.UI.LayoutElement le = btnObj.AddComponent<UnityEngine.UI.LayoutElement>();
        le.minHeight = 0.08f; // Reducido para encajar mejor en la lista

        // Añadir Image para que sea clickeable
        Image img = btnObj.AddComponent<Image>();
        img.color = normalColor;
        
        // Añadir Button nativo de Unity UI
        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => OnDocumentClicked(docName));

        // Añadir Texto
        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(btnObj.transform, false);
        
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = docName;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 0.04f; // Fuente reducida
        
        // Ajustar RectTransforms
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(0f, 0.08f); // Width lo controla el LayoutGroup

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(0.01f, 0.01f); // Padding
        textRect.offsetMax = new Vector2(-0.01f, -0.01f);

        docButtons[docName] = btn;
    }

    private void OnDocumentClicked(string docName)
    {
        if (selectedDocuments.Contains(docName))
        {
            // Deseleccionar
            selectedDocuments.Remove(docName);
            if (docButtons.ContainsKey(docName))
            {
                docButtons[docName].GetComponent<Image>().color = normalColor;
            }
        }
        else
        {
            // Si ya hay 2 seleccionados, deseleccionamos el primero (el más antiguo)
            if (selectedDocuments.Count >= 2)
            {
                string oldest = selectedDocuments[0];
                selectedDocuments.RemoveAt(0);
                if (docButtons.ContainsKey(oldest))
                {
                    docButtons[oldest].GetComponent<Image>().color = normalColor;
                }
            }

            // Seleccionar el nuevo
            selectedDocuments.Add(docName);
            if (docButtons.ContainsKey(docName))
            {
                docButtons[docName].GetComponent<Image>().color = selectedColor;
            }
        }

        if (inspectButton != null) inspectButton.interactable = (selectedDocuments.Count == 2);
        if (statusText != null) statusText.text = ""; // clear previous messages
    }

    private void OnRequestDocsClicked()
    {
        CloseMenu();
        if (interrogationManager != null)
        {
            interrogationManager.OnRequestMissingDocuments();
        }
    }

    private void OnInspectorModeClicked()
    {
        currentMode = MenuMode.Inspector;
        isComparingFields = false;
        RefreshMenu();
    }

    [ContextMenu("Simular Clic en Inspeccionar")]
    private void OnInspectClicked()
    {
        if (currentMode == MenuMode.RequestSubMenu)
        {
            if (!string.IsNullOrEmpty(selectedRequestDocType))
            {
                OnRequestDocSpecificClicked(selectedRequestDocType);
            }
        }
        else if (currentMode == MenuMode.Inspector)
        {
            if (!isComparingFields)
            {
                if (selectedDocuments.Count == 2)
                {
                    isComparingFields = true;
                    selectedFieldLeft = null;
                    selectedFieldRight = null;
                    RefreshMenu();
                }
            }
            else
            {
                if (selectedDocuments.Count != 2 || string.IsNullOrEmpty(selectedFieldLeft) || string.IsNullOrEmpty(selectedFieldRight)) return;
                StartCoroutine(AnalyzeRoutine());
            }
        }
    }

    private System.Collections.IEnumerator AnalyzeRoutine()
    {
        if (rootLayout != null) rootLayout.childAlignment = TextAnchor.MiddleCenter;

        if (inspectButton != null) inspectButton.interactable = false;
        if (backButton != null) backButton.interactable = false;
        if (closeButton != null) closeButton.interactable = false;

        foreach (var kvp in fieldButtonsLeft) kvp.Value.interactable = false;
        foreach (var kvp in fieldButtonsRight) kvp.Value.interactable = false;
        
        string[] dots = { "Analizando.", "Analizando..", "Analizando..." };
        for (int i = 0; i < 4; i++)
        {
            if (statusText != null)
            {
                statusText.color = Color.yellow;
                statusText.text = dots[i % dots.Length];
            }
            yield return new WaitForSeconds(0.5f);
        }

        PerformCrossCorrelation();
        
        if (inspectButton != null) inspectButton.interactable = true;
        if (backButton != null) backButton.interactable = true;
        if (closeButton != null) closeButton.interactable = true;

        foreach (var kvp in fieldButtonsLeft) kvp.Value.interactable = true;
        foreach (var kvp in fieldButtonsRight) kvp.Value.interactable = true;
    }

    private void PerformCrossCorrelation()
    {
        if (interrogationManager == null || interrogationManager.npcManager == null || interrogationManager.npcManager.currentNPC == null) return;
        NPCData data = interrogationManager.npcManager.currentNPC.npcData;

        if (selectedDocuments.Count != 2 || string.IsNullOrEmpty(selectedFieldLeft) || string.IsNullOrEmpty(selectedFieldRight)) return;

        string docA = selectedDocuments[0];
        string docB = selectedDocuments[1];

        string valA = GetFieldValue(docA, selectedFieldLeft, data);
        string valB = GetFieldValue(docB, selectedFieldRight, data);

        bool isComparable = false;
        bool hasDiscrepancy = false;

        string categoryA = GetFieldCategory(docA, selectedFieldLeft);
        string categoryB = GetFieldCategory(docB, selectedFieldRight);

        if (categoryA == categoryB && !string.IsNullOrEmpty(categoryA))
        {
            isComparable = true;

            // Lógica específica por categoría
            if (categoryA == "Expiración")
            {
                // Expiración solo es comparable si uno de los elementos es el Calendario
                if (docA != "Calendario" && docB != "Calendario")
                {
                    isComparable = false;
                }
                else
                {
                    System.DateTime dateA;
                    System.DateTime dateB;
                    bool parsedA = System.DateTime.TryParseExact(valA, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dateA);
                    bool parsedB = System.DateTime.TryParseExact(valB, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dateB);

                    if (parsedA && parsedB)
                    {
                        hasDiscrepancy = (docA == "Calendario") ? (dateB < dateA) : (dateA < dateB);
                    }
                    else
                    {
                        hasDiscrepancy = (valA.Trim().ToLower() != valB.Trim().ToLower());
                    }
                }
            }
            else if (categoryA == "Foto")
            {
                Sprite spriteA = null;
                Sprite spriteB = null;

                if (docA == "Pasaporte" && data.hasPassport) spriteA = data.passport.photo;
                else if (docA == "DAI" && data.hasIDCard) spriteA = data.idCard.photo;
                else if (docA == "NPC") spriteA = data.photo;

                if (docB == "Pasaporte" && data.hasPassport) spriteB = data.passport.photo;
                else if (docB == "DAI" && data.hasIDCard) spriteB = data.idCard.photo;
                else if (docB == "NPC") spriteB = data.photo;

                if (spriteA != null && spriteB != null)
                {
                    hasDiscrepancy = (spriteA != spriteB);
                }
                else
                {
                    hasDiscrepancy = true;
                }
            }
            else if (categoryA == "Sexo" || categoryA == "Peso" || categoryA == "Altura")
            {
                // Las comparaciones contra el NPC siempre coinciden
                hasDiscrepancy = false;
            }
            else if (categoryA == "Nacionalidad" || categoryA == "Ciudad Exp.")
            {
                // Las comparaciones contra el Reglamento siempre coinciden
                hasDiscrepancy = false;
            }
            else
            {
                hasDiscrepancy = (valA.Trim().ToLower() != valB.Trim().ToLower());
            }
        }

        if (statusText != null)
        {
            if (!isComparable)
            {
                statusText.color = new Color(1f, 0.6f, 0f);
                statusText.text = "Datos no comparables.";
            }
            else if (hasDiscrepancy)
            {
                statusText.color = Color.red;
                if (categoryA == "Expiración")
                {
                    string expDate = (docA == "Calendario") ? valB : valA;
                    string calDate = (docA == "Calendario") ? valA : valB;
                    statusText.text = $"Discrepancia (Documento Expirado):\nFecha Límite: {expDate} (Hoy: {calDate})";
                }
                else if (categoryA == "Foto")
                {
                    statusText.text = "Discrepancia de Foto:\nLa foto no coincide con el portador.";
                }
                else
                {
                    statusText.text = $"Discrepancia detectada:\n\"{valA}\" vs \"{valB}\"";
                }
            }
            else
            {
                statusText.color = Color.green;
                if (categoryA == "Expiración")
                {
                    string expDate = (docA == "Calendario") ? valB : valA;
                    statusText.text = $"Coincide (Documento Vigente):\nExpiración: {expDate}";
                }
                else if (categoryA == "Foto")
                {
                    statusText.text = "Coincide:\nFoto verificada correctamente.";
                }
                else if (categoryA == "Sexo" || categoryA == "Peso" || categoryA == "Altura")
                {
                    statusText.text = $"Coincide ({categoryA}):\nVerificado visualmente.";
                }
                else if (categoryA == "Nacionalidad" || categoryA == "Ciudad Exp.")
                {
                    statusText.text = $"Coincide ({categoryA}):\nVerificado contra el Reglamento.";
                }
                else
                {
                    statusText.text = $"Coincide:\n\"{valA}\"";
                }
            }
        }
    }

    private string GetFieldValue(string docName, string fieldName, NPCData data)
    {
        if (data == null) return "";

        if (docName == "Pasaporte" && data.hasPassport)
        {
            if (fieldName == "Nombre") return (data.passport.firstName + " " + data.passport.lastName).Trim();
            if (fieldName == "Nacimiento") return data.passport.birthDate;
            if (fieldName == "Nº Pasaporte") return data.passport.idNumber;
            if (fieldName == "Nacionalidad") return data.passport.nationality;
            if (fieldName == "Sexo") return data.passport.sex;
            if (fieldName == "Expiración") return data.passport.expiryDate;
            if (fieldName == "Ciudad Exp.") return data.passport.issuingCity;
            if (fieldName == "Foto") return "Foto (Pasaporte)";
        }
        else if (docName == "DAI" && data.hasIDCard)
        {
            if (fieldName == "Nombre") return (data.idCard.firstName + " " + data.idCard.lastName).Trim();
            if (fieldName == "Nacimiento") return data.idCard.birthDate;
            if (fieldName == "Peso") return data.idCard.weight;
            if (fieldName == "Altura") return data.idCard.height;
            if (fieldName == "Foto") return "Foto (DAI)";
        }
        else if (docName == "Permiso de Entrada" && data.hasEntryPermit)
        {
            if (fieldName == "Nombre") return data.entryPermit.applicantName;
            if (fieldName == "Nº Pasaporte") return data.entryPermit.passportNumber;
            if (fieldName == "Propósito") return data.entryPermit.purpose;
            if (fieldName == "Duración") return data.entryPermit.duration;
            if (fieldName == "Expiración") return data.entryPermit.expiryDate;
        }
        else if (docName == "Permiso de Trabajo" && data.hasWorkPass)
        {
            if (fieldName == "Nombre") return data.workPass.applicantName;
            if (fieldName == "Profesión") return data.workPass.profession;
            if (fieldName == "Expiración") return data.workPass.expiryDate;
        }
        else if (docName == "Calendario")
        {
            if (fieldName == "Fecha Actual")
            {
                CalendarController calendar = FindObjectOfType<CalendarController>();
                return (calendar != null) ? calendar.CurrentDate.ToString("dd/MM/yyyy") : "20/08/2031";
            }
        }
        else if (docName == "NPC")
        {
            if (fieldName == "Foto") return "Rostro (Actual)";
            if (fieldName == "Sexo") return data.passport != null ? data.passport.sex : "Aspecto";
            if (fieldName == "Peso") return data.idCard != null ? data.idCard.weight : "Físico";
            if (fieldName == "Altura") return data.idCard != null ? data.idCard.height : "Físico";
        }
        else if (docName == "Reglamento")
        {
            if (fieldName == "Naciones Permitidas") return "Lista Oficial";
            if (fieldName == "Ciudades Válidas") return "Lista Oficial";
        }

        return "";
    }

    private string GetFieldCategory(string docName, string fieldName)
    {
        if (fieldName == "Nombre") return "Nombre";
        if (fieldName == "Nacimiento") return "Nacimiento";
        if (fieldName == "Nº Pasaporte") return "Nº Pasaporte";
        
        if (fieldName == "Expiración" || fieldName == "Fecha Actual") return "Expiración";
        if (fieldName == "Foto") return "Foto";
        
        if (fieldName == "Nacionalidad" || fieldName == "Naciones Permitidas") return "Nacionalidad";
        if (fieldName == "Ciudad Exp." || fieldName == "Ciudades Válidas") return "Ciudad Exp.";
        
        if (fieldName == "Sexo") return "Sexo";
        if (fieldName == "Peso") return "Peso";
        if (fieldName == "Altura") return "Altura";

        return "";
    }

    private void CreateFieldsComparisonView()
    {
        if (selectedDocuments.Count != 2) return;
        string docA = selectedDocuments[0];
        string docB = selectedDocuments[1];

        NPCData data = interrogationManager.npcManager.currentNPC.npcData;
        if (data == null) return;

        foreach (Transform child in buttonContainer)
        {
            Destroy(child.gameObject);
        }
        fieldButtonsLeft.Clear();
        fieldButtonsRight.Clear();

        GameObject columnsContainer = new GameObject("ColumnsContainer", typeof(RectTransform));
        columnsContainer.transform.SetParent(buttonContainer, false);
        RectTransform ccRect = columnsContainer.GetComponent<RectTransform>();
        ccRect.anchorMin = Vector2.zero;
        ccRect.anchorMax = Vector2.one;
        ccRect.sizeDelta = Vector2.zero;

        HorizontalLayoutGroup hlg = columnsContainer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 0.02f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childAlignment = TextAnchor.MiddleCenter;

        GameObject leftCol = new GameObject("LeftColumn", typeof(RectTransform));
        leftCol.transform.SetParent(columnsContainer.transform, false);
        VerticalLayoutGroup vlgLeft = leftCol.AddComponent<VerticalLayoutGroup>();
        vlgLeft.spacing = 0.005f;
        vlgLeft.childControlWidth = true;
        vlgLeft.childControlHeight = true;
        vlgLeft.childForceExpandWidth = true;
        vlgLeft.childForceExpandHeight = false;
        vlgLeft.childAlignment = TextAnchor.UpperCenter;

        CreateColumnHeader(leftCol.transform, docA);
        PopulateFieldButtons(leftCol.transform, docA, data, true);

        GameObject rightCol = new GameObject("RightColumn", typeof(RectTransform));
        rightCol.transform.SetParent(columnsContainer.transform, false);
        VerticalLayoutGroup vlgRight = rightCol.AddComponent<VerticalLayoutGroup>();
        vlgRight.spacing = 0.005f;
        vlgRight.childControlWidth = true;
        vlgRight.childControlHeight = true;
        vlgRight.childForceExpandWidth = true;
        vlgRight.childForceExpandHeight = false;
        vlgRight.childAlignment = TextAnchor.UpperCenter;

        CreateColumnHeader(rightCol.transform, docB);
        PopulateFieldButtons(rightCol.transform, docB, data, false);

        if (inspectButton != null)
        {
            inspectButton.gameObject.SetActive(true);
            inspectButton.interactable = (selectedFieldLeft != null && selectedFieldRight != null);
        }
    }

    private void CreateColumnHeader(Transform columnTrans, string docName)
    {
        GameObject headerObj = new GameObject("HeaderText", typeof(RectTransform));
        headerObj.transform.SetParent(columnTrans, false);
        
        LayoutElement le = headerObj.AddComponent<LayoutElement>();
        le.minHeight = 0.035f;

        TextMeshProUGUI tmp = headerObj.AddComponent<TextMeshProUGUI>();
        tmp.text = docName.ToUpper();
        tmp.color = Color.cyan;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 0.03f;
        tmp.fontStyle = FontStyles.Bold;
    }

    private List<KeyValuePair<string, string>> GetDocumentFields(string docName, NPCData data)
    {
        var fields = new List<KeyValuePair<string, string>>();
        if (data == null) return fields;

        if (docName == "Pasaporte" && data.hasPassport)
        {
            fields.Add(new KeyValuePair<string, string>("Nombre", (data.passport.firstName + " " + data.passport.lastName).Trim()));
            fields.Add(new KeyValuePair<string, string>("Nacimiento", data.passport.birthDate));
            fields.Add(new KeyValuePair<string, string>("Nº Pasaporte", data.passport.idNumber));
            fields.Add(new KeyValuePair<string, string>("Nacionalidad", data.passport.nationality));
            fields.Add(new KeyValuePair<string, string>("Sexo", data.passport.sex));
            fields.Add(new KeyValuePair<string, string>("Expiración", data.passport.expiryDate));
            fields.Add(new KeyValuePair<string, string>("Ciudad Exp.", data.passport.issuingCity));
            fields.Add(new KeyValuePair<string, string>("Foto", "Rostro (Imagen)"));
        }
        else if (docName == "DAI" && data.hasIDCard)
        {
            fields.Add(new KeyValuePair<string, string>("Nombre", (data.idCard.firstName + " " + data.idCard.lastName).Trim()));
            fields.Add(new KeyValuePair<string, string>("Nacimiento", data.idCard.birthDate));
            fields.Add(new KeyValuePair<string, string>("Peso", data.idCard.weight));
            fields.Add(new KeyValuePair<string, string>("Altura", data.idCard.height));
            fields.Add(new KeyValuePair<string, string>("Foto", "Rostro (Imagen)"));
        }
        else if (docName == "Permiso de Entrada" && data.hasEntryPermit)
        {
            fields.Add(new KeyValuePair<string, string>("Nombre", data.entryPermit.applicantName));
            fields.Add(new KeyValuePair<string, string>("Nº Pasaporte", data.entryPermit.passportNumber));
            fields.Add(new KeyValuePair<string, string>("Propósito", data.entryPermit.purpose));
            fields.Add(new KeyValuePair<string, string>("Duración", data.entryPermit.duration));
            fields.Add(new KeyValuePair<string, string>("Expiración", data.entryPermit.expiryDate));
        }
        else if (docName == "Permiso de Trabajo" && data.hasWorkPass)
        {
            fields.Add(new KeyValuePair<string, string>("Nombre", data.workPass.applicantName));
            fields.Add(new KeyValuePair<string, string>("Profesión", data.workPass.profession));
            fields.Add(new KeyValuePair<string, string>("Expiración", data.workPass.expiryDate));
        }
        else if (docName == "Calendario")
        {
            CalendarController calendar = FindObjectOfType<CalendarController>();
            string currentDateStr = (calendar != null) ? calendar.CurrentDate.ToString("dd/MM/yyyy") : "20/08/2031";
            fields.Add(new KeyValuePair<string, string>("Fecha Actual", currentDateStr));
        }
        else if (docName == "NPC")
        {
            fields.Add(new KeyValuePair<string, string>("Foto", "Rostro (Físico)"));
            fields.Add(new KeyValuePair<string, string>("Sexo", data.passport != null ? data.passport.sex : "Aspecto"));
            fields.Add(new KeyValuePair<string, string>("Peso", data.idCard != null ? data.idCard.weight : "Físico"));
            fields.Add(new KeyValuePair<string, string>("Altura", data.idCard != null ? data.idCard.height : "Físico"));
        }
        else if (docName == "Reglamento")
        {
            fields.Add(new KeyValuePair<string, string>("Naciones Permitidas", "Lista"));
            fields.Add(new KeyValuePair<string, string>("Ciudades Válidas", "Lista"));
        }

        return fields;
    }

    private void PopulateFieldButtons(Transform columnTrans, string docName, NPCData data, bool isLeft)
    {
        var fields = GetDocumentFields(docName, data);
        foreach (var field in fields)
        {
            string fieldKey = field.Key;
            string fieldValue = field.Value;
            string buttonText = $"{fieldKey}: {fieldValue}";

            GameObject btnObj = new GameObject($"FieldBtn_{(isLeft ? "L" : "R")}_{fieldKey}", typeof(RectTransform));
            btnObj.transform.SetParent(columnTrans, false);

            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.minHeight = 0.035f;

            Image img = btnObj.AddComponent<Image>();
            string currentSelected = isLeft ? selectedFieldLeft : selectedFieldRight;
            img.color = (currentSelected == fieldKey) ? selectedColor : normalColor;

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => OnFieldClicked(fieldKey, isLeft));

            GameObject textObj = new GameObject("Text", typeof(RectTransform));
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = buttonText;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 0.02f;

            if (isLeft)
            {
                fieldButtonsLeft[fieldKey] = btn;
            }
            else
            {
                fieldButtonsRight[fieldKey] = btn;
            }
        }
    }

    private void OnFieldClicked(string fieldKey, bool isLeft)
    {
        if (isLeft)
        {
            selectedFieldLeft = fieldKey;
            foreach (var kvp in fieldButtonsLeft)
            {
                kvp.Value.GetComponent<Image>().color = (kvp.Key == fieldKey) ? selectedColor : normalColor;
            }
        }
        else
        {
            selectedFieldRight = fieldKey;
            foreach (var kvp in fieldButtonsRight)
            {
                kvp.Value.GetComponent<Image>().color = (kvp.Key == fieldKey) ? selectedColor : normalColor;
            }
        }

        if (inspectButton != null)
        {
            inspectButton.interactable = (selectedFieldLeft != null && selectedFieldRight != null);
        }

        if (statusText != null) statusText.text = "";
    }

    private void SetupOculusInteractionComponents()
    {
        // Ajustar el tamaño del Canvas RectTransform para evitar desbordamiento vertical
        var rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            // Cambiar la altura a 0.68f para que quepa todo el contenido de interrogatorio
            rectTransform.sizeDelta = new Vector2(1.096f, 0.68f);
        }

        // 1. Obtener o agregar PointableCanvas
        var pointableCanvas = GetComponent<Oculus.Interaction.PointableCanvas>();
        if (pointableCanvas == null)
        {
            pointableCanvas = gameObject.AddComponent<Oculus.Interaction.PointableCanvas>();
        }

        // Obtener el Canvas de Unity
        var canvas = GetComponent<Canvas>();
        if (canvas != null && pointableCanvas.Canvas == null)
        {
            // Inyectar el canvas si no está enlazado
            pointableCanvas.InjectAllPointableCanvas(canvas);
        }

        // 2. Crear u obtener la superficie plana (PlaneSurface)
        var planeSurface = GetComponent<Oculus.Interaction.Surfaces.PlaneSurface>();
        if (planeSurface == null)
        {
            planeSurface = gameObject.AddComponent<Oculus.Interaction.Surfaces.PlaneSurface>();
        }
        planeSurface.Facing = Oculus.Interaction.Surfaces.PlaneSurface.NormalFacing.Backward;
        planeSurface.DoubleSided = false;

        // 3. Crear u obtener el limitador de límites (BoundsClipper)
        var boundsClipper = GetComponent<Oculus.Interaction.Surfaces.BoundsClipper>();
        if (boundsClipper == null)
        {
            boundsClipper = gameObject.AddComponent<Oculus.Interaction.Surfaces.BoundsClipper>();
        }
        
        // Ajustar siempre el tamaño del bounds clipper al tamaño del RectTransform actualizado
        if (rectTransform != null)
        {
            boundsClipper.Size = new Vector3(rectTransform.rect.width, rectTransform.rect.height, 0.1f);
            boundsClipper.Position = Vector3.zero;
        }
        else
        {
            boundsClipper.Size = new Vector3(1.096f, 0.68f, 0.1f);
            boundsClipper.Position = Vector3.zero;
        }

        // 4. Crear u obtener la superficie recortada (ClippedPlaneSurface)
        var clippedSurface = GetComponent<Oculus.Interaction.Surfaces.ClippedPlaneSurface>();
        if (clippedSurface == null)
        {
            clippedSurface = gameObject.AddComponent<Oculus.Interaction.Surfaces.ClippedPlaneSurface>();
        }
        clippedSurface.InjectAllClippedPlaneSurface(planeSurface, new List<Oculus.Interaction.Surfaces.IBoundsClipper> { boundsClipper });

        // 5. Crear u obtener RayInteractable para interactuar a distancia (láser)
        var rayInteractable = GetComponent<Oculus.Interaction.RayInteractable>();
        if (rayInteractable == null)
        {
            rayInteractable = gameObject.AddComponent<Oculus.Interaction.RayInteractable>();
        }
        rayInteractable.InjectSurface(planeSurface);
        rayInteractable.InjectOptionalSelectSurface(clippedSurface);
        rayInteractable.InjectOptionalPointableElement(pointableCanvas);

        // 6. Crear u obtener PokeInteractable para tocar físicamente (dedo)
        var pokeInteractable = GetComponent<Oculus.Interaction.PokeInteractable>();
        if (pokeInteractable == null)
        {
            pokeInteractable = gameObject.AddComponent<Oculus.Interaction.PokeInteractable>();
        }
        pokeInteractable.InjectSurfacePatch(clippedSurface);
        pokeInteractable.InjectOptionalPointableElement(pointableCanvas);
    }
}

// Clase auxiliar temporal para permitir toques físicos con el collider de las manos del simulador
public class TouchButton : MonoBehaviour
{
    public Button targetButton;
    private float cooldown = 0f;

    void OnTriggerEnter(Collider other)
    {
        if (cooldown <= 0f)
        {
            if (targetButton != null && targetButton.interactable) 
            {
                CanvasGroup cg = GetComponentInParent<CanvasGroup>();
                if (cg != null && (!cg.interactable || cg.alpha <= 0.01f))
                {
                    return; // Ignorar si el canvas está inactivo o invisible
                }

                targetButton.onClick.Invoke();
            }
            cooldown = 1.0f; // Evitar spam de toques físicos
        }
    }

    void Update()
    {
        if (cooldown > 0) cooldown -= Time.deltaTime;
    }
}
