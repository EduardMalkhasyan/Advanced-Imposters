using UnityEditor;
using UnityEngine;

namespace AdvancedImposters.Editor
{
    [CustomEditor(typeof(ImpostorBudget))]
    public sealed class ImpostorBudgetEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        public override void OnInspectorGUI()
        {
            ImpostorBudget monitor = (ImpostorBudget)target;
            serializedObject.Update();
            SerializedProperty budget = serializedObject.FindProperty("triangleTarget");
            EditorGUILayout.PropertyField(serializedObject.FindProperty("view"));
            EditorGUILayout.PropertyField(budget);
            if (budget.intValue > 0)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("minimumScale"));
                EditorGUILayout.HelpBox("This soft target adjusts child LOD Group sizes for all cameras in Play Mode. Disable to restore the original distances.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField("Monitor only. Enter a triangle target to allow earlier switches.", EditorStyles.wordWrappedMiniLabel);
            }

            serializedObject.ApplyModifiedProperties();
            if (Application.isPlaying == false || monitor.isActiveAndEnabled == false)
            {
                EditorGUILayout.HelpBox("Place this on a parent of baked prefabs. Enable it and press Play to see the estimate.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Camera estimate", EditorStyles.boldLabel);
            if (monitor.HasCamera == false || monitor.GroupCount == 0)
            {
                EditorGUILayout.HelpBox(monitor.HasCamera ? "No baked LOD Groups found under this object." : "Assign a camera or tag one MainCamera.", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.LabelField("In view / tracked", $"{monitor.VisibleGroups:N0} / {monitor.GroupCount:N0}");
                EditorGUILayout.LabelField("In transition", $"{monitor.BlendingGroups:N0}");
                EditorGUILayout.LabelField("Full mesh triangles", $"{monitor.FullTriangles:N0}");
                EditorGUILayout.LabelField("Current triangles", $"{monitor.EstimatedTriangles:N0}");
                long delta = monitor.FullTriangles - monitor.EstimatedTriangles;
                double saved = monitor.FullTriangles == 0 ? 0.0 : (double)delta / monitor.FullTriangles;
                EditorGUILayout.LabelField("Saved triangles", $"{delta:N0}  ({saved:P1})");
                EditorGUILayout.LabelField("LOD bias × scale", $"{QualitySettings.lodBias:0.##} × {monitor.DistanceScale:0.##}");
                if (budget.intValue > 0 && monitor.EstimatedTriangles > budget.intValue)
                {
                    EditorGUILayout.HelpBox("Above target. Close models and overlapping LODs can exceed the budget.", MessageType.Warning);
                }

                EditorGUILayout.LabelField("Includes spatial fade overlap. Excludes occlusion, shadows, extra passes and forced LODs.", EditorStyles.wordWrappedMiniLabel);
            }

            if (GUILayout.Button("Refresh groups"))
            {
                monitor.Refresh();
            }
        }
    }
}
