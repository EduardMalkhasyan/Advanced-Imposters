using UnityEngine;

namespace AdvancedImposters
{
    [PreferBinarySerialization]
    public sealed class ImpostorAsset : ScriptableObject
    {
        [field: SerializeField] public Mesh Card { get; private set; }
        [field: SerializeField] public Material Material { get; private set; }
        [field: SerializeField] public Texture2DArray Albedo { get; private set; }
        [field: SerializeField] public Texture2DArray Surface { get; private set; }
        [field: SerializeField] public Bounds Bounds { get; private set; }
        [field: SerializeField] public int Views { get; private set; }
        [field: SerializeField] public int Rows { get; private set; }
        [field: SerializeField] public int Frames { get; private set; }
        [field: SerializeField] public float FramesPerSecond { get; private set; }

        #region Editor
#if UNITY_EDITOR
        public void Configure(Mesh mesh, Material material, Texture2DArray color, Texture2DArray surface, Bounds bounds, int views, int rows, int frames, float speed)
        {
            RefreshTypeName();
            Card = mesh;
            Material = material;
            Albedo = color;
            Surface = surface;
            Bounds = bounds;
            Views = views;
            Rows = rows;
            Frames = frames;
            FramesPerSecond = speed;
        }

        private void RefreshTypeName()
        {
            using UnityEditor.SerializedObject data = new UnityEditor.SerializedObject(this);
            UnityEditor.SerializedProperty identifier = data.FindProperty("m_EditorClassIdentifier");
            if (identifier == null || string.IsNullOrEmpty(identifier.stringValue))
            {
                return;
            }

            System.Type type = typeof(ImpostorAsset);
            string current = type.Assembly.GetName().Name + "::" + type.FullName;
            if (identifier.stringValue != current)
            {
                identifier.stringValue = current;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }
#endif
        #endregion
    }
}
