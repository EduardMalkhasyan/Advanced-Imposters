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
    public static class ImpostorExamples
    {
        private const string Menu = "Tools/Directional Impostor Unity/Build Lookout and Grove";

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Build the examples in Edit Mode.");
            }

            if (HasUntitledScene())
            {
                throw new InvalidOperationException("Save the untitled scene with File > Save, then build the examples again.");
            }

            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ImpostorExamples");
            string guid = AssetDatabase.CreateFolder("Assets", Path.GetFileName(path));
            string folder = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(folder))
            {
                throw new IOException("Could not create " + path);
            }

            Scene prior = SceneManager.GetActiveScene();
            try
            {
                MakeScene(folder, "Lookout", Lookout);
                MakeScene(folder, "Grove", Grove);
            }
            finally
            {
                if (prior.IsValid() && prior.isLoaded)
                {
                    SceneManager.SetActiveScene(prior);
                }
            }

            return folder;
        }

        private static bool HasUntitledScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && string.IsNullOrEmpty(scene.path))
                {
                    return true;
                }
            }

            return false;
        }

        [MenuItem(Menu, true)]
        private static bool CanBuild()
        {
            return EditorApplication.isPlayingOrWillChangePlaymode == false;
        }

        [MenuItem(Menu)]
        private static void BuildFromMenu()
        {
            if (HasUntitledScene())
            {
                EditorUtility.DisplayDialog("Save your scene", "Choose File > Save for each untitled scene. Then build Lookout and Grove again.", "OK");
                return;
            }

            string folder = Build();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder));
            Debug.Log("Built Lookout and Grove in " + folder);
        }

        private static void MakeScene(string folder, string name, Action<string, Camera> Assemble)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                Camera view = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color32(169, 208, 218, 255);
                view.fieldOfView = 42.0f;
                view.farClipPlane = 350.0f;
                Light sun = new GameObject("Key light").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(43.0f, -38.0f, 0.0f);
                sun.color = new Color32(255, 237, 208, 255);
                sun.intensity = 1.3f;
                Assemble(folder, view);
                string path = folder + "/" + name + ".unity";
                if (EditorSceneManager.SaveScene(scene, path) == false)
                {
                    throw new IOException("Could not save " + path);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Lookout(string folder, Camera view)
        {
            Model tower = new Model();
            tower.Paint(folder, "Sandstone", 241, 225, 187);
            tower.Drum(0.22f, 2.3f, 0.44f);
            tower.Drum(1.08f, 1.86f, 1.34f);
            tower.Drum(3.42f, 1.48f, 1.28f);
            tower.Drum(5.03f, 1.18f, 0.36f);
            tower.Paint(folder, "Vermilion", 206, 63, 39);
            tower.Drum(2.26f, 1.68f, 1.08f);
            tower.Drum(4.45f, 1.32f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                tower.Drum(6.41f + i * 0.085f, 1.82f - 0.26f * i, 0.11f);
            }

            tower.Paint(folder, "Lantern", 255, 184, 64);
            tower.Drum(5.83f, 1.18f, 1.06f);
            tower.Paint(folder, "Iron", 33, 59, 68);
            tower.Drum(5.25f, 2.24f, 0.16f);
            tower.Drum(6.35f, 1.58f, 0.12f);
            tower.Drum(7.07f, 0.09f, 0.64f);
            tower.Box(new Vector3(0.0f, 0.87f, -0.92f), new Vector3(0.54f, 0.95f, 0.18f));
            tower.Box(new Vector3(0.25f, 7.24f, 0.0f), new Vector3(0.54f, 0.25f, 0.06f));
            for (int i = 0; i < 12; i++)
            {
                Quaternion turn = Quaternion.Euler(0.0f, i * 30.0f, 0.0f);
                tower.Add(PrimitiveType.Cube, turn * new Vector3(0.0f, 5.55f, 1.02f), new Vector3(0.055f, 0.49f, 0.055f), turn);
                tower.Add(PrimitiveType.Cube, turn * new Vector3(0.0f, 5.79f, 1.0f), new Vector3(0.56f, 0.06f, 0.06f), turn);
                if (i % 2 == 0)
                {
                    tower.Add(PrimitiveType.Cube, turn * new Vector3(0.0f, 5.83f, 0.59f), new Vector3(0.08f, 1.06f, 0.08f), turn);
                }

                if (i % 3 == 0)
                {
                    tower.Add(PrimitiveType.Cube, turn * new Vector3(0.0f, 3.38f, 0.73f), new Vector3(0.26f, 0.53f, 0.09f), turn);
                }
            }

            GameObject original = tower.Finish(folder, "Tower");
            ImpostorAsset asset = Bake(original, folder, "Tower", 24, 256);
            GameObject card = new GameObject("Right · impostor");
            card.AddComponent<MeshFilter>().sharedMesh = asset.Card;
            MeshRenderer far = card.AddComponent<MeshRenderer>();
            far.sharedMaterial = asset.Material;
            far.shadowCastingMode = ShadowCastingMode.Off;
            original.name = "Left · original";
            original.transform.position = Vector3.left * 2.8f;
            card.transform.position = Vector3.right * 2.8f;
            Material slate = Paint(folder, "Slate", 67, 95, 104);
            Plinth(slate, original.transform.position);
            Plinth(slate, card.transform.position);
            view.transform.position = new Vector3(0.0f, 4.3f, -13.2f);
            view.transform.LookAt(Vector3.up * 3.65f);
            using SerializedObject spin = new SerializedObject(view.gameObject.AddComponent<LookoutTurntable>());
            spin.FindProperty("original").objectReferenceValue = original.transform;
            spin.FindProperty("card").objectReferenceValue = card.transform;
            spin.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Plinth(Material material, Vector3 origin)
        {
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            platform.name = "Plinth";
            platform.transform.position = origin - Vector3.up * 0.12f;
            platform.transform.localScale = new Vector3(3.48f, 0.12f, 3.48f);
            platform.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(platform.GetComponent<Collider>());
        }

        private static void Grove(string folder, Camera view)
        {
            Model tree = new Model();
            tree.Paint(folder, "Bark", 106, 65, 46);
            tree.Drum(1.4f, 0.38f, 2.8f);
            for (int i = 0; i < 5; i++)
            {
                Quaternion heading = Quaternion.Euler(0.0f, i * 137.5f, 0.0f);
                tree.Add(PrimitiveType.Cylinder, heading * new Vector3(0.49f, 1.86f + i * 0.21f, 0.0f),
                    new Vector3(0.16f, 0.88f, 0.16f), heading * Quaternion.Euler(0.0f, 0.0f, -41.0f));
            }

            tree.Paint(folder, "Deep sage", 56, 109, 77);
            for (int i = 0; i < 7; i++)
            {
                Quaternion turn = Quaternion.Euler(0.0f, i * 137.5f, 0.0f);
                tree.Add(PrimitiveType.Sphere, turn * new Vector3(1.1f, 2.76f + i * 0.21f, 0.0f),
                    new Vector3(1.94f, 1.75f, 2.04f), turn);
            }

            tree.Paint(folder, "Sunlit sage", 131, 160, 77);
            tree.Add(PrimitiveType.Sphere, new Vector3(0.15f, 4.4f, 0.0f), new Vector3(2.82f, 2.29f, 2.63f), Quaternion.identity);
            tree.Add(PrimitiveType.Sphere, new Vector3(-0.85f, 4.12f, -0.57f), new Vector3(2.48f, 1.75f, 2.13f), Quaternion.identity);
            GameObject model = tree.Finish(folder, "Sage");
            ImpostorAsset asset = Bake(model, folder, "Sage", 12, 128);
            Object.DestroyImmediate(model);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Moss";
            floor.transform.position = new Vector3(0.0f, -0.1f, 120.0f);
            floor.transform.localScale = new Vector3(240.0f, 0.2f, 320.0f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = Paint(folder, "Moss", 138, 149, 98);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            view.transform.position = new Vector3(0.0f, 1.9f, -8.0f);
            view.fieldOfView = 58.0f;
            using SerializedObject grove = new SerializedObject(view.gameObject.AddComponent<ImpostorGrove>());
            grove.FindProperty("tree").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/Sage.prefab");
            grove.FindProperty("impostor").objectReferenceValue = asset;
            grove.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ImpostorAsset Bake(GameObject model, string folder, string name, int views, int size)
        {
            string path = folder + "/" + name;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(model, path + ".prefab");
            GameObject lod = ImpostorAuthoring.Build(prefab, path + " LOD.prefab", views, 1, size);
            ImpostorAsset asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(path + " LOD.asset");
            if (lod.GetComponent<LODGroup>().lodCount != 2 || asset == null || asset.Albedo.depth != views ||
                asset.Surface.depth != views || asset.Card == null || asset.Material == null)
            {
                throw new InvalidDataException("Incomplete LOD assets for " + name);
            }

            return asset;
        }

        private static Material Paint(string folder, string name, byte r, byte g, byte b)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = name,
                enableInstancing = true
            };
            material.SetColor("_BaseColor", new Color32(r, g, b, 255));
            material.SetFloat("_Smoothness", 0.09f);
            AssetDatabase.CreateAsset(material, folder + "/" + name + ".mat");
            return material;
        }

        private sealed class Model
        {
            private readonly List<Material> materials = new List<Material>();
            private readonly List<List<CombineInstance>> parts = new List<List<CombineInstance>>();

            internal void Paint(string folder, string name, byte r, byte g, byte b)
            {
                materials.Add(ImpostorExamples.Paint(folder, name, r, g, b));
                parts.Add(new List<CombineInstance>());
            }

            internal void Drum(float height, float diameter, float length)
            {
                Add(PrimitiveType.Cylinder, new Vector3(0.0f, height, 0.0f), new Vector3(diameter, length * 0.5f, diameter), Quaternion.identity);
            }

            internal void Box(Vector3 position, Vector3 size)
            {
                Add(PrimitiveType.Cube, position, size, Quaternion.identity);
            }

            internal void Add(PrimitiveType type, Vector3 position, Vector3 size, Quaternion rotation)
            {
                GameObject piece = GameObject.CreatePrimitive(type);
                Mesh mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                parts[parts.Count - 1].Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, size) });
                Object.DestroyImmediate(piece);
            }

            internal GameObject Finish(string folder, string name)
            {
                CombineInstance[] groups = new CombineInstance[parts.Count];
                Mesh result = new Mesh { name = name };
                try
                {
                    for (int i = 0; i < parts.Count; i++)
                    {
                        groups[i].mesh = new Mesh();
                        groups[i].mesh.CombineMeshes(parts[i].ToArray());
                    }

                    result.CombineMeshes(groups, false, false);
                    result.RecalculateBounds();
                    AssetDatabase.CreateAsset(result, folder + "/" + name + ".asset");
                }
                finally
                {
                    foreach (CombineInstance part in groups)
                    {
                        if (part.mesh != null)
                        {
                            Object.DestroyImmediate(part.mesh);
                        }
                    }
                }

                GameObject model = new GameObject(name);
                model.AddComponent<MeshFilter>().sharedMesh = result;
                MeshRenderer renderer = model.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials.ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return model;
            }
        }
    }
}
