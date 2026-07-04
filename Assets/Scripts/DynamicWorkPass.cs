using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class DynamicWorkPass : MonoBehaviour
{
    [Header("Cara del Pase de Trabajo")]
    [Tooltip("El MeshRenderer del hijo 'Cara' del Pase de Trabajo")]
    public MeshRenderer caraRenderer;

    [Header("Camara y RenderTexture")]
    [Tooltip("Camara apuntando solo al canvas del Pase de Trabajo (layer exclusiva).")]
    public Camera offscreenCamera;
    [Tooltip("RenderTexture donde se renderiza el canvas")]
    public RenderTexture workPassRenderTexture;

    [Header("Elementos del Canvas UI")]
    public TextMeshProUGUI applicantNameText;
    public TextMeshProUGUI professionText;
    public TextMeshProUGUI expiryDateText;

    private Material _matInstance;

    void Start()
    {
        if (caraRenderer == null)
            caraRenderer = GetComponentInChildren<MeshRenderer>();

        if (offscreenCamera != null)
            offscreenCamera.enabled = false;

        if (workPassRenderTexture != null)
            ApplyRenderTexture();

        if (offscreenCamera != null && workPassRenderTexture != null)
        {
            Canvas.ForceUpdateCanvases();
            offscreenCamera.targetTexture = workPassRenderTexture;
            offscreenCamera.Render();
        }
    }

    public void UpdateWorkPass(NPCData data)
    {
        if (data == null) return;

        // Redirigir llamada si es la instancia del prefab spawnada (sin camara/UI)
        if (applicantNameText == null && offscreenCamera == null)
        {
            foreach (var wp in FindObjectsOfType<DynamicWorkPass>())
            {
                if (wp != this && wp.applicantNameText != null)
                {
                    wp.UpdateWorkPass(data);
                    return;
                }
            }
        }

        WorkPassData wpData = data.hasWorkPass ? data.workPass : null;

        string applicantName = wpData != null ? wpData.applicantName : $"{data.firstName} {data.lastName}";
        string profession = wpData != null ? wpData.profession : "";
        string expiryDate = wpData != null ? wpData.expiryDate : "";

        if (applicantNameText != null)     applicantNameText.text = applicantName;
        if (professionText != null)        professionText.text = profession;
        if (expiryDateText != null)        expiryDateText.text = expiryDate;

        Canvas.ForceUpdateCanvases();

        if (offscreenCamera != null && workPassRenderTexture != null)
        {
            offscreenCamera.targetTexture = workPassRenderTexture;
            offscreenCamera.Render();
        }

        ApplyRenderTexture();
    }

    void ApplyRenderTexture()
    {
        if (caraRenderer == null || workPassRenderTexture == null) return;

        if (_matInstance == null)
            _matInstance = caraRenderer.material;

        _matInstance.SetTexture("_MainTex", workPassRenderTexture);
    }
}
