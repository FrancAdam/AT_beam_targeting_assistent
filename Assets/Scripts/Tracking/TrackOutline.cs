using System.Collections.Generic;
using UnityEngine;

public class TrackOutline : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;

    private Renderer[] renderers;
    private bool on;

    void Awake()
    {
        var list = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
                list.Add(r);
        renderers = list.ToArray();
    }

    void OnDisable() => SetOutline(false);

    public void SetOutline(bool enable)
    {
        if (enable == on || outlineMaterial == null) return;
        on = enable;

        foreach (var r in renderers)
        {
            var mats = new List<Material>(r.sharedMaterials);
            mats.RemoveAll(m => m == outlineMaterial);
            if (enable) mats.Add(outlineMaterial);
            r.sharedMaterials = mats.ToArray();
        }
    }
}