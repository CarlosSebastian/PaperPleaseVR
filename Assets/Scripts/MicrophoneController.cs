using UnityEngine;

public class MicrophoneController : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private MeshRenderer microphoneRenderer;
    [SerializeField] private Color activeEmissionColor = Color.white;
    [SerializeField] private Color inactiveEmissionColor = Color.black;

    [Header("State")]
    [SerializeField] private bool isActive = false;

    [Header("UI Reference")]
    public InterrogationMenuUI menuUI;

    private Material _material;

    private void Start()
    {
        if (microphoneRenderer == null)
        {
            microphoneRenderer = GetComponent<MeshRenderer>();
        }

        if (microphoneRenderer != null)
        {
            // Use sharedMaterial in editor, but instantiate at runtime to avoid leakage/dirtying assets
            if (Application.isPlaying)
            {
                _material = microphoneRenderer.material;
            }
            else
            {
                _material = microphoneRenderer.sharedMaterial;
            }

            if (_material != null)
            {
                _material.EnableKeyword("_EMISSION");
            }
            UpdateVisuals();
        }
    }

    [ContextMenu("Simular Clic")]
    public void ToggleMicrophone()
    {
        isActive = !isActive;
        UpdateVisuals();
        Debug.Log($"[Microphone] State toggled. Active: {isActive}");

        if (TutorialManager.Instance != null) TutorialManager.Instance.NotifyMicrophonePressed();

        if (menuUI != null)
        {
            menuUI.ToggleMainMenu();
        }
        else
        {
            Debug.LogWarning("[Microphone] menuUI is NULL. Por favor ejecuta 'IHC / Setup Interrogation Scene' para reconectar el menú al micrófono.");
        }
    }

    public void SetState(bool active)
    {
        isActive = active;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (_material != null)
        {
            _material.SetColor("_EmissionColor", isActive ? activeEmissionColor : inactiveEmissionColor);
        }
    }
}
