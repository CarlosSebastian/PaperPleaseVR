using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MegaBook;

public class DynamicPassport : MonoBehaviour
{
    [Header("MegaBook Settings")]
    public MegaBookBuilder bookBuilder;
    public int passportDataPageIndex = 0; // Indice de la pagina (generalmente 0 para la primera pagina)
    public bool isFrontPage = true;        // true = cara frontal, false = cara posterior

    [Header("Render Texture Setup")]
    public Camera offscreenCamera;        // Camara que apunta SOLO a la interfaz del pasaporte
    public RenderTexture passportRenderTexture;

    [Header("UI Canvas Elements")]
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI surnameText;
    public TextMeshProUGUI nationalityText;
    public TextMeshProUGUI birthDateText;
    public TextMeshProUGUI passportNumberText;
    public TextMeshProUGUI expiryDateText;
    public TextMeshProUGUI sexText;
    public TextMeshProUGUI issuingCityText;
    public Image photoImage;

    [System.Serializable]
    public struct CountryCover
    {
        public string countryName;
        public Texture2D coverTexture;
    }

    [Header("Dynamic Cover Settings")]
    public CountryCover[] countryCovers;

    // FIX: cachear la instancia del material para no crear una nueva cada vez
    private Material[] _matInstances;

    private void Start()
    {
        if (bookBuilder == null)
            bookBuilder = GetComponent<MegaBookBuilder>();

        // FIX: forzar camara offscreen apagada para que no renderice cada frame
        if (offscreenCamera != null)
            offscreenCamera.enabled = false;

        // Ensure passport photo is rotated 90 degrees clockwise (270 degrees) to match the other layout elements
        if (photoImage != null)
            photoImage.rectTransform.localEulerAngles = new Vector3(0, 0, 270);

        if (passportRenderTexture != null)
            StartCoroutine(ApplyTextureWhenReady());
    }

    private System.Collections.IEnumerator ApplyTextureWhenReady()
    {
        yield return new WaitUntil(() =>
            bookBuilder != null &&
            bookBuilder.pages != null &&
            bookBuilder.pages.Count > passportDataPageIndex &&
            bookBuilder.pages[passportDataPageIndex] != null &&
            bookBuilder.pages[passportDataPageIndex].obj != null);

        // FIX: render inicial del canvas para que la RT muestre al menos la
        // plantilla vacia antes de que llegue el primer UpdatePassport.
        if (offscreenCamera != null && passportRenderTexture != null)
        {
            Canvas.ForceUpdateCanvases();
            offscreenCamera.targetTexture = passportRenderTexture;
            offscreenCamera.Render();
        }

        ApplyTextureToPage();
    }

    /// <summary>
    /// Actualiza los datos del pasaporte y vuelve a renderizar la textura en tiempo real.
    /// </summary>
    public void UpdatePassport(PassportData data)
    {
        if (data == null) return;

        UpdateCoverTexture(data.nationality);

        // Si esta instancia no tiene los elementos de UI pero hay otra en la escena que sí, redirigir la llamada.
        if (nameText == null && offscreenCamera == null)
        {
            foreach (var dp in FindObjectsOfType<DynamicPassport>())
            {
                if (dp != this && dp.nameText != null)
                {
                    dp.UpdatePassport(data);
                    return;
                }
            }
        }

        if (nameText != null)
        {
            if (surnameText == null)
                nameText.text = data.firstName + " " + data.lastName;
            else
                nameText.text = data.firstName;
        }
        if (surnameText != null)         surnameText.text         = data.lastName;
        if (nationalityText != null)     nationalityText.text     = data.nationality;
        if (birthDateText != null)       birthDateText.text       = data.birthDate;
        if (passportNumberText != null)  passportNumberText.text  = data.idNumber;
        if (expiryDateText != null)      expiryDateText.text      = data.expiryDate;
        if (sexText != null)             sexText.text             = data.sex;
        if (issuingCityText != null)     issuingCityText.text     = data.issuingCity;
        if (photoImage != null && data.photo != null) photoImage.sprite = data.photo;

        Canvas.ForceUpdateCanvases();

        if (offscreenCamera != null && passportRenderTexture != null)
        {
            offscreenCamera.targetTexture = passportRenderTexture;
            offscreenCamera.Render();
        }

        ApplyTextureToPage();
    }

    /// <summary>
    /// Overload legacy con strings sueltos (compat).
    /// </summary>
    public void UpdatePassport(string name, string surname, string nationality, string birthDate,
                                string passportNum, string expiryDate, Sprite photo,
                                string sex = "", string issuingCity = "")
    {
        UpdateCoverTexture(nationality);

        // Si esta instancia no tiene los elementos de UI pero hay otra en la escena que sí, redirigir la llamada.
        if (nameText == null && offscreenCamera == null)
        {
            foreach (var dp in FindObjectsOfType<DynamicPassport>())
            {
                if (dp != this && dp.nameText != null)
                {
                    dp.UpdatePassport(name, surname, nationality, birthDate, passportNum, expiryDate, photo, sex, issuingCity);
                    return;
                }
            }
        }

        if (nameText != null)
        {
            if (surnameText == null)
                nameText.text = name + " " + surname;
            else
                nameText.text = name;
        }
        if (surnameText != null)         surnameText.text         = surname;
        if (nationalityText != null)     nationalityText.text     = nationality;
        if (birthDateText != null)       birthDateText.text       = birthDate;
        if (passportNumberText != null)  passportNumberText.text  = passportNum;
        if (expiryDateText != null)      expiryDateText.text      = expiryDate;
        if (sexText != null)             sexText.text             = sex;
        if (issuingCityText != null)     issuingCityText.text     = issuingCity;
        if (photoImage != null && photo != null) photoImage.sprite = photo;

        Canvas.ForceUpdateCanvases();

        if (offscreenCamera != null && passportRenderTexture != null)
        {
            offscreenCamera.targetTexture = passportRenderTexture;
            offscreenCamera.Render();
        }

        ApplyTextureToPage();
    }

    public void ApplyTextureToPage()
    {
        if (bookBuilder == null)
            bookBuilder = GetComponent<MegaBookBuilder>();

        if (bookBuilder == null || bookBuilder.pages == null || bookBuilder.pages.Count <= passportDataPageIndex)
        {
            Debug.LogWarning("DynamicPassport: MegaBookBuilder o lista de paginas invalida.");
            return;
        }

        var page = bookBuilder.pages[passportDataPageIndex];
        if (page == null || page.obj == null) return;

        var meshRenderer = page.obj.GetComponent<MeshRenderer>();
        if (meshRenderer == null || passportRenderTexture == null) return;

        // FIX: cachear materials instanciados una sola vez
        if (_matInstances == null)
            _matInstances = meshRenderer.materials;

        int matIndex = isFrontPage ? 0 : 1;  // MegaBook: 0 = front, 1 = back
        if (_matInstances.Length > matIndex)
        {
            _matInstances[matIndex].SetTexture(bookBuilder.shaderTexture, passportRenderTexture);
            meshRenderer.materials = _matInstances;
        }
    }

    private void UpdateCoverTexture(string nationality)
    {
        if (string.IsNullOrEmpty(nationality)) return;

        CountryCover[] covers = countryCovers;
        if (covers == null || covers.Length == 0)
        {
            foreach (var dp in FindObjectsOfType<DynamicPassport>())
            {
                if (dp.countryCovers != null && dp.countryCovers.Length > 0)
                {
                    covers = dp.countryCovers;
                    break;
                }
            }
        }

        if (covers == null || covers.Length == 0) return;

        Texture2D selectedTexture = null;
        foreach (var cc in covers)
        {
            if (cc.countryName != null && cc.countryName.Equals(nationality, System.StringComparison.OrdinalIgnoreCase))
            {
                selectedTexture = cc.coverTexture;
                break;
            }
        }

        if (selectedTexture != null)
        {
            ApplyCoverTexture(selectedTexture);
        }
        else
        {
            Debug.LogWarning("DynamicPassport: No cover texture found for nationality: " + nationality);
        }
    }

    private void ApplyCoverTexture(Texture2D tex)
    {
        // Find all cover renderers in the entire scene to be completely robust, 
        // since the script may execute on the offscreen renderer instance.
        var allRenderers = FindObjectsOfType<MeshRenderer>();
        foreach (var mr in allRenderers)
        {
            if (mr.gameObject.name == "Front_FlatCover" || 
                mr.gameObject.name == "Back_FlatCover" || 
                mr.gameObject.name == "Spine_FlatCover")
            {
                mr.material.SetTexture("_MainTex", tex);
                mr.material.SetTexture("_SpecGlossMap", tex);
            }
        }
    }
}
