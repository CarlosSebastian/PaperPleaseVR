using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button jugarButton;
    public Button salirButton;
    public Button tutorialButton;

    void Awake()
    {
        CleanBeforeRenderCallbacks();
    }

void Start()
    {
        if (jugarButton != null)
        {
            jugarButton.onClick.AddListener(OnClickJugar);
        }
        if (salirButton != null)
        {
            salirButton.onClick.AddListener(OnClickSalir);
        }
        if (tutorialButton != null)
        {
            tutorialButton.onClick.AddListener(OnClickTutorial);
        }

        SetupOculusInteractionComponents();
    }

public void OnClickJugar()
    {
        Debug.Log("[MainMenuUI] Iniciando juego - Mostrando pantalla de carga...");
        CleanBeforeRenderCallbacks();
        LoadingScreen.nextSceneOverride = "NPC_Sample";
        SceneManager.LoadScene("Loading");
    }

public void OnClickTutorial()
    {
        Debug.Log("[MainMenuUI] Iniciando TUTORIAL - Mostrando pantalla de carga...");
        CleanBeforeRenderCallbacks();
        LoadingScreen.nextSceneOverride = "Tutorial";
        SceneManager.LoadScene("Loading");
    }


    public void OnClickSalir()
    {
        Debug.Log("[MainMenuUI] Cerrando la aplicación...");
        Application.Quit();
    }

    private void CleanBeforeRenderCallbacks()
    {
        try
        {
            var type = typeof(Application).Assembly.GetType("UnityEngine.BeforeRenderHelper");
            var field = type?.GetField("s_OrderBlocks", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (field != null)
            {
                var list = field.GetValue(null) as System.Collections.IList;
                if (list != null)
                {
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        var block = list[i];
                        var callbackField = block.GetType().GetField("callback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                        if (callbackField != null)
                        {
                            var callback = callbackField.GetValue(block) as UnityEngine.Events.UnityAction;
                            if (callback == null || callback.Target == null || (callback.Target is Object obj && obj == null))
                            {
                                list.RemoveAt(i);
                            }
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[MainMenuUI] Error cleaning up beforeRender callbacks: " + e.Message);
        }
    }

    private void SetupOculusInteractionComponents()
    {
        // 1. Obtener o agregar PointableCanvas
        var pointableCanvas = GetComponent<Oculus.Interaction.PointableCanvas>();
        if (pointableCanvas == null)
        {
            pointableCanvas = gameObject.AddComponent<Oculus.Interaction.PointableCanvas>();
        }

        // Obtener el Canvas de Unity
        var canvas = GetComponent<Canvas>();
        if (canvas != null && pointableCanvas.Canvas == null)
        {
            pointableCanvas.InjectAllPointableCanvas(canvas);
        }

        // 2. Crear u obtener la superficie plana (PlaneSurface)
        var planeSurface = GetComponent<Oculus.Interaction.Surfaces.PlaneSurface>();
        if (planeSurface == null)
        {
            planeSurface = gameObject.AddComponent<Oculus.Interaction.Surfaces.PlaneSurface>();
        }
        planeSurface.Facing = Oculus.Interaction.Surfaces.PlaneSurface.NormalFacing.Backward;
        planeSurface.DoubleSided = false;

        // 3. Crear u obtener el limitador de límites (BoundsClipper)
        var boundsClipper = GetComponent<Oculus.Interaction.Surfaces.BoundsClipper>();
        if (boundsClipper == null)
        {
            boundsClipper = gameObject.AddComponent<Oculus.Interaction.Surfaces.BoundsClipper>();
        }
        
        var rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            boundsClipper.Size = new Vector3(rectTransform.rect.width, rectTransform.rect.height, 0.1f);
            boundsClipper.Position = Vector3.zero;
        }
        else
        {
            boundsClipper.Size = new Vector3(1f, 1f, 0.1f);
            boundsClipper.Position = Vector3.zero;
        }

        // 4. Crear u obtener la superficie recortada (ClippedPlaneSurface)
        var clippedSurface = GetComponent<Oculus.Interaction.Surfaces.ClippedPlaneSurface>();
        if (clippedSurface == null)
        {
            clippedSurface = gameObject.AddComponent<Oculus.Interaction.Surfaces.ClippedPlaneSurface>();
        }
        clippedSurface.InjectAllClippedPlaneSurface(planeSurface, new List<Oculus.Interaction.Surfaces.IBoundsClipper> { boundsClipper });

        // 5. Crear u obtener RayInteractable para interactuar a distancia (láser)
        var rayInteractable = GetComponent<Oculus.Interaction.RayInteractable>();
        if (rayInteractable == null)
        {
            rayInteractable = gameObject.AddComponent<Oculus.Interaction.RayInteractable>();
        }
        rayInteractable.InjectSurface(planeSurface);
        rayInteractable.InjectOptionalSelectSurface(clippedSurface);
        rayInteractable.InjectOptionalPointableElement(pointableCanvas);

        // 6. Crear u obtener PokeInteractable para tocar físicamente (dedo)
        var pokeInteractable = GetComponent<Oculus.Interaction.PokeInteractable>();
        if (pokeInteractable == null)
        {
            pokeInteractable = gameObject.AddComponent<Oculus.Interaction.PokeInteractable>();
        }
        pokeInteractable.InjectSurfacePatch(clippedSurface);
        pokeInteractable.InjectOptionalPointableElement(pointableCanvas);
    }
}
