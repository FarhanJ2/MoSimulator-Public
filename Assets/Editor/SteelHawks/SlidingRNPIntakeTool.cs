using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class SlidingRnpIntakeTool : EditorWindow
{
    private Transform root;
    private Transform slider;
    private float angleBelowHorizontal = 19f;
    private bool extendsTowardFront = true;
    private float moveInches = 1f;

    [MenuItem("Tools/Steel Hawks/Sliding R&P Intake Tool")]
    private static void Open()
    {
        GetWindow<SlidingRnpIntakeTool>("R&P Intake");
    }

    private void OnGUI()
    {
        slider = (Transform)EditorGUILayout.ObjectField("Slider", slider, typeof(Transform), true);
        if (slider != null && root == null)
        {
            root = slider.root;
        }
        root = (Transform)EditorGUILayout.ObjectField("Robot Root", root, typeof(Transform), true);

        angleBelowHorizontal = EditorGUILayout.FloatField("Angle Below Horizontal", angleBelowHorizontal);
        extendsTowardFront = EditorGUILayout.Toggle("Extends Toward Front (+Z)", extendsTowardFront);

        if (slider == null || root == null)
        {
            EditorGUILayout.HelpBox("Assign the Slider (the object with the GenericJoint).", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Extend Direction", ExtendDirection().ToString("F3"));

        EditorGUILayout.Space();
        if (GUILayout.Button("Align Slider Axis To Rail"))
        {
            AlignAxis();
        }

        EditorGUILayout.Space();
        moveInches = EditorGUILayout.FloatField("Distance (in)", moveInches);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Retract (move in)"))
            {
                MoveAlongRail(-moveInches);
            }
            if (GUILayout.Button("Extend (move out)"))
            {
                MoveAlongRail(moveInches);
            }
        }
    }

    private Vector3 ExtendDirection()
    {
        var forward = extendsTowardFront ? root.forward : -root.forward;
        var a = angleBelowHorizontal * Mathf.Deg2Rad;
        return (forward * Mathf.Cos(a) - root.up * Mathf.Sin(a)).normalized;
    }

    private void MoveAlongRail(float inches)
    {
        Undo.RecordObject(slider, "Move Slider Along Rail");
        slider.position += ExtendDirection() * (inches * 0.0254f);
    }

    private void AlignAxis()
    {
        var targetRotation = Quaternion.LookRotation(ExtendDirection(), root.up);
        var mountName = slider.name + " Mount";

        Transform mount;
        if (slider.parent != null && slider.parent.name == mountName)
        {
            mount = slider.parent;
        }
        else
        {
            var go = new GameObject(mountName);
            Undo.RegisterCreatedObjectUndo(go, "Create Slider Mount");
            mount = go.transform;
            Undo.SetTransformParent(mount, slider.parent, "Create Slider Mount");
            mount.position = slider.position;
        }

        var children = new List<Transform>();
        foreach (Transform child in slider)
        {
            children.Add(child);
        }
        foreach (var child in children)
        {
            Undo.SetTransformParent(child, mount.parent, "Align Slider Axis");
        }

        Undo.RecordObject(mount, "Align Slider Axis");
        mount.rotation = targetRotation;

        Undo.SetTransformParent(slider, mount, "Align Slider Axis");
        Undo.RecordObject(slider, "Align Slider Axis");
        slider.localPosition = Vector3.zero;
        slider.localRotation = Quaternion.identity;

        foreach (var child in children)
        {
            Undo.SetTransformParent(child, slider, "Align Slider Axis");
        }

        Debug.Log($"Aligned {slider.name}: local Z now points along the rail ({ExtendDirection():F3})");
    }
}