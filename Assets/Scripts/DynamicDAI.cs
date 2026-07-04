using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class DynamicDAI : MonoBehaviour
{
    [Header("Cara del DAI")]
    [Tooltip("El MeshRenderer del hijo 'Cara' del DAI")]
    public MeshRenderer caraRenderer;

    [Header("Camara y RenderTexture")]
    [Tooltip("Camara apuntando solo al canvas del DAI (layer exclusiva). Mantenla con enabled=false en el Inspector; el script la renderiza manualmente cuando hace falta.")]
    public Camera offscreenCamera;
    [Tooltip("RenderTexture donde se renderiza el canvas")]
    public RenderTexture daiRenderTexture;

    [Header("Elementos del Canvas UI")]
    public TextMeshProUGUI fullNameText;
    public TextMeshProUGUI birthDateText;
    public TextMeshProUGUI heightText;
    public TextMeshProUGUI weightText;
    public Image photoImage;

    // FIX: cachear la instancia del material para no crear una nueva cada vez
    // que se llama ApplyRenderTexture (evita memory leak de materials).
    private Material _matInstance;

    void Start()
    {
        if (caraRenderer == null)
            caraRenderer = GetComponentInChildren<MeshRenderer>();

        // FIX: asegurar que la camara offscreen no se renderice automaticamente
        // cada frame. Solo queremos renderizarla manualmente al actualizar datos.
        if (offscreenCamera != null)
            offscreenCamera.enabled = false;

        if (daiRenderTexture != null)
            ApplyRenderTexture();

        // FIX: render inicial del canvas para que la RT no quede negra/vacia
        // antes de que llegue el primer UpdateDAI(). Garantiza que el DAI
        // siempre muestre al menos la plantilla vacia.
        if (offscreenCamera != null && daiRenderTexture != null)
        {
            Canvas.ForceUpdateCanvases();
            offscreenCamera.targetTexture = daiRenderTexture;
            offscreenCamera.Render();
        }
    }

    public void UpdateDAI(NPCData data)
    {
        if (data == null) return;

        // Si esta instancia no tiene los elementos de UI pero hay otra en la escena que sí, redirigir la llamada.
        if (fullNameText == null && offscreenCamera == null)
        {
            foreach (var dd in FindObjectsOfType<DynamicDAI>())
            {
                if (dd != this && dd.fullNameText != null)
                {
                    dd.UpdateDAI(data);
                    return;
                }
            }
        }

        IDCardData id = data.hasIDCard ? data.idCard : null;

        string fullName = id != null
            ? $"{id.firstName} {id.lastName}"
            : $"{data.firstName} {data.lastName}";

        if (fullNameText != null)  fullNameText.text  = fullName;
        if (birthDateText != null) birthDateText.text = id != null ? id.birthDate : data.birthDate;
        if (heightText != null)    heightText.text    = id != null ? id.height    : "";
        if (weightText != null)    weightText.text    = id != null ? id.weight    : "";

        Sprite photo = (id?.photo != null) ? id.photo : data.photo;
        if (photoImage != null && photo != null) photoImage.sprite = photo;

        Canvas.ForceUpdateCanvases();

        if (offscreenCamera != null && daiRenderTexture != null)
        {
            offscreenCamera.targetTexture = daiRenderTexture;
            offscreenCamera.Render();
        }

        ApplyRenderTexture();
    }

    void ApplyRenderTexture()
    {
        if (caraRenderer == null || daiRenderTexture == null) return;

        // FIX: instanciar el material solo la primera vez y reutilizarlo.
        // Antes: caraRenderer.material creaba una instancia nueva cada llamada.
        if (_matInstance == null)
            _matInstance = caraRenderer.material;

        _matInstance.SetTexture("_MainTex", daiRenderTexture);
    }
}
