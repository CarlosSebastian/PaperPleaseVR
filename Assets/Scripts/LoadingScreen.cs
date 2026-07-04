using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pantalla de carga intermedia.
/// Se coloca en la escena "Loading". Al iniciar, carga de forma asíncrona
/// la escena destino (por defecto "NPC_Sample") sin congelar el frame,
/// manteniendo visible el texto "Cargando..." en el casco VR.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Nombre de la escena a cargar. Debe estar en Build Settings.")]
    public string sceneToLoad = "NPC_Sample";

    // Override temporal para elegir la escena destino (lo usan el boton de tutorial y el fin del tutorial). Se limpia tras usarse.
    public static string nextSceneOverride = null;

    [Tooltip("Tiempo mínimo (segundos) que se mostrará la pantalla de carga, " +
             "aunque la escena cargue antes. Evita parpadeos en cargas muy rápidas.")]
    public float minDisplayTime = 1.5f;

    [Header("Referencias opcionales")]
    [Tooltip("Texto opcional para mostrar progreso. Puede ser TMP_Text o UI.Text; " +
             "se actualiza por reflexión si está asignado.")]
    public Component progressText;

void Start()
    {
        // Si alguien (menu Tutorial o fin del tutorial) pidio una escena concreta, usarla.
        if (!string.IsNullOrEmpty(nextSceneOverride))
        {
            sceneToLoad = nextSceneOverride;
            nextSceneOverride = null;
        }
        StartCoroutine(LoadRoutine());
    }

    private System.Collections.IEnumerator LoadRoutine()
    {
        // Pequeña espera para que el casco renderice al menos un frame de la pantalla de carga.
        yield return null;

        float startTime = Time.realtimeSinceStartup;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad);
        if (op == null)
        {
            Debug.LogError("[LoadingScreen] No se pudo iniciar la carga de '" + sceneToLoad +
                           "'. ¿Está la escena agregada en Build Settings?");
            yield break;
        }

        // No activamos la escena hasta cumplir el tiempo mínimo y terminar de cargar.
        op.allowSceneActivation = false;

        while (!op.isDone)
        {
            // El progreso real va de 0 a 0.9; en 0.9 la escena está lista para activarse.
            float progress = Mathf.Clamp01(op.progress / 0.9f);
            UpdateProgressText(progress);

            bool loaded = op.progress >= 0.9f;
            bool minTimePassed = (Time.realtimeSinceStartup - startTime) >= minDisplayTime;

            if (loaded && minTimePassed)
            {
                UpdateProgressText(1f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void UpdateProgressText(float progress01)
    {
        if (progressText == null) return;

        string msg = "Cargando... " + Mathf.RoundToInt(progress01 * 100f) + "%";

        // Soporta tanto UnityEngine.UI.Text como TMP_Text sin depender en compilación de TMP.
        var prop = progressText.GetType().GetProperty("text");
        if (prop != null && prop.CanWrite)
        {
            prop.SetValue(progressText, msg, null);
        }
    }
}
