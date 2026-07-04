using UnityEngine;

namespace Oculus.Interaction
{
    /// <summary>
    /// GameStarter — Se coloca en el StartButton.
    /// Al presionarlo UNA SOLA VEZ:
    ///   1. Reproduce el audio star_turn.
    ///   2. Arranca el reloj (DayLimitClock.StartClock).
    ///   3. Lanza el primer NPC (NPCManager.StartSpawning).
    /// Mientras el reloj esté activo el botón no vuelve a disparar.
    /// </summary>
    public class GameStarter : MonoBehaviour
    {
        // ──────────────────────────────────────────────
        // Referencias (asignar en Inspector)
        // ──────────────────────────────────────────────
        [Header("Interactable del botón")]
        [SerializeField, Interface(typeof(IInteractableView))]
        private UnityEngine.Object _interactableView;
        private IInteractableView InteractableView { get; set; }

        [Header("Sistema del juego")]
        [Tooltip("El GameObject Clock (tiene DayLimitClock)")]
        public DayLimitClock clock;

        [Tooltip("El NPCManager de la escena")]
        public NPCManager npcManager;

        [Header("Audio de inicio")]
        [Tooltip("AudioSource del StartButton")]
        public AudioSource audioSource;

        [Tooltip("Clip star_turn (Assets/Sounds/star_turn.wav)")]
        public AudioClip startSound;

        // ──────────────────────────────────────────────
        // Estado
        // ──────────────────────────────────────────────
        private bool _started = false;
        private bool _gameAlreadyStarted = false;

        // ══════════════════════════════════════════════
        // Lifecycle
        // ══════════════════════════════════════════════
        protected virtual void Awake()
        {
            InteractableView = _interactableView as IInteractableView;
        }

        protected virtual void Start()
        {
            this.BeginStart(ref _started);
            this.AssertField(InteractableView, nameof(InteractableView));

            // Auto-obtener AudioSource si no se asignó
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            // Auto-buscar en escena si no se asignaron
            if (clock == null)
                clock = FindObjectOfType<DayLimitClock>();
            if (npcManager == null)
                npcManager = FindObjectOfType<NPCManager>();

            this.EndStart(ref _started);
        }

        protected virtual void OnEnable()
        {
            if (_started)
                InteractableView.WhenStateChanged += HandleStateChanged;
        }

        protected virtual void OnDisable()
        {
            if (_started)
                InteractableView.WhenStateChanged -= HandleStateChanged;
        }

        // ══════════════════════════════════════════════
        // Lógica
        // ══════════════════════════════════════════════
        private void HandleStateChanged(InteractableStateChangeArgs args)
        {
            if (InteractableView.State == InteractableState.Select)
                TryStartGame();
        }

        private void TryStartGame()
        {
            // Si el juego ya arrancó (reloj corriendo) ignorar pulsaciones
            if (_gameAlreadyStarted) return;
            if (clock != null && clock.IsRunning) return;

            _gameAlreadyStarted = true;

            // Desactivar el botón físicamente (que no se hunda ni reaccione al toque)
            SetButtonInteractable(false);

            // 1. Sonido de inicio
            if (audioSource != null && startSound != null)
                audioSource.PlayOneShot(startSound);

            // 2. Arrancar el reloj
            if (clock != null)
                clock.StartClock();
            else
                Debug.LogWarning("[GameStarter] No se encontró DayLimitClock.");

            // 3. Lanzar el primer NPC
            if (npcManager != null)
                npcManager.StartSpawning();
            else
                Debug.LogWarning("[GameStarter] No se encontró NPCManager.");

            Debug.Log("[GameStarter] ¡Juego iniciado!");
        }

        public void ResetStarter()
        {
            _gameAlreadyStarted = false;

            // Reactivar el botón físicamente para que vuelva a responder al toque
            SetButtonInteractable(true);

            Debug.Log("[GameStarter] Botón de inicio reiniciado para el siguiente día.");
        }

        /// <summary>
        /// Activa o desactiva el componente interactable del botón (PokeInteractable u
        /// otro). Cuando está desactivado, el dedo lo atraviesa: no se hunde ni hace clic.
        /// </summary>
        private void SetButtonInteractable(bool value)
        {
            // _interactableView es el MonoBehaviour del interactable (ej. PokeInteractable).
            Behaviour interactableBehaviour = _interactableView as Behaviour;
            if (interactableBehaviour != null)
            {
                interactableBehaviour.enabled = value;
            }
        }
    }
}
