using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class DynamicAmonestacion : MonoBehaviour
{
    [Header("Cara de la Amonestación")]
    [Tooltip("El MeshRenderer del hijo 'Cara' de la Amonestación")]
    public MeshRenderer caraRenderer;
    
    [Tooltip("El número de advertencia correspondiente a este sistema (1, 2 o 3)")]
    public int systemWarningNumber;

    [Header("Cámara y RenderTexture")]
    [Tooltip("Cámara apuntando solo al canvas de la Amonestación (layer exclusiva).")]
    public Camera offscreenCamera;
    [Tooltip("RenderTexture donde se renderiza el canvas")]
    public RenderTexture amonestacionRenderTexture;

    [Header("Elementos del Canvas UI")]
    public TextMeshProUGUI infractionText;
    public TextMeshProUGUI warningText;
    public RawImage backgroundImage;

    [Header("Texturas de Fondo")]
    [Tooltip("Texturas de fondo para amonestación 1, 2 y 3")]
    public Texture2D[] backgroundTextures;

    private Material _matInstance;

    void Start()
    {
        if (caraRenderer == null)
            caraRenderer = GetComponentInChildren<MeshRenderer>();

        // Forzar cámara offscreen apagada para que no renderice cada frame automáticamente
        if (offscreenCamera != null)
        {
            offscreenCamera.enabled = false;
            if (offscreenCamera.orthographic)
            {
                offscreenCamera.orthographicSize = 1.28f;
            }
        }

        if (amonestacionRenderTexture != null)
            ApplyRenderTexture();

        // Render inicial para que no se muestre negro antes de la primera actualización
        if (offscreenCamera != null && amonestacionRenderTexture != null)
        {
            Canvas.ForceUpdateCanvases();
            offscreenCamera.targetTexture = amonestacionRenderTexture;
            offscreenCamera.Render();
        }
    }

    public void UpdateAmonestacion(int warningNumber, string message)
    {
        // Redirigir llamada si es la instancia del prefab spawnada (sin cámara/UI de canvas propia)
        if (infractionText == null && offscreenCamera == null)
        {
            foreach (var am in FindObjectsOfType<DynamicAmonestacion>())
            {
                if (am != this && am.infractionText != null && am.systemWarningNumber == warningNumber)
                {
                    am.UpdateAmonestacion(warningNumber, message);
                    return;
                }
            }
            return;
        }

        // Configurar fondo según el número de advertencia (1, 2 o 3)
        if (backgroundImage != null && backgroundTextures != null && backgroundTextures.Length >= warningNumber)
        {
            backgroundImage.texture = backgroundTextures[warningNumber - 1];
        }

        // Configurar texto del motivo de infracción
        if (infractionText != null)
            infractionText.text = message;

        // Configurar advertencia de texto especial
        if (warningText != null)
        {
            if (warningNumber == 2)
                warningText.text = "ÚLTIMA ADVERTENCIA";
            else if (warningNumber == 3)
                warningText.text = "ESTÁS DESPEDIDO";
            else
                warningText.text = "";
        }

        Canvas.ForceUpdateCanvases();

        // Renderizar canvas manual
        if (offscreenCamera != null && amonestacionRenderTexture != null)
        {
            if (offscreenCamera.orthographic)
            {
                offscreenCamera.orthographicSize = 1.28f;
            }
            offscreenCamera.targetTexture = amonestacionRenderTexture;
            offscreenCamera.Render();
        }

        ApplyRenderTexture();
    }

    void ApplyRenderTexture()
    {
        if (caraRenderer == null || amonestacionRenderTexture == null) return;

        if (_matInstance == null)
            _matInstance = caraRenderer.material;

        _matInstance.SetTexture("_MainTex", amonestacionRenderTexture);
    }
}
