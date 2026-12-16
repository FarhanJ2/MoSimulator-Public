using RobotFramework.Components;
using UnityEditor;
using UnityEngine;

public class BeltPlacerTool : EditorWindow
{
    private InteractionRoller belt;
    private Transform bottom;
    private Transform top;
    private float widthInches = 4f;
    private float thicknessInches = 0.25f;
    private float liftInches = 0.25f;
    private bool flipNormal;

    [MenuItem("Tools/Steel Hawks/Belt Placer")]
    private static void Open()
    {
        GetWindow<BeltPlacerTool>("Belt Placer");
    }

    private void OnGUI()
    {
        belt = (InteractionRoller)EditorGUILayout.ObjectField("Belt (Interaction Roller)", belt, typeof(InteractionRoller), true);
        bottom = (Transform)EditorGUILayout.ObjectField("Ramp Bottom", bottom, typeof(Transform), true);
        top = (Transform)EditorGUILayout.ObjectField("Ramp Top", top, typeof(Transform), true);
        widthInches = EditorGUILayout.FloatField("Width (in)", widthInches);
        thicknessInches = EditorGUILayout.FloatField("Thickness (in)", thicknessInches);
        liftInches = EditorGUILayout.FloatField("Lift Off Surface (in)", liftInches);
        flipNormal = EditorGUILayout.Toggle("Flip Surface Side", flipNormal);

        using (new EditorGUI.DisabledScope(belt == null || bottom == null || top == null))
        {
            if (GUILayout.Button("Place Belt"))
            {
                Place();
            }
        }
    }

    private void Place()
    {
        const float inch = 0.0254f;
        var up = belt.transform.root.up;
        var along = top.position - bottom.position;
        float lengthInches = along.magnitude / inch;
        var dir = along.normalized;

        var side = Vector3.Cross(up, dir).normalized;
        var normal = Vector3.Cross(dir, side).normalized;
        if (flipNormal) normal = -normal;

        Undo.RecordObject(belt.transform, "Place Belt");
        belt.transform.rotation = Quaternion.LookRotation(dir, normal);
        belt.transform.position = (bottom.position + top.position) * 0.5f + normal * (liftInches * inch);

        var so = new SerializedObject(belt);
        Undo.RecordObject(belt, "Place Belt");
        so.FindProperty("useBeltMode").boolValue = true;
        so.FindProperty("beltLength").floatValue = lengthInches;
        so.FindProperty("length").floatValue = widthInches;
        so.FindProperty("radius").floatValue = thicknessInches;
        so.FindProperty("maxSquish").floatValue = Mathf.Min(0.2f, thicknessInches * 0.8f);
        so.ApplyModifiedProperties();

        Debug.Log($"Placed belt: {lengthInches:F1} in long, {widthInches} in wide");
    }
}