using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla el tutorial guiado de la escena Tutorial: muestra UN cartel a la vez
/// y avanza al siguiente cuando detecta que el jugador hizo la accion.
/// No modifica ningun script de juego: solo lee estado publico por polling.
/// Secuencia: 0 Empezar -> 1 Revisar(agarrar doc) -> 2 Sellar -> 3 Decidir(Siguiente) -> 4 Fin.
/// El cartel de Interrogar es un aviso (no obliga). El del Reloj siempre visible.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("Carteles (se auto-buscan por nombre si se dejan vacios)")]
    public GameObject cartelInicio;     // Cartel_1_Inicio  (PASO 1)
    public GameObject cartelRevisar;    // Cartel_2_Documentos (PASO 2)
    public GameObject cartelInterrogar; // Cartel_3_Interrogar (aviso/tip)
    public GameObject cartelSellar;     // Cartel_4_Sellar  (PASO 4)
    public GameObject cartelDecidir;    // Cartel_5_Decidir (PASO 5)
    public GameObject cartelReloj;      // Cartel_6_Reloj  (regla, siempre visible)

    [Header("Referencias (auto si se dejan vacias)")]
    public NPCManager npcManager;
    public DocumentFactory documentFactory;
    public DayLimitClock dayLimitClock;

    [Header("Ajustes")]
    [Tooltip("Distancia (m) que un documento debe moverse desde su sitio para contar como 'agarrado'.")]
    public float grabDistance = 0.12f;
    [Tooltip("Respaldo anti-atasco: si > 0, cada paso avanza solo tras estos segundos. 0 = desactivado.")]
    public float autoSkipSeconds = 0f;

    // 0=inicio, 1=revisar, 2=sellar, 3=decidir, 4=fin
    private int _step = 0;
    private float _stepTimer = 0f;
    private bool _hadPassport = false;
    private readonly Dictionary<int, Vector3> _docStart = new Dictionary<int, Vector3>();

    void Awake()
    {
        Instance = this;
    }

void Start()
    {
        if (npcManager == null) npcManager = FindObjectOfType<NPCManager>();
        if (documentFactory == null && npcManager != null) documentFactory = npcManager.documentFactory;
        if (documentFactory == null) documentFactory = FindObjectOfType<DocumentFactory>();

        // Congelar el reloj: el dia del tutorial NO termina por tiempo, sino al registrar bien a 3 personas.
        if (dayLimitClock == null) dayLimitClock = FindObjectOfType<DayLimitClock>();
        if (dayLimitClock != null) dayLimitClock.enabled = false;

        AutoFindCarteles();
        ShowStep(0);
    }

    void AutoFindCarteles()
    {
        if (cartelInicio == null) cartelInicio = GameObject.Find("Cartel_1_Inicio");
        if (cartelRevisar == null) cartelRevisar = GameObject.Find("Cartel_2_Documentos");
        if (cartelInterrogar == null) cartelInterrogar = GameObject.Find("Cartel_3_Interrogar");
        if (cartelSellar == null) cartelSellar = GameObject.Find("Cartel_4_Sellar");
        if (cartelDecidir == null) cartelDecidir = GameObject.Find("Cartel_5_Decidir");
        if (cartelReloj == null) cartelReloj = GameObject.Find("Cartel_6_Reloj");
    }

void Update()
    {
        if (_step >= 5) return;

        if (autoSkipSeconds > 0f)
        {
            _stepTimer += Time.deltaTime;
            if (_stepTimer >= autoSkipSeconds) { Advance(); return; }
        }

        switch (_step)
        {
            case 0: // EMPEZAR: avanza cuando arranca el dia (hay un NPC en camino)
                if (npcManager != null && npcManager.currentNPC != null) Advance();
                break;
            case 1: // REVISAR: avanza cuando el jugador agarra/levanta un documento
                if (DocumentoAgarrado()) Advance();
                break;
            case 2: // INTERROGAR: avanza al pulsar el boton del microfono (NotifyMicrophonePressed)
                break;
            case 3: // SELLAR: avanza cuando el pasaporte queda sellado
                if (PasaporteSellado()) Advance();
                break;
            case 4: // DECIDIR: avanza cuando se limpian los documentos (pulso Siguiente)
                if (documentFactory != null && documentFactory.currentPassport != null) _hadPassport = true;
                if (_hadPassport && (documentFactory == null || documentFactory.currentPassport == null)) Advance();
                break;
        }
    }

    bool DocumentoAgarrado()
    {
        if (documentFactory == null) return false;
        GameObject[] docs = { documentFactory.currentPassport, documentFactory.currentDAI,
                              documentFactory.currentWorkPass, documentFactory.currentEntryPermit };
        bool grabbed = false;
        foreach (var d in docs)
        {
            if (d == null) continue;
            int id = d.GetInstanceID();
            if (!_docStart.ContainsKey(id)) _docStart[id] = d.transform.position;
            else if (Vector3.Distance(d.transform.position, _docStart[id]) > grabDistance) grabbed = true;
        }
        return grabbed;
    }

    bool PasaporteSellado()
    {
        if (documentFactory == null || documentFactory.currentPassport == null) return false;
        PasaporteTagger t = documentFactory.currentPassport.GetComponent<PasaporteTagger>();
        if (t == null) t = documentFactory.currentPassport.GetComponentInChildren<PasaporteTagger>();
        if (t == null) return false;
        return !string.IsNullOrEmpty(t.estadoSello) && t.estadoSello != "Ninguno";
    }

    void Advance()
    {
        _step++;
        _stepTimer = 0f;
        ShowStep(_step);
    }

    /// <summary>Boton de respaldo: fuerza el avance del paso actual (anti-atasco).</summary>
public void SkipCurrentStep()
    {
        if (_step < 5) Advance();
    }

/// <summary>Lo llama el MicrophoneController al pulsar el microfono: avanza el paso de interrogar.</summary>
    public void NotifyMicrophonePressed()
    {
        if (_step == 2) Advance();
    }


void ShowStep(int step)
    {
        if (cartelReloj != null) cartelReloj.SetActive(true); // regla siempre visible

        if (cartelInicio != null) cartelInicio.SetActive(step == 0);
        if (cartelRevisar != null) cartelRevisar.SetActive(step == 1);
        if (cartelInterrogar != null) cartelInterrogar.SetActive(step == 2);
        if (cartelSellar != null) cartelSellar.SetActive(step == 3);
        if (cartelDecidir != null) cartelDecidir.SetActive(step == 4);

        Debug.Log("[TutorialManager] Mostrando paso " + step);
    }
}
