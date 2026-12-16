using UnityEditor;
using UnityEngine;

public static class PivotTools
{
    [MenuItem("Tools/Steel Hawks/Move Parent Pivot To Selected Center")]
    private static void MoveParentPivot()
    {
        var selected = Selection.activeTransform;
        if (selected == null || selected.parent == null)
        {
            Debug.LogWarning("Select a child object (e.g. the turret gear).");
            return;
        }

        var renderers = selected.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogWarning("Selected object has no renderers.");
            return;
        }

        var bounds = renderers[0].bounds;
        foreach (var r in renderers)
            bounds.Encapsulate(r.bounds);

        var parent = selected.parent;
        Undo.RegisterFullObjectHierarchyUndo(parent.gameObject, "Move Pivot");

        var delta = bounds.center - parent.position;
        parent.position += delta;
        foreach (Transform child in parent)
            child.position -= delta;

        Debug.Log($"Moved {parent.name} pivot to {bounds.center}");
    }
}