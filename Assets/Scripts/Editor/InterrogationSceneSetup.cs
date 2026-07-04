using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public class InterrogationSceneSetup : EditorWindow
{
    [MenuItem("IHC/Setup Interrogation Scene")]
    public static void SetupScene()
    {
        string originalPath = "Assets/Scenes/NPC_Sample.unity";
        string newPath = "Assets/Scenes/Interrogation_Sample.unity";

        if (!System.IO.File.Exists(originalPath))
        {
            Debug.LogError("No se encontró la escena original: " + originalPath);
            return;
        }

        // Duplicar escena
        if (!AssetDatabase.CopyAsset(originalPath, newPath))
        {
            // If already exists, we just open it
            Debug.LogWarning("La escena destino ya existe o no se pudo copiar.");
        }
        else
        {
            Debug.Log("Escena duplicada exitosamente a: " + newPath);
        }

        // Abrir la nueva escena
        var scene = EditorSceneManager.OpenScene(newPath, OpenSceneMode.Single);

        // 1. Buscar el NextButton
        GameObject nextButton = GameObject.Find("NextButton");
        if (nextButton == null)
        {
            Debug.LogError("No se encontró el 'NextButton' en la escena.");
            return;
        }

        // 2. Crear los dos nuevos botones
        GameObject reqDocButton = Instantiate(nextButton, nextButton.transform.parent);
        reqDocButton.name = "RequestDocsButton";
        // Alinear a la derecha, misma disposición pero en X más a la derecha (asumiendo que X aumenta a la derecha)
        reqDocButton.transform.position = nextButton.transform.position + new Vector3(0.3f, 0, 0); // Ajustar según escala
        
        GameObject findIncButton = Instantiate(nextButton, nextButton.transform.parent);
        findIncButton.name = "FindInconsistenciesButton";
        findIncButton.transform.position = nextButton.transform.position + new Vector3(0.6f, 0, 0);

        // 3. Crear el InterrogationManager
        GameObject iManagerObj = new GameObject("InterrogationManager");
        InterrogationManager manager = iManagerObj.AddComponent<InterrogationManager>();
        
        NPCManager npcManager = FindObjectOfType<NPCManager>();
        manager.npcManager = npcManager;

        // Configurar el tipo de acción y la referencia al manager en los nuevos botones
        var reqDocBtnScript = reqDocButton.GetComponent<Oculus.Interaction.NPCBegin>();
        if (reqDocBtnScript != null)
        {
            reqDocBtnScript.actionType = Oculus.Interaction.ButtonActionType.RequestDocs;
            reqDocBtnScript.interrogationManager = manager;
        }
        SetButtonColor(reqDocButton, Color.cyan);

        var findIncBtnScript = findIncButton.GetComponent<Oculus.Interaction.NPCBegin>();
        if (findIncBtnScript != null)
        {
            findIncBtnScript.actionType = Oculus.Interaction.ButtonActionType.FindInconsistencies;
            findIncBtnScript.interrogationManager = manager;
        }
        SetButtonColor(findIncButton, Color.yellow);

        // 4. Crear los Canvas de Diálogo como Subtítulos
        GameObject ventanilla = GameObject.Find("caseta_cajon.019");
        Vector3 centerPos = new Vector3(0f, 1.2f, 0.5f);
        Vector3 boundsSize = new Vector3(1.37f, 1.04f, 0.04f); // default fallback

        if (ventanilla != null)
        {
            Renderer r = ventanilla.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                centerPos = r.bounds.center;
                boundsSize = r.bounds.size;
            }
            else
            {
                centerPos = ventanilla.transform.position;
            }
        }

        Vector3 windowBottomCenter = centerPos - new Vector3(0, boundsSize.y / 2f, 0);
        float lowerHalfHeight = boundsSize.y / 2f;
        
        // Ambos comparten exactamente la misma posición (centro de la mitad inferior) y profundidad
        // Como ya no se superponen en el tiempo, pueden ocupar todo el espacio disponible en la mitad inferior
        Vector3 dialogPos = windowBottomCenter + new Vector3(0, lowerHalfHeight * 0.50f, -0.05f);
        
        // Colores: Player (Azul suave), NPC (Naranja coral vibrante para alto contraste, reemplaza el amarillo que se perdía)
        Color playerColor = new Color(0.4f, 0.8f, 1f); 
        Color npcColor = new Color(1f, 0.5f, 0.15f);

        // Cargar sonidos de máquina de escribir / habla
        AudioClip playerClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Inspector_hablando.mp3");
        AudioClip npcClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Npc_hablando.mp3");

        manager.playerDialog = CreateDialogUI("PlayerDialogUI", dialogPos, playerColor, boundsSize, playerClip);
        manager.npcDialog = CreateDialogUI("NPCDialogUI", dialogPos, npcColor, boundsSize, npcClip);

        // 5. Crear el menú de selección de documentos (Interrogation Menu)
        manager.interrogationMenu = CreateInconsistencyMenu(centerPos, boundsSize, manager);

        // 5. Configurar Eventos OnClick en los botones (si usan Oculus.Interaction u otro sistema, esto podría necesitar ajuste)
        // Por simplicidad en Editor Script, si usan un evento UnityEvent "Interactable", lo vinculamos.
        // Pero dado que son NPCBegin, que hereda de algo, podemos intentar usar eventos de Unity, 
        // o pedir al usuario que lo arrastre. Lo conectaremos manualmente usando reflection si es posible, o dejaremos nota.
        
        // 6. Mover el micrófono existente al mostrador
        GameObject existingMic = GameObject.Find("Microphone");
        if (existingMic != null)
        {
            existingMic.transform.position = new Vector3(-0.21f, 1.33f, 0.65f);
        }
        else
        {
            Debug.LogWarning("No se encontró el objeto 'Microphone' en la escena para colocarlo en el mostrador.");
        }

        Debug.Log("Interrogation Scene Setup completado. Por favor, asigna los eventos OnClick de RequestDocsButton y FindInconsistenciesButton al InterrogationManager manualmente si usan Oculus Interaction Events.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static InterrogationMenuUI CreateInconsistencyMenu(Vector3 centerPos, Vector3 windowSize, InterrogationManager manager)
    {
        // El menú irá centrado tanto en X como en Y
        Vector3 windowCenter = centerPos + new Vector3(0, 0, -0.05f);

        GameObject canvasObj = new GameObject("InterrogationMenuCanvas");
        canvasObj.transform.position = windowCenter;
        
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        float canvasWidth = windowSize.x * 0.8f; 
        float canvasHeight = windowSize.y * 0.4f;
        
        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(canvasWidth, canvasHeight);
        canvasObj.transform.localScale = Vector3.one;

        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        canvasObj.AddComponent<Oculus.Interaction.PointableCanvas>();

        CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();

        // Fondo semi-transparente
        GameObject bgObj = new GameObject("Background", typeof(RectTransform));
        bgObj.transform.SetParent(canvasObj.transform, false);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0, 0, 0, 0.7f); // Más oscuro para profesionalismo

        // Root Layout
        GameObject rootObj = new GameObject("RootLayout", typeof(RectTransform));
        rootObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRect = rootObj.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = new Vector2(0.05f, 0.05f); // Padding
        rootRect.offsetMax = new Vector2(-0.05f, -0.05f);
        
        UnityEngine.UI.VerticalLayoutGroup rootVL = rootObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        rootVL.spacing = 0.02f; // Espaciado reducido
        rootVL.childAlignment = TextAnchor.UpperCenter;
        rootVL.childControlHeight = true;
        rootVL.childControlWidth = true;
        rootVL.childForceExpandHeight = false;
        rootVL.childForceExpandWidth = true;

        // Fila 1: Header (Horizontal)
        GameObject headerObj = new GameObject("HeaderRow", typeof(RectTransform));
        headerObj.transform.SetParent(rootObj.transform, false);
        UnityEngine.UI.LayoutElement headerLE = headerObj.AddComponent<UnityEngine.UI.LayoutElement>();
        headerLE.minHeight = 0.08f;
        headerLE.flexibleHeight = 0f;
        
        UnityEngine.UI.HorizontalLayoutGroup headerHL = headerObj.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        headerHL.childAlignment = TextAnchor.MiddleRight;
        headerHL.childControlHeight = true;
        headerHL.childControlWidth = true; // Controlar ancho para que el LayoutElement funcione
        headerHL.childForceExpandWidth = false; // EVITAR que el botón X ocupe toda la fila
        headerHL.childForceExpandHeight = false;

        // Botón Cerrar (X)
        GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform));
        closeObj.transform.SetParent(headerObj.transform, false);
        UnityEngine.UI.LayoutElement closeLE = closeObj.AddComponent<UnityEngine.UI.LayoutElement>();
        closeLE.minWidth = 0.08f; // Cuadrado perfecto
        closeLE.preferredWidth = 0.08f;
        UnityEngine.UI.Image closeImg = closeObj.AddComponent<UnityEngine.UI.Image>();
        closeImg.color = Color.red;
        UnityEngine.UI.Button closeBtn = closeObj.AddComponent<UnityEngine.UI.Button>();

        GameObject closeTextObj = new GameObject("Text", typeof(RectTransform));
        closeTextObj.transform.SetParent(closeObj.transform, false);
        RectTransform ctextRect = closeTextObj.GetComponent<RectTransform>();
        ctextRect.anchorMin = Vector2.zero; ctextRect.anchorMax = Vector2.one; ctextRect.sizeDelta = Vector2.zero;
        TextMeshProUGUI closeTmp = closeTextObj.AddComponent<TextMeshProUGUI>();
        closeTmp.text = "X";
        closeTmp.color = Color.white;
        closeTmp.alignment = TextAlignmentOptions.Center;
        closeTmp.fontSize = 0.05f;
        closeTmp.fontStyle = FontStyles.Bold;

        // Fila 2: Content (Vertical Layout)
        GameObject contentObj = new GameObject("ContentRow", typeof(RectTransform));
        contentObj.transform.SetParent(rootObj.transform, false);
        UnityEngine.UI.LayoutElement contentLE = contentObj.AddComponent<UnityEngine.UI.LayoutElement>();
        contentLE.flexibleHeight = 1f; // Se expande
        
        UnityEngine.UI.VerticalLayoutGroup contentVL = contentObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        contentVL.spacing = 0.02f; // Reducido para que quepan los documentos
        contentVL.childAlignment = TextAnchor.UpperCenter;
        contentVL.childControlHeight = true;
        contentVL.childControlWidth = true;
        contentVL.childForceExpandHeight = false;
        contentVL.childForceExpandWidth = true;

        // Fila 3: Footer
        GameObject footerObj = new GameObject("FooterRow", typeof(RectTransform));
        footerObj.transform.SetParent(rootObj.transform, false);
        UnityEngine.UI.LayoutElement footerLE = footerObj.AddComponent<UnityEngine.UI.LayoutElement>();
        footerLE.minHeight = 0.18f; // Footer más pequeño
        footerLE.flexibleHeight = 0f;

        UnityEngine.UI.VerticalLayoutGroup footerVL = footerObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        footerVL.spacing = 0.01f;
        footerVL.childAlignment = TextAnchor.LowerCenter;
        footerVL.childControlHeight = true;
        footerVL.childControlWidth = true;
        footerVL.childForceExpandHeight = false;

        // Status Text
        GameObject statusObj = new GameObject("StatusText", typeof(RectTransform));
        statusObj.transform.SetParent(footerObj.transform, false);
        UnityEngine.UI.LayoutElement statusLE = statusObj.AddComponent<UnityEngine.UI.LayoutElement>();
        statusLE.minHeight = 0.05f;
        TextMeshProUGUI statusTmp = statusObj.AddComponent<TextMeshProUGUI>();
        statusTmp.text = "";
        statusTmp.alignment = TextAlignmentOptions.Center;
        statusTmp.fontSize = 0.04f;

        // Inspect Button
        GameObject inspectObj = new GameObject("InspectButton", typeof(RectTransform));
        inspectObj.transform.SetParent(footerObj.transform, false);
        UnityEngine.UI.LayoutElement inspectLE = inspectObj.AddComponent<UnityEngine.UI.LayoutElement>();
        inspectLE.minHeight = 0.10f;
        UnityEngine.UI.Image inspectImg = inspectObj.AddComponent<UnityEngine.UI.Image>();
        inspectImg.color = new Color(0.2f, 0.5f, 0.8f, 1f);
        UnityEngine.UI.Button inspectBtn = inspectObj.AddComponent<UnityEngine.UI.Button>();

        GameObject inspectTextObj = new GameObject("Text", typeof(RectTransform));
        inspectTextObj.transform.SetParent(inspectObj.transform, false);
        RectTransform itextRect = inspectTextObj.GetComponent<RectTransform>();
        itextRect.anchorMin = Vector2.zero; itextRect.anchorMax = Vector2.one; itextRect.sizeDelta = Vector2.zero;
        TextMeshProUGUI inspectTmp = inspectTextObj.AddComponent<TextMeshProUGUI>();
        inspectTmp.text = "🔎 Inspeccionar";
        inspectTmp.color = Color.white;
        inspectTmp.alignment = TextAlignmentOptions.Center;
        inspectTmp.fontSize = 0.05f;

        InterrogationMenuUI ui = canvasObj.AddComponent<InterrogationMenuUI>();
        ui.canvasGroup = cg;
        ui.buttonContainer = contentObj.transform;
        ui.rootLayout = rootVL; // Necesitamos añadir esto al script
        ui.interrogationManager = manager;
        ui.closeButton = closeBtn;
        ui.inspectButton = inspectBtn;
        ui.statusText = statusTmp;

        // Auto-asignar a MicrophoneController (búsqueda profunda en Editor)
        MicrophoneController[] mics = Resources.FindObjectsOfTypeAll<MicrophoneController>();
        foreach (var m in mics)
        {
            if (!string.IsNullOrEmpty(m.gameObject.scene.name)) // Ignorar prefabs del disco
            {
                m.menuUI = ui;
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(m);
#endif
            }
        }

        return ui;
    }

    private static SimpleDialogUI CreateDialogUI(string name, Vector3 position, Color textColor, Vector3 windowSize, AudioClip soundClip = null)
    {
        GameObject canvasObj = new GameObject(name);
        canvasObj.transform.position = position;
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        // Restringir el Canvas al ancho y alto calculados de la ventana
        float canvasWidth = windowSize.x * 0.9f; // 90% del ancho de la ventana
        float canvasHeight = 0.30f; // Altura precisa para máximo 2 líneas de texto (font size 0.12)
        
        canvasObj.GetComponent<RectTransform>().sizeDelta = new Vector2(canvasWidth, canvasHeight);
        canvasObj.transform.localScale = Vector3.one;

        CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();

        // Crear un objeto intermedio con RectMask2D para recortar el texto que hacemos scroll
        GameObject maskObj = new GameObject("Mask", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
        maskObj.transform.SetParent(canvasObj.transform, false);
        maskObj.GetComponent<RectTransform>().sizeDelta = new Vector2(canvasWidth, canvasHeight);

        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(maskObj.transform, false); // Ahora el texto es hijo del Mask
        // Padding: el tamaño del texto es ligeramente menor al del Canvas
        textObj.GetComponent<RectTransform>().sizeDelta = new Vector2(canvasWidth * 0.95f, canvasHeight * 0.9f);
        
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Top; // Importante: Top (Top-Center) para que al empujar hacia arriba, la primera línea desaparezca
        // El tamaño anterior efectivo era 0.35 * 0.5 = 0.175. Reducido en 30% -> ~0.12f
        tmp.fontSize = 0.12f; 
        tmp.color = textColor;
        tmp.fontStyle = FontStyles.Bold;
        tmp.outlineWidth = 0.1f; // Outline negro ajustado para fuente más pequeña
        tmp.outlineColor = Color.black;
        tmp.text = "";
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow; // Permitir que el texto desborde para que el Mask lo recorte

        // Configurar AudioSource para el sonido 3D
        AudioSource audioSource = canvasObj.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D sound
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 5f;

        SimpleDialogUI ui = canvasObj.AddComponent<SimpleDialogUI>();
        ui.textElement = tmp;
        ui.canvasGroup = cg;
        ui.audioSource = audioSource;
        ui.dialogueSound = soundClip;

        return ui;
    }

    private static void SetButtonColor(GameObject btn, Color color)
    {
        // Destruir componentes visuales de Oculus y EventWrappers que reescriben lógica en runtime
        var monoBehaviours = btn.GetComponentsInChildren<MonoBehaviour>();
        foreach (var mb in monoBehaviours)
        {
            if (mb == null) continue;
            string tName = mb.GetType().Name;
            if (tName.Contains("ColorVisual") || tName.Contains("UnityEventWrapper"))
            {
                DestroyImmediate(mb);
            }
        }

        Renderer[] renderers = btn.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            Material mat = new Material(r.sharedMaterial);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            r.sharedMaterial = mat;
        }
    }
}
