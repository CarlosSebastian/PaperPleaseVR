using UnityEngine;
using System.Collections.Generic;

public class BookPageHider : MonoBehaviour
{
    private object megaBookBuilder;
    private System.Reflection.FieldInfo pageField;
    private System.Reflection.FieldInfo pagesListField;
    private List<MeshRenderer> pageRenderers = new List<MeshRenderer>();
    private bool initialized = false;

    private void Start() { Initialize(); }

    private void Initialize()
    {
        initialized = false;
        megaBookBuilder = GetComponent("MegaBookBuilder");
        if (megaBookBuilder == null) return;
        var type = megaBookBuilder.GetType();
        pageField = type.GetField("page");
        pagesListField = type.GetField("pages");
        RefreshRenderers();
    }

    private void RefreshRenderers()
    {
        pageRenderers.Clear();
        var pages = pagesListField.GetValue(megaBookBuilder) as System.Collections.IList;
        if (pages == null) return;
        for (int i = 0; i < pages.Count; i++)
        {
            var pg = pages[i];
            var obj = pg.GetType().GetField("obj").GetValue(pg) as GameObject;
            if (obj != null)
            {
                var mr = obj.GetComponent<MeshRenderer>();
                if (mr != null) pageRenderers.Add(mr);
            }
        }
        initialized = pageRenderers.Count > 0;
    }

    private HashSet<int> GetHiddenPages(int N)
    {
        var hidden = new HashSet<int>();
        if (N == 9) { hidden.Add(7); }
        else if (N >= 10 && N <= 14) { for (int i = 6; i <= N - 2; i++) hidden.Add(i); }
        return hidden;
    }

    private void LateUpdate()
    {
        if (!initialized || megaBookBuilder == null) { Initialize(); if (!initialized) return; }

        if (pageRenderers.Count > 0 && pageRenderers[0] == null)
        {
            RefreshRenderers();
            if (!initialized) return;
        }

        float currentPage = (float)pageField.GetValue(megaBookBuilder);
        int N = Mathf.FloorToInt(currentPage);
        int total = pageRenderers.Count;
        var hidden = GetHiddenPages(N);
        for (int i = 0; i < total; i++)
        {
            if (pageRenderers[i] == null) { RefreshRenderers(); return; }
            pageRenderers[i].enabled = !hidden.Contains(i);
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < pageRenderers.Count; i++)
        {
            try { if (pageRenderers[i] != null) pageRenderers[i].enabled = true; }
            catch { }
        }
    }
}
