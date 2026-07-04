using UnityEngine;

namespace Oculus.Interaction
{
    public enum ButtonActionType { CallNext, RequestDocs, FindInconsistencies, SkipTutorialStep }

    public class NPCBegin : MonoBehaviour
    {
        [SerializeField, Interface(typeof(IInteractableView))]
        private UnityEngine.Object _interactableView;
        private IInteractableView InteractableView { get; set; }

        [Header("Referencias")]
        public NPCManager npcManager;
        public InterrogationManager interrogationManager;
        public ButtonActionType actionType = ButtonActionType.CallNext;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip nextPersonClip;

        protected bool _started = false;

        protected virtual void Awake()
        {
            InteractableView = _interactableView as IInteractableView;
        }

        protected virtual void Start()
        {
            this.BeginStart(ref _started);
            this.AssertField(InteractableView, nameof(InteractableView));

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            this.EndStart(ref _started);

            // El botón arranca desactivado: solo se activa cuando un NPC está al frente.
            SetButtonInteractable(actionType == ButtonActionType.SkipTutorialStep);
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

        private void HandleStateChanged(InteractableStateChangeArgs args)
        {
            if (args.NewState == InteractableState.Select && args.PreviousState != InteractableState.Select)
                OnButtonPressed();
        }

private void OnButtonPressed()
        {
            if (audioSource != null && nextPersonClip != null)
                audioSource.PlayOneShot(nextPersonClip);

            switch (actionType)
            {
                case ButtonActionType.CallNext:
                    if (npcManager != null)
                        npcManager.CallNext();
                    else
                        Debug.LogWarning("[NPCBegin] npcManager no asignado en el Inspector.");
                    break;
                case ButtonActionType.RequestDocs:
                    if (interrogationManager != null)
                        interrogationManager.OnRequestMissingDocuments();
                    else
                        Debug.LogWarning("[NPCBegin] interrogationManager no asignado en el Inspector.");
                    break;
                case ButtonActionType.FindInconsistencies:
                    if (interrogationManager != null)
                        interrogationManager.OnFindInconsistencies();
                    else
                        Debug.LogWarning("[NPCBegin] interrogationManager no asignado en el Inspector.");
                    break;
                case ButtonActionType.SkipTutorialStep:
                    if (TutorialManager.Instance != null)
                        TutorialManager.Instance.SkipCurrentStep();
                    break;
            }
        }

        /// <summary>
        /// Activa o desactiva el interactable del botón (PokeInteractable).
        /// Desactivado = el dedo lo atraviesa, no se hunde ni hace clic.
        /// Lo llama el NPCManager: true cuando un NPC se planta al frente,
        /// false cuando no hay nadie esperando.
        /// </summary>
        public void SetButtonInteractable(bool value)
        {
            Behaviour interactableBehaviour = _interactableView as Behaviour;
            if (interactableBehaviour != null)
            {
                interactableBehaviour.enabled = value;
            }
        }
    }
}
