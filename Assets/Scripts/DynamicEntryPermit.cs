using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class DynamicEntryPermit : MonoBehaviour
{
    [Header("Cara del Permiso de Entrada")]
    [Tooltip("El MeshRenderer del hijo 'Cara' del Permiso de Entrada")]
    public MeshRenderer caraRenderer;

    [Header("Camara y RenderTexture")]
    [Tooltip("Camara apuntando solo al canvas del Permiso de Entrada (layer exclusiva).")]
    public Camera offscreenCamera;
    [Tooltip("RenderTexture donde se renderiza el canvas")]
    public RenderTexture entryPermitRenderTexture;

    [Header("Elementos del Canvas UI")]
    public TextMeshProUGUI applicantNameText;
    public TextMeshProUGUI purposeText;
    public TextMeshProUGUI durationText;
    public TextMeshProUGUI expiryDateText;
    public TextMeshProUGUI passportNumberText;

    private Material _matInstance;

    void Start()
    {
        if (caraRenderer == null)
            caraRenderer = GetComponentInChildren<MeshRenderer>();

        if (offscreenCamera != null)
            offscreenCamera.enabled = false;

        if (entryPermitRenderTexture != null)
            ApplyRenderTexture();

        if (offscreenCamera != null && entryPermitRenderTexture != null)
        {
            Canvas.ForceUpdateCanvases();
            offscreenCamera.targetTexture = entryPermitRenderTexture;
            offscreenCamera.Render();
        }
    }

    public void UpdateEntryPermit(NPCData data)
    {
        if (data == null) return;

        // Redirigir llamada si es la instancia del prefab spawnada (sin camara/UI)
        if (applicantNameText == null && offscreenCamera == null)
        {
            foreach (var ep in FindObjectsOfType<DynamicEntryPermit>())
            {
                if (ep != this && ep.applicantNameText != null)
                {
                    ep.UpdateEntryPermit(data);
                    return;
                }
            }
        }

        EntryPermitData epData = data.hasEntryPermit ? data.entryPermit : null;

        string applicantName = epData != null ? epData.applicantName : $"{data.firstName} {data.lastName}";
        string purpose = epData != null ? epData.purpose : "";
        string duration = epData != null ? epData.duration : "";
        string expiryDate = epData != null ? epData.expiryDate : "";
        string passportNumber = epData != null ? epData.passportNumber : "";

        if (applicantNameText != null)     applicantNameText.text = applicantName;
        if (purposeText != null)           purposeText.text = purpose;
        if (durationText != null)          durationText.text = duration;
        if (expiryDateText != null)        expiryDateText.text = expiryDate;
        if (passportNumberText != null)    passportNumberText.text = passportNumber;

        Canvas.ForceUpdateCanvases();

        if (offscreenCamera != null && entryPermitRenderTexture != null)
        {
            offscreenCamera.targetTexture = entryPermitRenderTexture;
            offscreenCamera.Render();
        }

        ApplyRenderTexture();
    }

    void ApplyRenderTexture()
    {
        if (caraRenderer == null || entryPermitRenderTexture == null) return;

        if (_matInstance == null)
            _matInstance = caraRenderer.material;

        _matInstance.SetTexture("_MainTex", entryPermitRenderTexture);
    }
}
