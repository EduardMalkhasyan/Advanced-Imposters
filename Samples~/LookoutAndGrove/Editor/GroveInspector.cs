using UnityEditor;
using UnityEngine;

namespace AdvancedImposters.Samples.Editor
{
    [CustomEditor(typeof(ImpostorGrove))]
    public sealed class GroveInspector : UnityEditor.Editor
    {
        private static readonly string[] Modes = { "Before  ·  Meshes", "After  ·  Imposters" };

        public override bool RequiresConstantRepaint()
        {
            return Application.isPlaying;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ImpostorGrove grove = (ImpostorGrove)target;
            SerializedProperty use = serializedObject.FindProperty("useImpostors");
            SerializedProperty move = serializedObject.FindProperty("moveCamera");
            SerializedProperty distance = serializedObject.FindProperty("switchDistance");
            EditorGUILayout.LabelField("Compare the same forest", EditorStyles.boldLabel);
            use.boolValue = GUILayout.Toolbar(use.boolValue ? 1 : 0, Modes, GUILayout.Height(24.0f)) == 1;
            EditorGUILayout.PropertyField(move);
            using (new EditorGUI.DisabledScope(use.boolValue == false))
            {
                EditorGUILayout.PropertyField(distance, new GUIContent("Switch distance (m)"));
            }

            if (Application.isPlaying)
            {
                if (GUILayout.Button("Match README camera"))
                {
                    move.boolValue = false;
                    distance.floatValue = 40.0f;
                    grove.transform.SetPositionAndRotation(new Vector3(0.0f, 4.5f, -8.0f), Quaternion.Euler(4.0f, 3.0f, 0.0f));
                }

                DrawCounters(grove);
            }
            else
            {
                EditorGUILayout.HelpBox("Enter Play Mode to see the live comparison. Pause camera movement to compare one view.", MessageType.Info);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Source assets", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("tree"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("impostor"));
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawCounters(ImpostorGrove grove)
        {
            int baseline = grove.MeshOnlyTriangles;
            int saved = baseline - grove.Triangles;
            float ratio = baseline == 0 ? 0.0f : (float)saved / baseline;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Visible trees", $"{grove.NearCount:N0} meshes  ·  {grove.FarCount:N0} cards");
            EditorGUILayout.LabelField("Tree submissions", grove.Submissions.ToString("N0"));
            EditorGUILayout.LabelField("Mesh triangles", baseline.ToString("N0"));
            EditorGUILayout.LabelField("Drawn triangles", grove.Triangles.ToString("N0"));
            Rect bar = EditorGUILayout.GetControlRect(false, 21.0f);
            EditorGUI.ProgressBar(bar, Mathf.Clamp01(ratio), $"{ratio:P1} fewer tree triangles");
            EditorGUILayout.LabelField("Tree geometry only. Check frame time in Profiler.", EditorStyles.wordWrappedMiniLabel);
        }
    }
}
