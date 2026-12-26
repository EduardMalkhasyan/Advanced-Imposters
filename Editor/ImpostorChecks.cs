using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public static class ImpostorChecks
    {
        [MenuItem("Tools/Advanced Imposters/Run Bake Checks")]
        private static void RunChecks()
        {
            Debug.Log(Validate());
        }

        public static string Validate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Run the checks in Edit Mode.");
            }

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ImpostorCheck.asset");
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.hideFlags = HideFlags.HideAndDontSave;
            Material red = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Material green = new Material(red);
            try
            {
                red.SetColor("_BaseColor", Color.red);
                green.SetColor("_BaseColor", Color.green);
                Mesh cube = block.GetComponent<MeshFilter>().sharedMesh;
                ImpostorPart basePart = new ImpostorPart(cube, 0, Matrix4x4.identity, red);
                ImpostorPart marker = new ImpostorPart(cube, 0, Matrix4x4.TRS(new Vector3(0.3f, 0.78f, 0.0f), Quaternion.identity, Vector3.one * 0.52f), green);
                ImpostorPart[][] samples = { new[] { basePart, marker }, new[] { basePart } };
                CheckPixels(samples[0]);
                ImpostorAsset asset = ImpostorBaker.Bake(path, samples, 8, 3, 64, 4.0f);
                Require(asset.Albedo.depth == 48 && asset.Surface.depth == 48 && asset.Albedo.mipmapCount == 7, "View layout");
                Require(asset.Card.GetIndexCount(0) >= 6 && asset.Card.GetIndexCount(0) <= 18, "Card triangulation");
                Require(asset.Material.enableInstancing && asset.Material.shader.isSupported && ShaderUtil.ShaderHasError(asset.Material.shader) == false, "Shader");
                Mesh original = asset.Card;
                Texture2DArray old = asset.Albedo;
                ImpostorAsset second = ImpostorBaker.Bake(path, samples, 4, 1, 32, 5.0f);
                Require(original == second.Card && old == second.Albedo && old.depth == 8 && old.width == 32, "Rebake identity");
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ImpostorAsset loaded = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(path);
                Require(loaded.Surface != null && loaded.Material.GetTexture("_Pigment") == loaded.Albedo && loaded.Material.GetTexture("_Normals") == loaded.Surface, "Material bindings");
                Require(loaded.Material.GetVector("_Layout") == new Vector4(4, 1, 2, 5), "Animation settings");
                Require(AssetDatabase.LoadAllAssetsAtPath(path).Length == 5, "Stale subassets");
                bool rejected = false;
                try
                {
                    ImpostorBaker.Bake(path, samples, 16, 9, 64);
                }
                catch (ArgumentException)
                {
                    rejected = true;
                }

                Require(rejected && loaded.Albedo.depth == 8, "Oversized bake rejection");
                return "Passed GPU capture, orientation, silhouettes, depth, normals, mips, animation, limits and in-place rebake.";
            }
            finally
            {
                Object.DestroyImmediate(red);
                Object.DestroyImmediate(green);
                Object.DestroyImmediate(block);
                if (File.Exists(path) && AssetDatabase.LoadAssetAtPath<ImpostorAsset>(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        private static void CheckPixels(ImpostorPart[] parts)
        {
            Texture2DArray color = ImpostorBaker.ArrayTexture(32, 4, "Test color");
            Texture2DArray surface = ImpostorBaker.ArrayTexture(32, 4, "Test surface");
            Mesh hull = null;
            try
            {
                using ImpostorCapture capture = new ImpostorCapture(32);
                bool[] union = new bool[1024];
                capture.Render(parts, Vector3.zero, Vector3.one * 2.4f, 4, 1, 0, color, surface, union);
                Color32[] front = color.GetPixels32(0, 0);
                Color32[] back = color.GetPixels32(2, 0);
                Require(front[26 * 32 + 20].g > 200 && back[26 * 32 + 11].g > 200, "Vertical orientation or view winding");
                Require(front[1].a == 0 && front[16 * 32 + 16].r > 220, "Transparent margin and albedo");
                Color32 normal = surface.GetPixels32(0, 0)[16 * 32 + 16];
                Require(normal.b < 15 && normal.a > 60 && normal.a < 100, "Visible normal and linear depth");
                Require(color.GetPixels32(0, 2)[4 * 8 + 4].a > 102, "Coverage at mip two");
                hull = ImpostorFilter.Trim(union, 32, new Bounds(Vector3.zero, Vector3.one));
                Vector2[] uvs = hull.uv;
                for (int i = 0; i < union.Length; i++)
                {
                    if (union[i] == false)
                    {
                        continue;
                    }

                    Vector2 point = new Vector2(i % 32 + 0.5f, i / 32 + 0.5f) / 32.0f;
                    for (int j = 0; j < uvs.Length; j++)
                    {
                        Vector2 edge = uvs[(j + 1) % uvs.Length] - uvs[j];
                        Vector2 offset = point - uvs[j];
                        Require(edge.x * offset.y - edge.y * offset.x <= 0.0001f, "Silhouette clipped a covered texel");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(hull);
                Object.DestroyImmediate(color);
                Object.DestroyImmediate(surface);
            }
        }

        private static void Require(bool passed, string label)
        {
            if (passed == false)
            {
                throw new InvalidOperationException("Impostor check failed. " + label);
            }
        }
    }
}
