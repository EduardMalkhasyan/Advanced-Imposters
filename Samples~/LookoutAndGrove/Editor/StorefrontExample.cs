using System;
using System.Collections.Generic;
using System.IO;
using AdvancedImposters.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Samples.Editor
{
    public static class StorefrontExample
    {
        private const string Menu = "Tools/Directional Impostor Unity/Build Storefront";
        private const string Root = "Assets/ImpostorExamples";
        private const string Parts = "Storefront Parts";

        [MenuItem(Menu, true)]
        private static bool CanBuild()
        {
            return EditorApplication.isPlayingOrWillChangePlaymode == false;
        }

        [MenuItem(Menu)]
        private static void BuildFromMenu()
        {
            string folder = Build();
            Debug.Log("Open " + folder + "/Storefront.unity and press Play.");
        }

        public static string Build()
        {
            if (CanBuild() == false)
            {
                throw new InvalidOperationException("Build Storefront in Edit Mode.");
            }

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.isLoaded && string.IsNullOrEmpty(loaded.path))
                {
                    throw new InvalidOperationException("Save any untitled scenes before building Storefront.");
                }
            }

            string folder = OutputFolder();
            string parts = CreateFolder(folder, Parts);
            Scene prior = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                GameObject source = MakeSource(parts);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, folder + "/Storefront.prefab");
                Object.DestroyImmediate(source);
                GameObject baked = ImpostorAuthoring.Build(prefab, folder + "/Storefront LOD.prefab",
                    4, 1, 256, 0.08f, null, 1, 0.12f, false, true);
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(baked, scene);
                LODGroup group = model.GetComponent<LODGroup>();
                ImpostorAsset asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(folder + "/Storefront LOD.asset");
                if (group == null || group.lodCount != 3 || asset == null || asset.Card == null ||
                    asset.Card.GetIndexCount(0) != 30 || asset.Albedo.depth != 5 || asset.Surface.depth != 5)
                {
                    throw new InvalidDataException("Expected two source meshes and one five-face storefront shell.");
                }

                Stage(group);
                string path = folder + "/Storefront.unity";
                if (EditorSceneManager.SaveScene(scene, path) == false)
                {
                    throw new IOException("Could not save " + path);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (prior.IsValid() && prior.isLoaded)
                {
                    SceneManager.SetActiveScene(prior);
                }
            }

            return folder;
        }

        private static string OutputFolder()
        {
            if (AssetDatabase.IsValidFolder(Root) && Directory.Exists(Root + "/" + Parts) == false &&
                File.Exists(Root + "/Storefront.prefab") == false && File.Exists(Root + "/Storefront LOD.prefab") == false &&
                File.Exists(Root + "/Storefront LOD.asset") == false && File.Exists(Root + "/Storefront.unity") == false)
            {
                return Root;
            }

            return CreateFolder("Assets", Path.GetFileName(AssetDatabase.GenerateUniqueAssetPath(Root)));
        }

        private static string CreateFolder(string parent, string name)
        {
            string path = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, name));
            if (string.IsNullOrEmpty(path))
            {
                throw new IOException("Could not create " + parent + "/" + name);
            }

            return path;
        }

        private static void Stage(LODGroup group)
        {
            Camera view = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color32(184, 218, 228, 255);
            group.gameObject.AddComponent<ImpostorBudget>();
            view.fieldOfView = 42.0f;
            view.farClipPlane = 2100.0f;
            Quaternion rotation = Quaternion.Euler(16.0f, 28.0f, 0.0f);
            view.transform.SetPositionAndRotation(group.transform.TransformPoint(group.localReferencePoint) -
                rotation * Vector3.forward * 29.0f, rotation);
            Light sun = new GameObject("Afternoon sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(43.0f, 32.0f, 0.0f);
            sun.color = new Color32(255, 242, 215, 255);
            sun.intensity = 1.35f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.61f, 0.7f);
            using SerializedObject tour = new SerializedObject(view.gameObject.AddComponent<StorefrontTour>());
            tour.FindProperty("storefront").objectReferenceValue = group;
            tour.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject MakeSource(string folder)
        {
            GameObject source = new GameObject("Storefront");
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cube = piece.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(piece);
            Shop shop = new Shop(folder, cube);
            Renderer full = shop.Build(source, true);
            Renderer reduced = shop.Build(source, false);
            LODGroup group = source.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.34f, new[] { full }), new LOD(0.0f, new[] { reduced }) });
            group.RecalculateBounds();
            return source;
        }

        private enum Paint
        {
            Clay, Brick, DarkBrick, Limestone, Brass, Iron, Glass, LightGlass, Honey, Teal, Poppy, Leaf, Slate
        }

        private sealed class Shop
        {
            private readonly string folder;
            private readonly Mesh cube;
            private readonly Material[] colors;
            private readonly List<CombineInstance>[] shapes;
            private Quaternion side;
            private bool detailed;

            internal Shop(string path, Mesh box)
            {
                folder = path;
                cube = box;
                int[] palette =
                {
                    0xC36949, 0xE4885D, 0xA64432, 0xFFE8B5, 0xFBB740, 0x192D40, 0x345169,
                    0x6095A6, 0xFFBD64, 0x11736E, 0xDA372C, 0x56964F, 0x4F5663
                };
                colors = new Material[palette.Length];
                shapes = new List<CombineInstance>[palette.Length];
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    throw new InvalidOperationException("Install the Universal Render Pipeline to use this example.");
                }

                for (int i = 0; i < palette.Length; i++)
                {
                    int rgb = palette[i];
                    string name = ((Paint)i).ToString();
                    Material paint = new Material(shader) { name = name, enableInstancing = true };
                    paint.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                    paint.SetFloat("_Smoothness", 0.08f);
                    AssetDatabase.CreateAsset(paint, folder + "/" + name + ".mat");
                    colors[i] = paint;
                    shapes[i] = new List<CombineInstance>();
                }
            }

            internal Renderer Build(GameObject parent, bool full)
            {
                detailed = full;
                side = Quaternion.identity;
                Box(Paint.Clay, 0, 6.45f, 0, 10, 12.9f, 8);
                Box(Paint.Iron, 0, 0.19f, 0, 10.72f, 0.38f, 8.72f);
                Box(Paint.Limestone, 0, 3.6f, 0, 10.72f, 0.28f, 8.72f);
                Box(Paint.DarkBrick, 0, 12.62f, 0, 10.18f, 0.3f, 8.18f);
                Box(Paint.Limestone, 0, 12.95f, 0, 10.72f, 0.36f, 8.72f);
                Box(Paint.Slate, 0, 13.14f, 0, 10, 0.08f, 8);
                Roof();
                for (int wall = 0; wall < 4; wall++)
                {
                    side = Quaternion.Euler(0.0f, wall * 90.0f, 0.0f);
                    bool wide = wall % 2 == 0;
                    float extent = wide ? 5.0f : 4.0f;
                    float plane = wide ? 4.0f : 5.0f;
                    if (detailed)
                    {
                        Masonry(wall, extent, plane);
                    }

                    int count = wide ? 4 : 3;
                    for (int col = 0; col < count; col++)
                    {
                        float x = ((col + 0.5f) / count * 2.0f - 1.0f) * extent;
                        for (int row = 0; row < 3; row++)
                        {
                            Window(x, 5.26f + row * 2.89f, plane, wall * 17 + col * 3 + row);
                        }
                    }

                    if (wall < 2)
                    {
                        Cafe(extent, plane, wall == 0);
                    }
                    else
                    {
                        Service(extent, plane, wall == 2);
                    }
                }

                return Save(parent, full ? "Detailed" : "Reduced");
            }

            private void Box(Paint paint, float x, float y, float depth, float width, float height, float thickness, float pitch = 0.0f)
            {
                Vector3 p = side * new Vector3(x, y, -depth);
                Quaternion r = side * Quaternion.Euler(pitch, 0.0f, 0.0f);
                shapes[(int)paint].Add(new CombineInstance
                {
                    mesh = cube,
                    transform = Matrix4x4.TRS(p, r, new Vector3(width, height, thickness))
                });
            }

            private void Masonry(int wall, float extent, float d)
            {
                for (int row = 0; row < 32; row++)
                {
                    for (int col = 0; col < extent * 2.0f - 1; col++)
                    {
                        int seed = (col * 7 + row * 13 + wall * 3 + row * col) % 11;
                        if (seed < 3)
                        {
                            float x = col - extent + 0.65f + (row % 2) * 0.48f;
                            Box(seed == 0 ? Paint.DarkBrick : Paint.Brick, x, 3.9f + 0.27f * row, d, 0.88f, 0.2f, 0.04f);
                        }
                    }
                }

                for (int i = 0; i < 16; i++)
                {
                    float x = (i + 0.5f) * extent / 8.0f - extent;
                    Box(Paint.Limestone, x, 12.59f, d + 0.13f, 0.23f, 0.26f, 0.15f);
                }

                for (int i = 0; i < 15; i++)
                {
                    Box(Paint.Brick, extent - 0.15f, 4.0f + i * 0.58f, d + 0.01f, 0.37f, 0.33f, 0.11f);
                }
            }

            private void Window(float x, float y, float d, int key)
            {
                Paint pane = key % 5 == 1 ? Paint.Honey : Paint.Glass;
                Box(Paint.Iron, x, y, d + 0.04f, 1.49f, 2.05f, 0.1f);
                Box(pane, x, y, d + 0.09f, 1.23f, 1.8f, 0.05f);
                Box(Paint.Limestone, x, y - 1.05f, d + 0.12f, 1.78f, 0.15f, 0.35f);
                if (detailed == false)
                {
                    return;
                }

                Box(Paint.Limestone, x, y + 1.08f, d + 0.07f, 1.76f, 0.19f, 0.22f);
                Box(Paint.Limestone, x, y + 1.1f, d + 0.16f, 0.33f, 0.27f, 0.13f);
                Box(pane == Paint.Honey ? Paint.Brass : Paint.LightGlass, x, y + 0.56f, d + 0.12f, 1.22f, 0.67f, 0.03f);
                Box(Paint.Iron, x, y, d + 0.15f, 0.08f, 1.9f, 0.07f);
                Box(Paint.Iron, x, y + 0.22f, d + 0.15f, 1.35f, 0.1f, 0.07f);
                if (key % 4 != 1)
                {
                    return;
                }

                Box(Paint.Teal, x, y - 0.89f, d + 0.23f, 1.4f, 0.27f, 0.23f);
                for (int i = -2; i <= 2; i++)
                {
                    Box(Paint.Leaf, x + i * 0.25f, y - 0.67f, d + 0.24f, 0.26f, 0.23f, 0.19f);
                    Box(i % 2 == 0 ? Paint.Poppy : Paint.Brass, x + i * 0.26f, y - 0.51f, d + 0.25f, 0.16f, 0.16f, 0.15f);
                }
            }

            private void Cafe(float width, float d, bool entrance)
            {
                Box(Paint.Teal, 0, 1.85f, d + 0.04f, width * 2, 3.14f, 0.1f);
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * width * 0.61f;
                    bool door = entrance && i == 0;
                    float span = door ? 1.56f : width * 0.5f;
                    Box(door ? Paint.Brass : Paint.Iron, x, door ? 1.43f : 1.64f, d + 0.1f, span + 0.21f, door ? 2.76f : 2.14f, 0.12f);
                    Box(door ? Paint.Glass : Paint.LightGlass, x, 1.7f, d + 0.17f, span, 1.76f, 0.07f);
                    if (detailed)
                    {
                        Box(Paint.Iron, x, 1.67f, d + 0.22f, 0.1f, 1.96f, 0.09f);
                        Box(Paint.Iron, x, 2.14f, d + 0.22f, span, 0.12f, 0.09f);
                        Box(Paint.Limestone, x, 0.69f, d + 0.22f, span, 0.14f, 0.09f);
                    }
                }

                float stripe = (width * 2.0f - 0.48f) / 17.0f;
                for (int i = -8; i <= 8; i++)
                {
                    Paint color = i % 2 == 0 ? Paint.Poppy : Paint.Limestone;
                    Box(color, i * stripe, 3.03f, d + 0.17f, stripe, 0.13f, 0.44f, -51.0f);
                    if (detailed)
                    {
                        Box(color, i * stripe, 2.75f, d + 0.31f, stripe, 0.28f, 0.08f);
                    }
                }
            }

            private void Service(float width, float d, bool rear)
            {
                Box(Paint.DarkBrick, 0.0f, 1.91f, d + 0.02f, width * 2, 3.14f, 0.12f);
                Box(Paint.Iron, 0.0f, 1.43f, d + 0.12f, 3.2f, 2.86f, 0.14f);
                Box(rear ? Paint.Teal : Paint.Slate, 0.0f, 1.3f, d + 0.2f, 2.92f, 2.6f, 0.07f);
                if (detailed)
                {
                    for (int i = 0; i < 9; i++)
                    {
                        Box(Paint.Iron, 0.0f, 0.25f + i * 0.26f, d + 0.25f, 2.92f, 0.035f, 0.05f);
                    }

                    Box(Paint.Iron, -width + 0.37f, 6.6f, d + 0.18f, 0.15f, 12.42f, 0.15f);
                }
            }

            private void Roof()
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = corner % 2 == 0 ? 5.08f : -5.08f;
                    float depth = corner < 2 ? 4.08f : -4.08f;
                    Box(Paint.Teal, x, 1.92f, depth, 0.56f, 3.08f, 0.56f);
                    Box(Paint.DarkBrick, x, 8.255f, depth, 0.56f, 9.03f, 0.56f);
                }

                for (int i = -1; i <= 1; i += 2)
                {
                    Box(Paint.Limestone, i * 5.15f, 13.315f, 0.0f, 0.42f, 0.37f, 8.72f);
                    Box(Paint.Limestone, 0.0f, 13.315f, i * 4.15f, 9.88f, 0.37f, 0.42f);
                    Box(Paint.Iron, i * 2.4f, 13.29f, 1.2f, 2.2f, 0.28f, 2.2f);
                    Box(Paint.LightGlass, i * 2.4f, 13.44f, 1.2f, 1.87f, 0.04f, 1.87f);
                    Box(Paint.Limestone, i * 2.4f, 13.27f, -1.6f, 1.9f, 0.25f, 1.1f);
                    if (detailed)
                    {
                        for (int j = -4; j <= 4; j++)
                        {
                            Box(Paint.Iron, i * 2.4f + j * 0.18f, 13.4f, -1.6f, 0.08f, 0.1f, 0.86f);
                        }

                        for (int j = -1; j <= 1; j++)
                        {
                            Box(Paint.Iron, i * 2.4f + j * 0.46f, 13.46f, 1.2f, 0.09f, 0.07f, 1.99f);
                        }
                    }
                }
            }

            private Renderer Save(GameObject parent, string name)
            {
                List<Material> paints = new List<Material>();
                List<CombineInstance> groups = new List<CombineInstance>();
                Mesh result = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                try
                {
                    for (int i = 0; i < shapes.Length; i++)
                    {
                        if (shapes[i].Count == 0)
                        {
                            continue;
                        }

                        Mesh batch = new Mesh { indexFormat = IndexFormat.UInt32 };
                        groups.Add(new CombineInstance { mesh = batch, transform = Matrix4x4.identity });
                        batch.CombineMeshes(shapes[i].ToArray());
                        paints.Add(colors[i]);
                        shapes[i].Clear();
                    }

                    result.CombineMeshes(groups.ToArray(), false, false);
                    result.RecalculateBounds();
                    AssetDatabase.CreateAsset(result, folder + "/" + name + ".asset");
                }
                finally
                {
                    foreach (CombineInstance group in groups)
                    {
                        Object.DestroyImmediate(group.mesh);
                    }
                }

                GameObject model = new GameObject(name);
                model.transform.SetParent(parent.transform, false);
                model.AddComponent<MeshFilter>().sharedMesh = result;
                MeshRenderer renderer = model.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = paints.ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return renderer;
            }
        }
    }
}
