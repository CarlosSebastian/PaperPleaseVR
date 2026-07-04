using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class NPCManager : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject[] npcPrefabs;

    [Header("Amonestaciones (Tickets de Infracción)")]
    [Tooltip("Prefabs para la amonestación 1, 2 y 3")]
    public GameObject[] amonestacionPrefabs;
    [Tooltip("Punto de spawn/caída para las amonestaciones")]
    public Transform amonestacionSpawnPoint;
    [Tooltip("Offset relativo al amonestacionSpawnPoint (o cajonDropPoint) para spawnear la amonestación")]
    public Vector3 amonestacionDropOffset = new Vector3(0f, 0.05f, 0.1f);
    [Tooltip("AudioSource para reproducir sonidos de impresión")]
    public AudioSource amonestacionAudioSource;
    [Tooltip("Clip de sonido de impresión de amonestación")]
    public AudioClip imprimirAmonestacionClip;
    [Tooltip("El Canvas de derrota que se muestra al ser despedido")]
    public GameObject defeatCanvas;
    private int currentInfractionsCount = 0;

    [Header("Puntos")]
    public Transform spawnPoint;
    public Transform waitingPoint;
    public Transform acceptExitPoint;
    public Transform rejectExitPoint;

    public NPCMoveTowards currentNPC;
    private bool[] usedNPCs;

    public float speed = 2f;
    public float rotationSpeed = 5f;

    [Header("Document Delivery")]
    public Transform daiObject;
    public Transform passportObject;
    
    [Tooltip("The reference point inside the Cajon to drop the documents (e.g. x -0.169 y -0.298 z 0.305)")]
    public Transform cajonDropPoint;

    [Tooltip("Local offset to place documents side-by-side")]
    public Vector3 daiDropOffset = new Vector3(-0.15f, 0, 0.05f);
    public Vector3 passportDropOffset = new Vector3(0.15f, 0, -0.05f);
    public Vector3 workPassDropOffset = new Vector3(0.05f, 0, -0.02f);
    public Vector3 entryPermitDropOffset = new Vector3(-0.05f, 0, 0.02f);

    // Flag: el juego arrancó (lo activa GameStarter una sola vez)
    private bool _gameStarted = false;
    private bool _isWorkDayOver = false;
    private bool _decisionEvaluated = false;
    private float _currentNPCStartTime = 0f;
    private bool _isGameOver = false;

    [Header("Modo Tutorial")]
    [Tooltip("Si es true, al terminar el dia unico se carga 'nextSceneOnTutorialEnd' (via Loading) en vez de continuar al dia siguiente.")]
    public bool isTutorial = false;
    [Tooltip("Escena destino al terminar el dia del tutorial.")]
    public string nextSceneOnTutorialEnd = "NPC_Sample";
    [Tooltip("Registros correctos necesarios para terminar el dia del tutorial.")]
    public int tutorialCorrectGoal = 3;
    private int _tutorialCorrect = 0;

    [Header("Door Control")]
    public PuertaController murallaDoor;

    [Header("Botón Siguiente (NextButton)")]
    [Tooltip("El NPCBegin del NextButton. Si está vacío, se autodetecta. Se activa solo cuando un NPC está al frente.")]
    public Oculus.Interaction.NPCBegin nextButton;

    [Header("Fin de día - Fundido (opcional)")]
    [Tooltip("ScreenFader que oscurece la pantalla en el cambio de día. Si está vacío, se autodetecta; si no existe, el cambio es instantáneo.")]
    public ScreenFader screenFader;

void Start()
    {
        // En modo tutorial NO iniciamos sesion de estadisticas (para no sobrescribir el log real).
        if (!isTutorial)
            StatsManager.StartNewSession();

        // NO spawneamos aqui: esperamos que GameStarter llame StartSpawning()
        DayLimitClock clock = FindObjectOfType<DayLimitClock>();
        if (clock != null)
        {
            clock.onDeadlineReached.AddListener(OnDeadlineReached);
        }
        else
        {
            Debug.LogWarning("[NPCManager] No se encontro DayLimitClock en la escena para suscribirse al deadline.");
        }

        if (murallaDoor == null)
        {
            GameObject doorObj = GameObject.Find("MURALLA/Puerta") ?? GameObject.Find("Puerta");
            if (doorObj != null)
            {
                murallaDoor = doorObj.GetComponent<PuertaController>();
                if (murallaDoor == null)
                {
                    murallaDoor = doorObj.AddComponent<PuertaController>();
                }
            }
        }

        usedNPCs = new bool[npcPrefabs.Length];
        for (int i = 0; i < usedNPCs.Length; i++)
        {
            usedNPCs[i] = false;
        }
    }

    void Update() { }

    /// <summary>Llamar una sola vez desde GameStarter al presionar el StartButton.</summary>
    public void StartSpawning()
    {
        if (_gameStarted) return;
        _gameStarted = true;
        _isWorkDayOver = false; // Resetear bandera al iniciar nuevo día
        _isGameOver = false;
        SpawnNextNPC();
        Debug.Log("[NPCManager] Spawning iniciado.");
    }

    public void SpawnNextNPC()
    {
        // Si el juego aún no arrancó o la jornada terminó, no hacemos nada
        if (!_gameStarted || _isWorkDayOver) return;

        _decisionEvaluated = false;

        // Verificar si ya usamos todos los NPCs
        bool allUsed = true;
        for (int i = 0; i < usedNPCs.Length; i++)
        {
            if (!usedNPCs[i])
            {
                allUsed = false;
                break;
            }
        }

        // Si ya se usaron todos, reiniciar lista
        if (allUsed)
        {
            for (int i = 0; i < usedNPCs.Length; i++)
            {
                usedNPCs[i] = false;
            }
        }

        int index;

        do
        {
            index = Random.Range(0, npcPrefabs.Length);
        }
        while (usedNPCs[index]);

        GameObject npc = Instantiate(npcPrefabs[index], spawnPoint.position, Quaternion.identity);
        currentNPC = npc.GetComponent<NPCMoveTowards>();

        currentNPC.target = waitingPoint;
        currentNPC.manager = this;
        currentNPC.speed = speed;
        currentNPC.rotationSpeed = rotationSpeed;
        usedNPCs[index] = true;
    }

    public void OnNPCFinished()
    {
        if (_isGameOver) return;

        currentNPC = null;

        // El NPC se fue: no hay nadie al frente, desactivar el NextButton.
        SetNextButtonActive(false);

        if (murallaDoor != null)
        {
            murallaDoor.Close();
        }

        if (_isWorkDayOver)
        {
            EndDay();
        }
        else
        {
            SpawnNextNPC();
        }
    }

    /// <summary>Lo llama el NPC cuando se planta al frente (estado Waiting).
    /// Activa el NextButton para que el jugador pueda atenderlo.</summary>
    public void OnNPCArrivedAtFront()
    {
        _currentNPCStartTime = Time.time;
        _decisionEvaluated = false;
        SetNextButtonActive(true);
    }

    /// <summary>Activa o desactiva físicamente el NextButton (NPCBegin).</summary>
    private void SetNextButtonActive(bool value)
    {
        var allButtons = FindObjectsOfType<Oculus.Interaction.NPCBegin>();
        foreach (var btn in allButtons)
        {
            if (btn != null)
                btn.SetButtonInteractable(value);
        }
    }

    private bool pendingDecision = false;

    public void Approve()
    {
        // Just record the state, don't trigger the exit yet
        pendingDecision = true;

        if (murallaDoor != null)
        {
            murallaDoor.Open();
        }
    }

    public void Reject()
    {
        // Just record the state, don't trigger the exit yet
        pendingDecision = false;

        if (murallaDoor != null)
        {
            murallaDoor.Close();
        }
    }



    [ContextMenu("Test: Call Next NPC")]
    public void CallNext()
    {
        // Cierra el menú de interrogación si está abierto al pasar al siguiente NPC
        InterrogationMenuUI menu = FindObjectOfType<InterrogationMenuUI>();
        if (menu != null)
        {
            menu.CloseMenu();
        }

        // Desactivar el botón inmediatamente para evitar clics dobles o clics mientras el NPC se va
        SetNextButtonActive(false);

        if (currentNPC == null)
        {
            SpawnNextNPC();
            return;
        }

        if (_decisionEvaluated || currentNPC.npcData == null) return;
        _decisionEvaluated = true;

        // Reset decision to Reject by default
        pendingDecision = false;

        // Get the player's choice from passport
        if (documentFactory != null && documentFactory.currentPassport!=null)
        {
            PasaporteTagger tagger = documentFactory.currentPassport.GetComponent<PasaporteTagger>();

            if (tagger == null) {
                tagger = documentFactory.currentPassport.GetComponentInChildren<PasaporteTagger>();
            }

            if (tagger != null)
            {
                if (tagger.estadoSello == "Permitido")
                {
                    Approve();
                }
                else
                {
                    Reject();
                }
            }
            else
            {
                Reject();
            }
        }

        bool playerApproved = pendingDecision;
        bool npcPermitted = currentNPC.npcData.isPermitted;
        bool isCorrect = (playerApproved == npcPermitted);
        float timeTaken = Time.time - _currentNPCStartTime;
        string npcName = $"{currentNPC.npcData.firstName} {currentNPC.npcData.lastName}".Trim();
        if (string.IsNullOrEmpty(npcName)) npcName = "Ciudadano Desconocido";

        int warningNum = 0;
        string infractionReason = "";

        // Verificar si la decisión del jugador fue correcta
        if (!isCorrect)
        {
            currentInfractionsCount++;
            warningNum = isTutorial ? 1 : Mathf.Clamp(currentInfractionsCount, 1, 3); // en tutorial: solo amonestacion 1
            
            if (npcPermitted && !playerApproved)
            {
                infractionReason = "Se ha rechazado a un ciudadano con documentos en regla.";
            }
            else
            {
                infractionReason = currentNPC.npcData.rejectionReason;
                if (string.IsNullOrEmpty(infractionReason))
                {
                    infractionReason = "Criterio de entrada incorrecto.";
                }
            }

            // Instanciar y configurar ticket de amonestación si hay prefab asignado
            if (amonestacionPrefabs != null && amonestacionPrefabs.Length >= warningNum)
            {
                GameObject amonestacionPrefab = amonestacionPrefabs[warningNum - 1];
                if (amonestacionPrefab != null)
                {
                    GameObject amonObj = Instantiate(amonestacionPrefab);
                    
                    // Actualizar texto del ticket dinámicamente
                    DynamicAmonestacion dynAm = amonObj.GetComponent<DynamicAmonestacion>();
                    if (dynAm == null) dynAm = amonObj.GetComponentInChildren<DynamicAmonestacion>();
                    
                    if (dynAm != null)
                    {
                        dynAm.UpdateAmonestacion(warningNum, infractionReason);
                    }
                    
                    // Teletransportar al punto de amonestaciones
                    TeleportAmonestacion(amonObj.transform, amonestacionDropOffset);
                    
                    // Sonido de impresión
                    if (amonestacionAudioSource != null && imprimirAmonestacionClip != null)
                    {
                        amonestacionAudioSource.PlayOneShot(imprimirAmonestacionClip);
                    }
                }
            }

            Debug.LogWarning("[NPCManager] Infracción cometida! Advertencia #" + warningNum + ": " + infractionReason);

            // Si es la tercera amonestación, iniciar secuencia de Game Over
            if (!isTutorial && warningNum == 3)
            {
                StartCoroutine(GameOverSequence());
            }
        }

        // Registrar estadísticas
        if (!isTutorial) StatsManager.LogRecord(npcName, isCorrect, timeTaken, warningNum, infractionReason);

        // MODO TUTORIAL: el dia termina al registrar correctamente a N personas (no por reloj).
        if (isTutorial && isCorrect)
        {
            _tutorialCorrect++;
            Debug.Log("[NPCManager] Tutorial: registros correctos = " + _tutorialCorrect + "/" + tutorialCorrectGoal);
            if (_tutorialCorrect >= tutorialCorrectGoal) _isWorkDayOver = true;
        }

        // Close the drawer before clearing docs (NPC "takes" their documents)
        DrawerLimit drawer = FindObjectOfType<DrawerLimit>();
        if (drawer != null)
            drawer.ResetToClosedPosition();

        if (documentFactory != null) documentFactory.ClearDocuments();

        if (currentNPC != null)
        { 
            currentNPC.SetDecision(pendingDecision);
        }

        else
        {
            // Si no hay NPC (ej. al inicio del día), generamos el primero
            SpawnNextNPC();
        }
    }

    private void OnDeadlineReached()
    {
        _isWorkDayOver = true;
        Debug.Log("[NPCManager] Jornada laboral terminada (alarma del reloj). No se admiten más NPCs.");

        // Si no hay ningún NPC siendo atendido actualmente, el día termina de inmediato
        if (currentNPC == null)
        {
            EndDay();
        }
    }

private void EndDay()
    {
        Debug.Log("[NPCManager] Terminando el dia...");

        // Autodetectar el ScreenFader si no fue asignado
        if (screenFader == null)
            screenFader = FindObjectOfType<ScreenFader>();

        // MODO TUTORIAL: el dia unico termina y pasamos a la escena real (via Loading).
        if (isTutorial)
        {
            StartCoroutine(TutorialEndSequence());
            return;
        }

        if (screenFader != null)
        {
            StartCoroutine(EndDaySequence());
        }
        else
        {
            ApplyDayChange();
            ReactivateStartButton();
        }
    }

private System.Collections.IEnumerator TutorialEndSequence()
    {
        Debug.Log("[NPCManager] Tutorial completado. Pasando a '" + nextSceneOnTutorialEnd + "'...");

        // Cerrar el dia y bloquear interaccion
        _isWorkDayOver = true;
        _isGameOver = true;
        SetNextButtonActive(false);

        // Fundido a negro antes de cambiar de escena (si hay ScreenFader)
        if (screenFader != null)
            yield return screenFader.FadeOut();

        // Cargar la escena destino a traves de la pantalla de carga asincrona
        LoadingScreen.nextSceneOverride = nextSceneOnTutorialEnd;
        UnityEngine.SceneManagement.SceneManager.LoadScene("Loading");
    }


    /// <summary>
    /// Secuencia de fin de día con fundido, en orden estricto:
    /// 1) oscurecer  2) cambiar el día EN NEGRO  3) aclarar
    /// 4) SOLO cuando la pantalla ya está iluminada, reactivar el StartButton.
    /// </summary>
    private System.Collections.IEnumerator EndDaySequence()
    {
        // 1. Oscurecer a negro
        yield return screenFader.FadeOut();

        // 2. Con la pantalla negra: resetear reloj, avanzar calendario, limpiar flags
        ApplyDayChange();

        // 3. Pequeña pausa en negro para que el cambio no se note
        yield return new WaitForSeconds(0.4f);

        // 3.5. Resetear NPCs
        for (int i = 0; i < usedNPCs.Length; i++) {
            usedNPCs[i] = false;
        }

        // 4. Volver a iluminar
        yield return screenFader.FadeIn();

        // 5. Ya con la luz de vuelta: ahora sí el botón puede presionarse
        ReactivateStartButton();
    }

    /// <summary>Reactiva el StartButton. Se llama al final, cuando la pantalla ya volvió.</summary>
    private void ReactivateStartButton()
    {
        Oculus.Interaction.GameStarter starter = FindObjectOfType<Oculus.Interaction.GameStarter>();
        if (starter != null)
        {
            starter.ResetStarter();
        }
        else
        {
            Debug.LogWarning("[NPCManager] No se encontró GameStarter para reiniciar el botón de inicio.");
        }
    }

    /// <summary>Aplica el cambio de día. Se ejecuta con la pantalla en negro si hay ScreenFader.</summary>
    private void ApplyDayChange()
    {
        // 1. Detener/Resetear reloj
        DayLimitClock clock = FindObjectOfType<DayLimitClock>();
        if (clock != null)
        {
            clock.ResetClock();
        }

        // 2. Avanzar el calendario
        CalendarController calendar = FindObjectOfType<CalendarController>();
        if (calendar != null)
        {
            calendar.AdvanceDay();
        }
        else
        {
            Debug.LogWarning("[NPCManager] No se encontró CalendarController en la escena para avanzar el día.");
        }

        // 3. Resetear flags internos
        _isWorkDayOver = false;
        _gameStarted = false;
        _isGameOver = false;
        currentInfractionsCount = 0;

        // Asegurar que el NextButton quede desactivado al cambiar de día.
        SetNextButtonActive(false);
        // (La reactivación del StartButton se hace en ReactivateStartButton(),
        //  al final del fade-in, NO aquí, para que no se pueda presionar en negro.)
    }

    /// <summary>TEST: dispara la transición de fin de día directamente (con fundido),
    /// sin necesidad de esperar el reloj ni atender NPCs. Clic derecho en el componente.</summary>
    [ContextMenu("TEST: Terminar el día ahora (con fundido)")]
    public void TEST_EndDayNow()
    {
        Debug.Log("[NPCManager] TEST: forzando fin de día.");
        EndDay();
    }

    [Header("Document Generation")]
    public DocumentFactory documentFactory;

public void DeliverDocumentsToDrawer(NPCData data)
    {
        if (data == null) return;

        // Reset the drawer to its closed position before spawning documents
        DrawerLimit drawer = FindObjectOfType<DrawerLimit>();
        if (drawer != null)
            drawer.ResetToClosedPosition();

        if (documentFactory != null)
        {
            var docs = documentFactory.SpawnDocuments(data);
            
            if (docs.daiTransform != null)
            {
                TeleportDocument(docs.daiTransform, daiDropOffset);
            }

            if (docs.passportTransform != null)
            {
                TeleportDocument(docs.passportTransform, passportDropOffset);
            }

            if (docs.workPassTransform != null)
            {
                TeleportDocument(docs.workPassTransform, workPassDropOffset);
            }

            if (docs.entryPermitTransform != null)
            {
                TeleportDocument(docs.entryPermitTransform, entryPermitDropOffset);
            }
        }
        else
        {
            Debug.LogWarning("[NPCManager] DocumentFactory no asignado. Usando objetos est\u00e1ticos de la escena.");
            if (daiObject != null && data.hasIDCard)
            {
                TeleportDocument(daiObject, daiDropOffset);
            }

            if (passportObject != null && data.hasPassport)
            {
                TeleportDocument(passportObject, passportDropOffset);
            }
        }
    }

    public void TeleportDocument(Transform obj, Vector3 offset)
    {
        if (cajonDropPoint == null) return;

        // Asegurar que el componente RespawnPoint esté presente en el objeto
        RespawnPoint rp = obj.GetComponent<RespawnPoint>();
        if (rp == null)
        {
            rp = obj.gameObject.AddComponent<RespawnPoint>();
        }

        // 1. Force release if player is currently holding it to prevent VR tracking bugs
        var grabInteractable = obj.GetComponentInChildren<Oculus.Interaction.Grabbable>();
        if (grabInteractable != null)
        {
            bool wasActive = grabInteractable.enabled;
            grabInteractable.enabled = false;
            grabInteractable.enabled = wasActive;
        }

        // 2. Cache properties and zero physics velocity
        Rigidbody rb = obj.GetComponentInChildren<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }


        // 3. Teleport the object to the drop point + local side-by-side offset
        obj.position = cajonDropPoint.position + cajonDropPoint.rotation * offset;
        obj.rotation = cajonDropPoint.rotation;

        // Force the physics engine to instantly recognize the new positions of all child objects
        Physics.SyncTransforms();
        if (rb != null)
        {
            // Explicitly snap the internal physics body to match its now-updated transform
            rb.position = rb.transform.position;
            rb.rotation = rb.transform.rotation;
        }

        // Resetear la posición inicial del RespawnPoint para que coincida con el punto de spawn final (relativo al cajón)
        if (rp != null)
        {
            rp.ResetStartPoint(cajonDropPoint);
        }
    }

    public void TeleportAmonestacion(Transform obj, Vector3 offset)
    {
        Transform spawnRef = amonestacionSpawnPoint != null ? amonestacionSpawnPoint : cajonDropPoint;
        if (spawnRef == null) return;

        // Asegurar que el componente RespawnPoint esté presente en el objeto
        RespawnPoint rp = obj.GetComponent<RespawnPoint>();
        if (rp == null)
        {
            rp = obj.gameObject.AddComponent<RespawnPoint>();
        }

        // 1. Force release if player is currently holding it to prevent VR tracking bugs
        var grabInteractable = obj.GetComponentInChildren<Oculus.Interaction.Grabbable>();
        if (grabInteractable != null)
        {
            bool wasActive = grabInteractable.enabled;
            grabInteractable.enabled = false;
            grabInteractable.enabled = wasActive;
        }

        // 2. Cache properties and zero physics velocity
        Rigidbody rb = obj.GetComponentInChildren<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // 3. Teleport the object to the spawnRef + local offset
        obj.position = spawnRef.position + spawnRef.rotation * offset;
        obj.rotation = spawnRef.rotation;

        // Force the physics engine to instantly recognize the new positions of all child objects
        Physics.SyncTransforms();
        if (rb != null)
        {
            // Explicitly snap the internal physics body to match its now-updated transform
            rb.position = rb.transform.position;
            rb.rotation = rb.transform.rotation;
        }

        // Resetear la posición inicial del RespawnPoint para que coincida con el punto de spawn final (relativo a la bandeja)
        if (rp != null)
        {
            rp.ResetStartPoint(spawnRef);
        }
    }

    private System.Collections.IEnumerator GameOverSequence()
    {
        Debug.Log("[NPCManager] SECUENCIA GAME OVER ACTIVADA - Despedido por acumular 3 infracciones.");
        
        // Bloquear jugabilidad desactivando flags y botón
        _gameStarted = false;
        _isWorkDayOver = true;
        _isGameOver = true;
        SetNextButtonActive(false);

        // Guardar estadísticas de fin de partida (DERROTA)
        CalendarController calendar = FindObjectOfType<CalendarController>();
        string dayStr = (calendar != null) ? calendar.CurrentDate.ToString("dd/MM/yyyy") : "N/A";
        if (!isTutorial) StatsManager.EndSession("Derrota (3 Infracciones)", dayStr);

        // Esperar un par de segundos para que el jugador lea el ticket y escuche el sonido
        yield return new WaitForSeconds(2f);

        // Activar el canvas de derrota directamente en la oficina iluminada (sin fundido a negro)
        if (defeatCanvas != null)
        {
            defeatCanvas.SetActive(true);
        }

        // Fallback si no hay canvas asignado
        if (defeatCanvas == null)
        {
            Debug.LogWarning("[NPCManager] No se asignó el DefeatCanvas. Reiniciando la escena de forma automática...");
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    void OnDestroy()
    {
        if (StatsManager.IsSessionActive)
        {
            CalendarController calendar = FindObjectOfType<CalendarController>();
            string dayStr = (calendar != null) ? calendar.CurrentDate.ToString("dd/MM/yyyy") : "N/A";
            StatsManager.EndSession("Abandonó / Cerró", dayStr);
        }
    }
}
