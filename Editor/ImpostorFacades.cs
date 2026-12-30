using System.Collections.Generic;
using UnityEngine;

namespace AdvancedImposters.Editor
{
    internal static class ImpostorFacades
    {
        private static readonly Vector3[] Outward = { Vector3.back, Vector3.left, Vector3.forward, Vector3.right, Vector3.up };

        internal static int Count => Outward.Length;

        internal static bool HasInsetCorners(Texture2DArray colors)
        {
            int size = colors.width;
            int threshold = Mathf.Max(2, size / 32);
            for (int face = 0; face < Count - 1; face++)
            {
                var pixels = colors.GetPixelData<Color32>(0, face);
                int run = 0;
                for (int row = 0; row < size; row++)
                {
                    int start = row * size;
                    bool inset = pixels[start].a < 102 || pixels[start + size - 1].a < 102;
                    run = inset ? run + 1 : 0;
                    if (run >= threshold)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static Mesh Bake(ImpostorCapture capture, ImpostorPart[] parts, Bounds box, Texture2DArray colors, Texture2DArray surface, bool[] union)
        {
            Vector3[] corners = new Vector3[Count * 4];
            Vector3[] normals = new Vector3[corners.Length];
            List<Vector3> coordinates = new List<Vector3>(corners.Length);
            int[] triangles = new int[Count * 6];
            for (int face = 0; face < Count; face++)
            {
                Vector3 normal = Outward[face];
                Vector3 up = normal == Vector3.up ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(normal, up);
                float width = Mathf.Abs(Vector3.Dot(box.size, right));
                float height = Mathf.Abs(Vector3.Dot(box.size, up));
                float depth = Mathf.Abs(Vector3.Dot(box.size, normal));
                capture.RenderSlice(parts, box.center, right * (2.0f / width), up * (2.0f / height),
                    -normal / (depth * 1.01f), face, colors, surface, union);

                int start = face * 4;
                Vector3 center = box.center + normal * (depth * 0.5f);
                for (int j = 0; j < 4; j++)
                {
                    float u = j < 2 ? 0.0f : 1.0f;
                    float v = j == 0 || j == 3 ? 0.0f : 1.0f;
                    corners[start + j] = center + right * ((u - 0.5f) * width) + up * ((v - 0.5f) * height);
                    normals[start + j] = normal;
                    coordinates.Add(new Vector3(u, v, face));
                }

                int index = face * 6;
                triangles[index] = start;
                triangles[index + 1] = start + 1;
                triangles[index + 2] = start + 2;
                triangles[index + 3] = start;
                triangles[index + 4] = start + 2;
                triangles[index + 5] = start + 3;
            }

            Mesh shell = new Mesh { name = "Facade shell", vertices = corners, normals = normals, triangles = triangles, bounds = box };
            shell.SetUVs(0, coordinates);
            return shell;
        }
    }
}
