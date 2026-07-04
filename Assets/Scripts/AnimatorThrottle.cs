using UnityEngine;

/// <summary>
/// Reduce el coste de CPU de un Animator de fondo actualizandolo 1 de cada N frames
/// (no lo apaga: sigue animando, pero a menor framerate). Ideal para NPCs decorativos
/// como la fila de gente que se ve por la ventana.
/// </summary>
[RequireComponent(typeof(Animator))]
public class AnimatorThrottle : MonoBehaviour
{
    [Tooltip("Actualiza la animacion 1 de cada N frames. 2 = mitad de coste, 3 = un tercio.")]
    [Min(1)] public int everyNFrames = 2;

    private Animator _anim;
    private int _counter;

    void Start()
    {
        _anim = GetComponent<Animator>();
        // Si no se ve en camara, que ni actualice transforms (ahorro extra sin verse).
        if (_anim != null)
            _anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
    }

    void Update()
    {
        if (_anim == null) return;
        _counter++;
        // El Animator solo evalua en los frames "activos"; el resto queda su ultima pose.
        _anim.enabled = (_counter % everyNFrames == 0);
    }
}
