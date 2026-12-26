using UnityEngine;

namespace AdvancedImposters.Editor
{
    public readonly struct ImpostorPart
    {
        internal Mesh Mesh { get; }
        internal int Submesh { get; }
        internal Matrix4x4 Transform { get; }
        internal Material Source { get; }

        public ImpostorPart(Mesh mesh, int submesh, Matrix4x4 localToRoot, Material source)
        {
            Mesh = mesh;
            Submesh = submesh;
            Transform = localToRoot;
            Source = source;
        }
    }
}
