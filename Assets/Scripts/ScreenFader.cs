using System.Collections;
using UnityEngine;

/// <summary>
/// ScreenFader — Fundido a negro para VR mediante una esfera invertida
/// alrededor de la cámara. Funciona en estéreo (ambos ojos) y se mueve
/// con la cabeza porque la esfera es hija del rig de cámara.
///
/// SETUP:
///   1. Este componente se coloca en un GameObject hijo del OVRCameraRig
///      (idealmente bajo CenterEyeAnchor) con una esfera de normales invertidas.
///   2. Asignar el Renderer de la esfera al campo fadeRenderer.
///   3. Llamar FadeOut()/FadeIn() o usar la corrutina FadeOutThenIn().
/// </summary>
public class ScreenFader : MonoBehaviour
{
    [Header("Renderer de la esfera de fundido")]
    [Tooltip("Renderer de la esfera negra invertida que cubre la vista.")]
    public Renderer fadeRenderer;

    [Header("Tiempos")]
    [Min(0.05f)] public float fadeDuration = 1f;

    private static readonly int _colorID = Shader.PropertyToID("_Color");
    private static readonly int _baseColorID = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock _mpb;
    private float _alpha = 0f;
    private bool _hasColor;
    private bool _hasBaseColor;

    public static bool shouldFadeInOnStart = false;

    private void Awake()
    {
        _mpb = new MaterialPropertyBlock();

        if (fadeRenderer == null)
            fadeRenderer = GetComponent<Renderer>();

        if (fadeRenderer != null && fadeRenderer.sharedMaterial != null)
        {
            // Detectar qué propiedad de color usa el shader (Built-in _Color vs URP _BaseColor)
            _hasColor = fadeRenderer.sharedMaterial.HasProperty(_colorID);
            _hasBaseColor = fadeRenderer.sharedMaterial.HasProperty(_baseColorID);
        }

        SetAlpha(0f);
        if (fadeRenderer != null)
            fadeRenderer.enabled = false; // arranca invisible
    }

    private void Start()
    {
        if (shouldFadeInOnStart)
        {
            shouldFadeInOnStart = false;
            SetAlpha(1f);
            if (fadeRenderer != null)
                fadeRenderer.enabled = true;
            FadeIn();
        }
    }

    /// <summary>Oscurece la pantalla a negro.</summary>
    public Coroutine FadeOut()
    {
        return StartCoroutine(FadeTo(1f));
    }

    /// <summary>Devuelve la imagen (de negro a transparente).</summary>
    public Coroutine FadeIn()
    {
        return StartCoroutine(FadeTo(0f));
    }

    /// <summary>
    /// Secuencia completa: oscurece, ejecuta una acción mientras está en negro,
    /// espera holdSeconds y vuelve a aclarar. Útil para el cambio de día.
    /// </summary>
    public IEnumerator FadeOutThenIn(System.Action whileBlack = null, float holdSeconds = 0.3f)
    {
        yield return FadeTo(1f);
        if (whileBlack != null) whileBlack.Invoke();
        if (holdSeconds > 0f) yield return new WaitForSeconds(holdSeconds);
        yield return FadeTo(0f);
    }

    private IEnumerator FadeTo(float target)
    {
        if (fadeRenderer == null)
        {
            Debug.LogWarning("[ScreenFader] fadeRenderer no asignado.");
            yield break;
        }

        fadeRenderer.enabled = true;

        float start = _alpha;
        float t = 0f;
        float dur = Mathf.Max(0.05f, fadeDuration);

        while (t < dur)
        {
            t += Time.deltaTime;
            SetAlpha(Mathf.Lerp(start, target, t / dur));
            yield return null;
        }

        SetAlpha(target);

        // Si quedó totalmente transparente, apagar el renderer para no gastar draw calls
        if (Mathf.Approximately(target, 0f))
            fadeRenderer.enabled = false;
    }

    private void SetAlpha(float a)
    {
        _alpha = Mathf.Clamp01(a);
        if (fadeRenderer == null) return;

        Color c = new Color(0f, 0f, 0f, _alpha);
        fadeRenderer.GetPropertyBlock(_mpb);
        if (_hasBaseColor) _mpb.SetColor(_baseColorID, c);
        if (_hasColor) _mpb.SetColor(_colorID, c);
        // Fallback: si el material no expone ninguna de las dos, igual seteamos _Color
        if (!_hasBaseColor && !_hasColor) _mpb.SetColor(_colorID, c);
        fadeRenderer.SetPropertyBlock(_mpb);
    }
}
