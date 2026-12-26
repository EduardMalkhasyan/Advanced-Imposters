using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public static class ImpostorAuthoring
    {
        public static GameObject Build(GameObject source, string prefabPath, int views = 12, int rows = 1,
            int resolution = 128, float transition = 0.08f, AnimationClip clip = null, int frames = 1)
        {
            if (source == null || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("Choose a source hierarchy in Edit Mode.");
            }

            if (frames < 1 || frames > 256 || (frames > 1 && (clip == null || clip.length <= 0.0f)))
            {
                throw new ArgumentException("Use 1 to 256 frames and assign a nonempty clip for multiple frames.");
            }

            if (float.IsNaN(transition) || transition <= 0.0f || transition >= 1.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(transition));
            }

            if (views < 1 || rows < 1 || checked(views * rows * frames) > 256)
            {
                throw new ArgumentException("Use 1 to 256 total view slices.");
            }

            string assetPath = CheckDestination(source, prefabPath);
            Scene scene = EditorSceneManager.NewPreviewScene();
            List<Mesh> poses = new List<Mesh>();
            try
            {
                GameObject root = Copy(source, scene);
                Renderer[] near = HighestDetail(root);
                GameObject sample = clip == null ? root : Copy(source, scene);
                Renderer[] targets = clip == null ? near : HighestDetail(sample);
                List<ImpostorPart[]> captures = new List<ImpostorPart[]>();
                for (int frame = 0; frame < frames; frame++)
                {
                    if (clip != null)
                    {
                        clip.SampleAnimation(sample, clip.length * frame / frames);
                    }

                    captures.Add(Collect(sample.transform, targets, poses));
                }

                float rate = frames > 1 ? frames / clip.length : 0.0f;
                ImpostorAsset asset = ImpostorBaker.Bake(assetPath, captures, views, rows, resolution, rate);
                return Save(root, near, asset, prefabPath, transition);
            }
            finally
            {
                foreach (Mesh mesh in poses)
                {
                    Object.DestroyImmediate(mesh);
                }

                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static string CheckDestination(GameObject source, string prefabPath)
        {
            if (string.IsNullOrEmpty(prefabPath) || prefabPath.StartsWith("Assets/", StringComparison.Ordinal) == false ||
                prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) == false ||
                prefabPath.Contains("/../") || prefabPath.Contains('\\') ||
                AssetDatabase.IsValidFolder(Path.GetDirectoryName(prefabPath).Replace('\\', '/')) == false)
            {
                throw new ArgumentException("Use a .prefab path in an existing folder under Assets.");
            }

            string assetPath = Path.ChangeExtension(prefabPath, ".asset");
            Object existing = AssetDatabase.LoadMainAssetAtPath(assetPath);
            GameObject prior = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            bool owned = false;
            if (prior != null && existing is ImpostorAsset asset && asset.Card != null)
            {
                foreach (MeshFilter filter in prior.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == asset.Card)
                    {
                        owned = true;
                        break;
                    }
                }
            }

            if ((File.Exists(assetPath) && existing is ImpostorAsset == false) || (File.Exists(prefabPath) && owned == false) ||
                string.Equals(AssetDatabase.GetAssetPath(source), prefabPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Choose another name. Both .prefab and .asset paths are reserved for the bake.");
            }

            return assetPath;
        }

        private static GameObject Copy(GameObject source, Scene scene)
        {
            GameObject root = Object.Instantiate(source, new InstantiateParameters { scene = scene });
            root.name = source.name;
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = source.transform.localScale;
            root.SetActive(true);
            return root;
        }

        private static Renderer[] HighestDetail(GameObject root)
        {
            foreach (LODGroup group in root.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] levels = group.GetLODs();
                if (group.enabled && levels.Length > 0)
                {
                    HashSet<Renderer> first = new HashSet<Renderer>(levels[0].renderers);
                    for (int i = 1; i < levels.Length; i++)
                    {
                        foreach (Renderer lower in levels[i].renderers)
                        {
                            if (lower != null && first.Contains(lower) == false && lower.transform.IsChildOf(root.transform))
                            {
                                lower.enabled = false;
                            }
                        }
                    }
                }

                Object.DestroyImmediate(group);
            }

            List<Renderer> active = new List<Renderer>();
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
                {
                    active.Add(renderer);
                }
            }

            if (active.Count == 0)
            {
                throw new ArgumentException("The source needs an active mesh or skinned mesh renderer.");
            }

            return active.ToArray();
        }

        private static ImpostorPart[] Collect(Transform root, Renderer[] renderers, List<Mesh> poses)
        {
            List<ImpostorPart> parts = new List<ImpostorPart>();
            foreach (Renderer renderer in renderers)
            {
                SkinnedMeshRenderer skin = renderer as SkinnedMeshRenderer;
                Mesh mesh = skin != null ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null || EditorUtility.IsPersistent(mesh) == false)
                {
                    throw new ArgumentException("Save the source mesh as an asset before baking " + renderer.name);
                }

                if (skin != null)
                {
                    mesh = new Mesh();
                    poses.Add(mesh);
                    skin.BakeMesh(mesh, false);
                }

                Matrix4x4 matrix = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < mesh.subMeshCount; index++)
                {
                    if (index >= materials.Length || materials[index] == null || EditorUtility.IsPersistent(materials[index]) == false)
                    {
                        throw new ArgumentException($"Assign a saved material to {renderer.name} submesh {index}.");
                    }

                    parts.Add(new ImpostorPart(mesh, index, matrix, materials[index]));
                }
            }

            return parts.ToArray();
        }

        private static GameObject Save(GameObject root, Renderer[] near, ImpostorAsset asset, string path, float transition)
        {
            root.name = Path.GetFileNameWithoutExtension(path);
            GameObject card = new GameObject("Far card") { layer = near[0].gameObject.layer };
            SceneManager.MoveGameObjectToScene(card, root.scene);
            card.transform.SetParent(root.transform, false);
            card.AddComponent<MeshFilter>().sharedMesh = asset.Card;
            MeshRenderer renderer = card.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = asset.Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(transition, near), new LOD(0.0f, new Renderer[] { renderer }) });
            group.localReferencePoint = asset.Bounds.center;
            group.size = Mathf.Max(asset.Bounds.size.x, Mathf.Max(asset.Bounds.size.y, asset.Bounds.size.z));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (success == false || prefab == null)
            {
                throw new IOException("Failed to write " + path);
            }

            return prefab;
        }
    }
}
