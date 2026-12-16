using System.Collections.Generic;
using RobotFramework.Components;
using UnityEditor;
using UnityEngine;

public class SpindexerRollerTool : EditorWindow
{
    private Transform parent;
    private Transform center;
    private int count = 6;
    private float innerRadiusInches = 2f;
    private float outerRadiusInches = 10f;
    private float rollerRadiusInches = 1f;
    private float heightOffsetInches = 0f;

    [MenuItem("Tools/Steel Hawks/Spindexer Roller Tool")]
    private static void Open()
    {
        GetWindow<SpindexerRollerTool>("Spindexer Rollers");
    }

    private void OnGUI()
    {
        parent = (Transform)EditorGUILayout.ObjectField("Parent (Spindexer)", parent, typeof(Transform), true);
        center = (Transform)EditorGUILayout.ObjectField("Center (on floor)", center, typeof(Transform), true);
        count = EditorGUILayout.IntSlider("Roller Count", count, 2, 12);
        innerRadiusInches = EditorGUILayout.FloatField("Inner Radius (in)", innerRadiusInches);
        outerRadiusInches = EditorGUILayout.FloatField("Outer Radius (in)", outerRadiusInches);
        rollerRadiusInches = EditorGUILayout.FloatField("Roller Radius (in)", rollerRadiusInches);
        heightOffsetInches = EditorGUILayout.FloatField("Height Offset (in)", heightOffsetInches);

        using (new EditorGUI.DisabledScope(parent == null || center == null || outerRadiusInches <= innerRadiusInches))
        {
            if (GUILayout.Button("Generate"))
            {
                Generate();
            }
        }
    }

    private void Generate()
    {
        const float inch = 0.0254f;
        var up = center.up;
        var baseDir = Vector3.ProjectOnPlane(center.forward, up).normalized;
        if (baseDir.sqrMagnitude < 0.01f)
        {
            baseDir = Vector3.ProjectOnPlane(center.right, up).normalized;
        }

        var groupGo = new GameObject("SpindexerRollers");
        Undo.RegisterCreatedObjectUndo(groupGo, "Generate Spindexer Rollers");
        Undo.SetTransformParent(groupGo.transform, parent, "Generate Spindexer Rollers");
        groupGo.transform.position = center.position;
        groupGo.transform.rotation = center.rotation;

        float length = outerRadiusInches - innerRadiusInches;
        float midRadius = (innerRadiusInches + outerRadiusInches) * 0.5f;
        var rollers = new List<InteractionRoller>();

        for (int i = 0; i < count; i++)
        {
            var dir = Quaternion.AngleAxis(360f * i / count, up) * baseDir;

            var go = new GameObject($"SpinRoller {i + 1}");
            Undo.RegisterCreatedObjectUndo(go, "Generate Spindexer Rollers");
            Undo.SetTransformParent(go.transform, groupGo.transform, "Generate Spindexer Rollers");
            go.transform.position = center.position
                + dir * (midRadius * inch)
                + up * ((rollerRadiusInches + heightOffsetInches) * inch);
            go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(dir, up), up);

            var roller = Undo.AddComponent<InteractionRoller>(go);
            var so = new SerializedObject(roller);
            so.FindProperty("radius").floatValue = rollerRadiusInches;
            so.FindProperty("length").floatValue = length;
            so.ApplyModifiedProperties();
            rollers.Add(roller);
        }

        var group = Undo.AddComponent<RollerGroup>(groupGo);
        global::Editor.RollerGroups.Wire(group, rollers);

        Selection.activeGameObject = groupGo;
        Debug.Log($"Generated {count} spindexer rollers ({length:F1} in long, radius {rollerRadiusInches} in)");
    }
}