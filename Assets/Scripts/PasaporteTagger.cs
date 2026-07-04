using UnityEngine;
using MegaBook;

[ExecuteAlways]
public class PasaporteTagger : MonoBehaviour
{
    [Header("Estado del Sello")]
    public string estadoSello = "Ninguno"; // "Permitido", "Rechazado" o "Ninguno"

    // FIX: guardamos referencia para poder re-tagear si MegaBook regenera páginas en runtime
    private MegaBookBuilder bookBuilder;
    private int lastPageCount = -1;

    void Start()
    {
        bookBuilder = GetComponent<MegaBookBuilder>();
        if (bookBuilder == null)
            bookBuilder = GetComponentInChildren<MegaBookBuilder>();
        TagPages();
    }

    void Update()
    {
        if (bookBuilder != null && bookBuilder.pages != null)
        {
            bool needTag = bookBuilder.pages.Count != lastPageCount;
            if (!needTag)
            {
                for (int i = 0; i < bookBuilder.pages.Count; i++)
                {
                    var page = bookBuilder.pages[i];
                    if (page != null && page.obj != null && !page.obj.CompareTag("Documento"))
                    {
                        needTag = true;
                        break;
                    }
                }
            }

            if (needTag)
            {
                TagPages();
            }
        }
    }

    private void TagPages()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Page")
                child.gameObject.tag = "Documento";
        }

        // Actualizar el count conocido para no re-tagear innecesariamente
        if (bookBuilder != null && bookBuilder.pages != null)
            lastPageCount = bookBuilder.pages.Count;
    }
}