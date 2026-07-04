using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[InitializeOnLoad]
public static class BookPageHiderEditor
{
    private static List<MeshRenderer> cachedRenderers = new List<MeshRenderer>();
    private static object cachedBuilder = null;
    private static System.Reflection.FieldInfo pageField = null;
    private static System.Reflection.FieldInfo pagesField = null;

    static BookPageHiderEditor()
    {
        EditorApplication.update += OnEditorUpdate;
    }

    private static void CacheReferences()
    {
        cachedRenderers.Clear();
        cachedBuilder = null;
        var bookObj = GameObject.Find("Thin Large - Book");
        if (bookObj == null) return;
        if (bookObj.transform.childCount == 0) return;
        var root = bookObj.transform.GetChild(0);
        if (root.childCount == 0) return;
        var thinLarge = root.GetChild(0);
        cachedBuilder = thinLarge.GetComponent("MegaBookBuilder");
        if (cachedBuilder == null) return;
        var type = cachedBuilder.GetType();
        pageField = type.GetField("page");
        pagesField = type.GetField("pages");
        var pages = pagesField.GetValue(cachedBuilder) as System.Collections.IList;
        if (pages == null) return;
        for (int i = 0; i < pages.Count; i++)
        {
            var pg = pages[i];
            var obj = pg.GetType().GetField("obj").GetValue(pg) as GameObject;
            if (obj != null)
            {
                var mr = obj.GetComponent<MeshRenderer>();
                if (mr != null) cachedRenderers.Add(mr);
            }
        }
    }

    private static HashSet<int> GetHiddenPages(int N)
    {
        var hidden = new HashSet<int>();

        // Page 9: only hide 7
        if (N == 9)
        {
            hidden.Add(7);
        }
        // Pages 10-14: hide from 6 to N-2
        else if (N >= 10 && N <= 14)
        {
            for (int i = 6; i <= N - 2; i++)
                hidden.Add(i);
        }
        // Pages 0-8 and 15+: no hiding

        return hidden;
    }

    private static void OnEditorUpdate()
    {
        if (Application.isPlaying) return;
        if (cachedBuilder == null || cachedRenderers.Count == 0)
        {
            CacheReferences();
            if (cachedBuilder == null) return;
        }

        float currentPage;
        try { currentPage = (float)pageField.GetValue(cachedBuilder); }
        catch { cachedBuilder = null; return; }

        int N = Mathf.FloorToInt(currentPage);
        int total = cachedRenderers.Count;
        var hidden = GetHiddenPages(N);

        for (int i = 0; i < total; i++)
        {
            if (cachedRenderers[i] == null) { cachedBuilder = null; return; }
            cachedRenderers[i].enabled = !hidden.Contains(i);
        }
    }
}