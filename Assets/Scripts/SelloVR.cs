using UnityEngine;
using MegaBook;
using Oculus.Interaction;

public class SelloVR : MonoBehaviour
{
    [Header("Configuración de Tinta")]
    public int tintaMaxima = 3;
    private int tintaActual;

    [Header("Referencias")]
    public GameObject prefabMarcaSello;
    public Transform puntoDeOrigen;
    public float cooldownSello = 0.5f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip selloSound;   // suena al estampar
    public AudioClip vacioSound;   // (opcional) suena cuando esta seco
    public float offsetAltura = 0.002f; // Ajustado por defecto a 0.002f (2mm) para quedar pegado al papel sin parpadeo (Z-fighting)
    public Vector3 rotacionOffset = new Vector3(90f, 0f, 0f); // Por defecto 90 en X para que mire hacia arriba
    private float ultimoSelloTime = 0f;
    private int frameCounter = 0;
    private Collider[] myColliders;
    private System.Collections.Generic.HashSet<Collider> ignoredColliders = new System.Collections.Generic.HashSet<Collider>();
    private Grabbable grabbable;
    private bool wasGrabbed = false;

    private void Start()
    {
        tintaActual = tintaMaxima;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        grabbable = GetComponent<Grabbable>();
        myColliders = GetComponentsInChildren<Collider>(true);
        UpdateCollisionIgnores();
    }

    private void Update()
    {
        bool isGrabbed = (grabbable != null && grabbable.SelectingPointsCount > 0);
        if (isGrabbed != wasGrabbed)
        {
            wasGrabbed = isGrabbed;
            ignoredColliders.Clear(); // Limpiar cache para forzar la actualización de colisiones en todos los objetos
            UpdateCollisionIgnores();
        }

        frameCounter++;
        if (frameCounter % 15 == 0) // Ejecutar cada 15 frames para optimizar rendimiento
        {
            UpdateCollisionIgnores();
        }
    }

    private void UpdateCollisionIgnores()
    {
        if (myColliders == null || myColliders.Length == 0)
        {
            myColliders = GetComponentsInChildren<Collider>(true);
        }

        bool isGrabbed = (grabbable != null && grabbable.SelectingPointsCount > 0);

        Collider[] allColliders = FindObjectsOfType<Collider>();
        foreach (var otherCollider in allColliders)
        {
            if (otherCollider == null || ignoredColliders.Contains(otherCollider)) continue;

            GameObject otherGo = otherCollider.gameObject;
            if (otherGo == null) continue;

            string name = otherGo.name;
            string parentName = otherGo.transform.parent != null ? otherGo.transform.parent.name : "";

            if (IsTargetName(name) || IsTargetName(parentName))
            {
                foreach (var myCol in myColliders)
                {
                    if (myCol != null && !myCol.isTrigger && myCol != otherCollider)
                    {
                        Physics.IgnoreCollision(myCol, otherCollider, isGrabbed);
                    }
                }
                ignoredColliders.Add(otherCollider);
            }
        }
    }

    private bool IsTargetName(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;

        return name.Contains("PassportInstance") ||
               name.Contains("DAIInstance") ||
               name.Contains("PaseTrabajoInstance") ||
               name.Contains("PermisoEntradaInstance") ||
               name.Contains("AmonestacionInstance") ||
               name.Contains("Thin Small") ||
               name.Contains("Thin Large") ||
               name.Contains("tinta_tapa") ||
               name.Contains("tinta_piso") ||
               name.Contains("DAI") ||
               name.Contains("PaseTrabajo") ||
               name.Contains("PermisoEntrada") ||
               name.Contains("Amonestacion");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Tinta"))
        {
            tintaActual = tintaMaxima;
            Debug.Log(gameObject.name + " recargado.");
        }

        if (other.gameObject.CompareTag("Documento"))
        {
            // Buscar el componente MegaBookBuilder en el objeto, sus padres o sus hijos
            MegaBookBuilder book = other.GetComponent<MegaBookBuilder>();
            if (book == null)
                book = other.GetComponentInParent<MegaBookBuilder>();
            if (book == null)
                book = other.GetComponentInChildren<MegaBookBuilder>();

            if (book == null)
            {
                // Si no tiene MegaBookBuilder, no es un pasaporte, por lo tanto no se sella
                return;
            }

            if (Time.time - ultimoSelloTime < cooldownSello) return;

            if (tintaActual > 0)
            {
                float superficieY = other.bounds.max.y + offsetAltura;
                Vector3 posicionMarca = new Vector3(puntoDeOrigen.position.x, superficieY, puntoDeOrigen.position.z);
                Quaternion rotacionMarca = other.transform.rotation * Quaternion.Euler(rotacionOffset);

                GameObject marca = Instantiate(prefabMarcaSello, posicionMarca, rotacionMarca);

                if (audioSource != null && selloSound != null)
                    audioSource.PlayOneShot(selloSound);

                // Registrar decisión del sello en PasaporteTagger
                PasaporteTagger tagger = book.GetComponentInParent<PasaporteTagger>();
                if (tagger == null)
                    tagger = book.GetComponent<PasaporteTagger>();
                if (tagger == null)
                    tagger = book.GetComponentInChildren<PasaporteTagger>();

                if (tagger != null)
                {
                    if (prefabMarcaSello.name.Contains("Permitida"))
                        tagger.estadoSello = "Permitido";
                    else if (prefabMarcaSello.name.Contains("Rechazada"))
                        tagger.estadoSello = "Rechazado";
                }

                int pageIndex = book.GetCurrentPage();
                pageIndex = Mathf.Clamp(pageIndex, 0, book.pages.Count - 1);

                // Añadir el componente de MegaBook para fijar el objeto a la malla deformable de la página
                MegaBookPageAttach attach = marca.AddComponent<MegaBookPageAttach>();
                attach.book = book;
                attach.page = pageIndex;

                MegaBookPage pobj = book.pages[pageIndex];
                Bounds bounds = pobj.bbox;
                Vector3 localPos = pobj.obj.transform.InverseTransformPoint(posicionMarca);

                // Calcular coordenadas normalizadas (0 a 100) para el anclaje UV del mesh
                Vector3 pp = new Vector3(
                    bounds.size.x > 0.0001f ? Mathf.InverseLerp(bounds.min.x, bounds.max.x, localPos.x) : 0.5f,
                    bounds.size.y > 0.0001f ? Mathf.InverseLerp(bounds.min.y, bounds.max.y, localPos.y) : 0.5f,
                    bounds.size.z > 0.0001f ? Mathf.InverseLerp(bounds.min.z, bounds.max.z, localPos.z) : 0.5f
                );

                attach.pos = pp * 100f;
                attach.offset = offsetAltura;
                attach.AxisRot = rotacionOffset;

                // Emparentar al objeto de la página para organización en la jerarquía
                marca.transform.SetParent(pobj.obj.transform);

                tintaActual--;
                ultimoSelloTime = Time.time;
                Debug.Log(gameObject.name + " selló. Tinta restante: " + tintaActual);
            }
            else
            {
                if (audioSource != null && vacioSound != null)
                    audioSource.PlayOneShot(vacioSound);
                Debug.Log(gameObject.name + " está seco. Requiere almohadilla.");
            }
        }
    }
}
