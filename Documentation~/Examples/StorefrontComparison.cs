using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AdvancedImposters.Samples.Editor
{
    public static class StorefrontComparison
    {
        [MenuItem("Tools/Directional Impostor Unity/Build Three-Level Comparison")]
        private static void Build()
        {
            string source = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (EditorApplication.isPlayingOrWillChangePlaymode || Path.GetFileName(source) != "Storefront LOD.prefab")
            {
                throw new InvalidOperationException("In Edit Mode, select Storefront LOD.prefab from the Storefront sample.");
            }

            string folder = Path.GetDirectoryName(source).Replace('\\', '/');
            GameObject root = PrefabUtility.LoadPrefabContents(source);
            try
            {
                LODGroup group = root.GetComponent<LODGroup>();
                if (group == null || group.lodCount != 3)
                {
                    throw new InvalidOperationException("Use the generated three-level Storefront sample.");
                }

                Renderer[] renderers = group.GetLODs()[2].renderers;
                if (renderers.Length != 1 || renderers[0] == null)
                {
                    throw new InvalidOperationException("Use the original Storefront sample with a single far renderer.");
                }

                Renderer last = renderers[0];
                MeshFilter filter = last.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || filter.sharedMesh.GetIndexCount(0) != 30)
                {
                    throw new InvalidOperationException("Expected the ten-triangle Storefront shell.");
                }

                string output = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(folder, "LOD Comparison"));
                if (string.IsNullOrEmpty(output))
                {
                    throw new IOException("Could not create the LOD Comparison folder.");
                }

                group.fadeMode = LODFadeMode.None;
                Save(root, output, "With impostor");

                Mesh mesh = new FarMesh().Create();
                Texture2D palette = new Texture2D(16, 1, TextureFormat.RGBA32, false)
                {
                    name = "Storefront paint",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                int[] colors = { 0xC36949, 0xFFE8B5, 0x192D40, 0x345169, 0x6095A6, 0xFFBD64, 0x11736E, 0xDA372C, 0xA64432, 0x4F5663, 0xFBB740 };
                for (int i = 0; i < colors.Length; i++)
                {
                    int rgb = colors[i];
                    palette.SetPixel(i, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                }

                palette.Apply(false, true);
                Material paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                paint.SetTexture("_BaseMap", palette);
                paint.SetFloat("_Smoothness", 0.08f);
                AssetDatabase.CreateAsset(mesh, output + "/Low mesh.asset");
                AssetDatabase.CreateAsset(palette, output + "/Palette.asset");
                AssetDatabase.CreateAsset(paint, output + "/Low mesh.mat");
                filter.sharedMesh = mesh;
                last.sharedMaterial = paint;
                last.gameObject.name = "Low mesh";
                Save(root, output, "Classic");
                Debug.Log($"Comparison saved in {output}. Classic LOD 2 has {mesh.GetIndexCount(0) / 3} triangles.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Save(GameObject root, string folder, string name)
        {
            root.name = name;
            PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + name + ".prefab", out bool success);
            if (success == false)
            {
                throw new IOException("Could not save " + name);
            }
        }

        private enum Paint { Clay, Stone, Iron, Glass, ShopGlass, Honey, Teal, Red, Brick, Slate, Brass }

        private sealed class FarMesh
        {
            private readonly List<Vector3> positions = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> indices = new List<int>();
            private Quaternion wall;

            internal Mesh Create()
            {
                for (int side = 0; side < 4; side++)
                {
                    wall = Quaternion.Euler(0.0f, side * 90.0f, 0.0f);
                    int columns = side % 2 == 0 ? 4 : 3;
                    float width = columns == 4 ? 10.4f : 8.4f;
                    float depth = columns == 4 ? 4.2f : 5.2f;
                    Panel(Paint.Iron, 0, 0.0f, width, 0.38f, depth);
                    Panel(side < 2 ? Paint.Teal : Paint.Brick, 0, 0.38f, width, 3.08f, depth);
                    Panel(Paint.Stone, 0, 3.46f, width, 0.28f, depth);
                    Panel(Paint.Clay, 0, 3.74f, width, 9.03f, depth);
                    Panel(Paint.Stone, 0, 12.77f, width, 0.73f, depth);
                    for (int col = 0; col < columns; col++)
                    {
                        float x = ((col + 0.5f) / columns - 0.5f) * (width - 0.4f);
                        for (int row = 0; row < 3; row++)
                        {
                            float y = 5.26f + row * 2.89f;
                            bool lit = (side * 17 + col * 3 + row) % 5 == 1;
                            Panel(lit ? Paint.Honey : Paint.Glass, x, y - 1.0f, 1.45f, 2.0f, depth + 0.05f);
                            Panel(Paint.Stone, x, y - 1.15f, 1.75f, 0.15f, depth + 0.07f);
                        }
                    }

                    if (side >= 2)
                    {
                        Panel(Paint.Iron, 0, 0.0f, 3.2f, 2.85f, depth + 0.04f);
                        continue;
                    }

                    for (int i = -1; i <= 1; i++)
                    {
                        bool door = side == 0 && i == 0;
                        Panel(door ? Paint.Brass : Paint.ShopGlass, i * width * 0.29f, door ? 0.0f : 0.72f,
                            door ? 1.75f : width * 0.24f, door ? 2.7f : 1.9f, depth + 0.06f);
                    }

                    Panel(Paint.Red, 0, 2.78f, width - 0.75f, 0.47f, depth + 0.13f);
                }

                wall = Quaternion.Euler(90.0f, 0.0f, 0.0f);
                Panel(Paint.Slate, 0, -4.2f, 10.4f, 8.4f, 13.5f);
                wall = Quaternion.Euler(-90.0f, 0.0f, 0.0f);
                Panel(Paint.Iron, 0, -4.2f, 10.4f, 8.4f, 0.0f);
                Mesh mesh = new Mesh { name = "Low mesh" };
                mesh.SetVertices(positions);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }

            private void Panel(Paint color, float x, float bottom, float width, float height, float depth)
            {
                int first = positions.Count;
                for (int n = 0; n < 4; n++)
                {
                    float u = n < 2 ? -0.5f : 0.5f;
                    float v = n == 1 || n == 2 ? 1.0f : 0.0f;
                    positions.Add(wall * new Vector3(x + u * width, bottom + v * height, -depth));
                    uv.Add(new Vector2(((int)color + 0.5f) / 16.0f, 0.5f));
                }

                indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }
    }
}
