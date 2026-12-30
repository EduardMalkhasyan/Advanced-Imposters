using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public static class ImpostorChecks
    {
        [MenuItem("Tools/Directional Impostor Unity/Run Bake Checks")]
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

            string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "ImpostorCheck_" + Guid.NewGuid().ToString("N")));
            Require(string.IsNullOrEmpty(folder) == false, "Temporary asset folder");
            string path = folder + "/Card.asset";
            Scene scene = default;
            Material red = null;
            Material green = null;
            try
            {
                scene = EditorSceneManager.NewPreviewScene();
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(block, scene);
                red = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                green = new Material(red);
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
                Expect<ArgumentException>(() => ImpostorBaker.Bake(path, samples, 16, 9, 64), "Oversized bake");
                Expect<ArgumentException>(() => ImpostorBaker.Bake(path, samples, building: true), "Animated facade");
                Require(loaded.Albedo.depth == 8, "Rejected bake changed existing data");
                CheckRoof(samples[0]);
                AssetDatabase.CreateAsset(red, folder + "/Brick.mat");
                bool astc = SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4);
                CheckBuilding(folder, scene, cube, red, astc);
                CheckSliceMips();
                CheckSharing(folder, samples[0], astc);
                string compression = astc ? "ASTC 4×4 rebake passed." : "ASTC unsupported. Verified rejection.";
                return "Passed GPU capture, orientation, silhouettes, depth, normals, mips, slice sharing, animation, limits, rebakes, building shell, roof, LODs and crossfade. " + compression;
            }
            finally
            {
                if (scene.IsValid())
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }

                if (red != null && EditorUtility.IsPersistent(red) == false)
                {
                    Object.DestroyImmediate(red);
                }

                Object.DestroyImmediate(green);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        private static void CheckSliceMips()
        {
            Texture2DArray source = ImpostorBaker.ArrayTexture(16, 3, "Mip test");
            Texture2DArray packed = null;
            try
            {
                int last = source.mipmapCount - 1;
                for (int mip = 0; mip <= last; mip++)
                {
                    int size = source.width >> mip;
                    Color32[] pixels = new Color32[size * size];
                    for (int slice = 0; slice < source.depth; slice++)
                    {
                        if (mip == last && slice == 2)
                        {
                            pixels[0].a = 1;
                        }

                        source.SetPixels32(pixels, slice, mip);
                    }
                }

                packed = ImpostorBaker.CompactSlices(source, out int[] indices);
                Require(packed.depth == 2 && indices[0] == 0 && indices[1] == 0 && indices[2] == 1, "Single-byte difference in the smallest mip");
                Require(packed.GetPixels32(0, last)[0].a == 0 && packed.GetPixels32(1, last)[0].a == 1, "Preserved mip bytes");
                Require(ImpostorBaker.CompactSlices(packed, out int[] identity) == packed && identity[0] == 0 && identity[1] == 1, "Unique slices stay in place");
            }
            finally
            {
                if (packed != source)
                {
                    Object.DestroyImmediate(packed);
                }

                Object.DestroyImmediate(source);
            }
        }

        private static void CheckSharing(string folder, ImpostorPart[] pose, bool astc)
        {
            string path = folder + "/Shared.asset";
            ImpostorPart[][] frames = { pose, pose };
            ImpostorBaker.Bake(path, frames, 4, 2, 32, 4.0f, shareSlices: true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            ImpostorAsset asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(path);
            Texture2D map = asset.Material.GetTexture("_SliceMap") as Texture2D;
            Require(asset.Material.GetFloat("_Mapped") == 1.0f && map != null && map.width == 16 && map.height == 1, "Reimported slice map");
            Require(asset.Views == 4 && asset.Rows == 2 && asset.Frames == 2 && asset.Albedo.depth <= 8 && asset.Surface.depth <= 8, "Repeated frame storage");
            Color32[] pairs = map.GetPixels32();
            for (int i = 0; i < 8; i++)
            {
                Require(pairs[i].r < asset.Albedo.depth && pairs[i].g < asset.Surface.depth, "Mapped array bounds");
                Require(pairs[i].r == pairs[i + 8].r && pairs[i].g == pairs[i + 8].g, "Repeated frame mapping");
            }

            Texture2DArray albedo = asset.Albedo;
            Texture2DArray surface = asset.Surface;
            ImpostorBaker.Bake(path, frames, 4, 2, 32, 4.0f, compress: astc, shareSlices: true);
            Require(asset.Material.GetTexture("_SliceMap") == map && AssetDatabase.LoadAllAssetsAtPath(path).Length == 6, "Reused slice map");
            ImpostorBaker.Bake(path, frames, 4, 2, 32, 4.0f, shareSlices: false);
            Require(asset.Albedo == albedo && asset.Surface == surface && albedo.depth == 16 && surface.depth == 16, "Restored unshared arrays");
            Require(asset.Material.GetFloat("_Mapped") == 0.0f && AssetDatabase.LoadAllAssetsAtPath(path).Length == 5, "Removed stale slice map");
        }

        private static void CheckRoof(ImpostorPart[] parts)
        {
            Texture2DArray color = ImpostorBaker.ArrayTexture(32, 5, "Facade color");
            Texture2DArray surface = ImpostorBaker.ArrayTexture(32, 5, "Facade surface");
            Mesh shell = null;
            try
            {
                using ImpostorCapture capture = new ImpostorCapture(32);
                Bounds bounds = new Bounds(new Vector3(0.03f, 0.27f, 0.0f), new Vector3(1.06f, 1.54f, 1.0f));
                shell = ImpostorFacades.Bake(capture, parts, bounds, color, surface, new bool[1024]);
                Require(ImpostorFacades.HasInsetCorners(color), "Inset walls need a continuous side silhouette");
                Color32[] roof = color.GetPixels32(4, 0);
                Require(roof[16 * 32 + 24].g > 200 && roof[16 * 32 + 4].r > 200, "Roof projection and occlusion");
                Require(surface.GetPixels32(4, 0)[16 * 32 + 24].g > 240, "Roof normal");
            }
            finally
            {
                Object.DestroyImmediate(shell);
                Object.DestroyImmediate(color);
                Object.DestroyImmediate(surface);
            }
        }

        private static void CheckBuilding(string folder, Scene scene, Mesh cube, Material material, bool astc)
        {
            string prefabPath = folder + "/Building.prefab";
            string assetPath = folder + "/Building.asset";
            GameObject source = new GameObject("Building");
            SceneManager.MoveGameObjectToScene(source, scene);
            Renderer near = Level(source, "Detailed", cube, material, new Vector3(3.0f, 6.0f, 2.0f));
            Renderer mid = Level(source, "Simplified", cube, material, Vector3.one * 8.0f);
            LODGroup original = source.AddComponent<LODGroup>();
            original.fadeMode = LODFadeMode.CrossFade;
            original.animateCrossFading = false;
            original.SetLODs(new[]
            {
                new LOD(0.5f, new[] { near }) { fadeTransitionWidth = 0.1f },
                new LOD(0.2f, new[] { mid })
            });

            Expect<ArgumentException>(() => ImpostorAuthoring.Build(source, prefabPath, transition: 0.6f), "Overlapping thresholds");
            Expect<ArgumentOutOfRangeException>(() => ImpostorAuthoring.Build(source, prefabPath, fadeWidth: -0.1f), "Negative fade width");
            GameObject prefab = ImpostorAuthoring.Build(source, prefabPath, resolution: 32, transition: 0.08f, fadeWidth: 0.25f, building: true);
            Require(original.lodCount == 2 && Mathf.Approximately(original.GetLODs()[1].screenRelativeTransitionHeight, 0.2f), "Source LODs changed");
            LODGroup group = prefab.GetComponent<LODGroup>();
            LOD[] levels = group.GetLODs();
            Require(levels.Length == 3 && levels[0].renderers[0].name == near.name && levels[1].renderers[0].name == mid.name, "Preserved LOD renderers");
            Require(Mathf.Approximately(levels[0].screenRelativeTransitionHeight, 0.5f) && Mathf.Approximately(levels[1].screenRelativeTransitionHeight, 0.08f)
                && levels[2].screenRelativeTransitionHeight == 0.0f, "Appended LOD thresholds");
            Require(group.fadeMode == LODFadeMode.CrossFade && group.animateCrossFading == false &&
                Mathf.Approximately(levels[0].fadeTransitionWidth, 0.1f) && Mathf.Approximately(levels[1].fadeTransitionWidth, 0.25f), "Spatial crossfade widths");

            ImpostorAsset asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(assetPath);
            Require(asset.Views == 5 && asset.Rows == 1 && asset.Frames == 1 && asset.FramesPerSecond == 0.0f, "Static facade settings");
            Require(asset.Bounds.size == near.transform.localScale && asset.Card.bounds == asset.Bounds, "Only LOD zero defines the shell");
            Require(asset.Card.vertexCount == 20 && asset.Card.GetIndexCount(0) == 30, "Ten-triangle facade");
            Require(asset.Material.GetVector("_FacadeSize") == Vector4.zero, "Solid walls keep individual views");
            Require(asset.Material.enableInstancing && asset.Material.shader.isSupported && ShaderUtil.ShaderHasError(asset.Material.shader) == false, "Facade shader");
            Renderer far = levels[2].renderers[0];
            Require(far.sharedMaterial == asset.Material && far.GetComponent<MeshFilter>().sharedMesh == asset.Card, "Prefab asset references");
            List<Vector3> coords = new List<Vector3>();
            asset.Card.GetUVs(0, coords);
            for (int i = 0; i < 20; i++)
            {
                Require(coords[i].z == i / 4, "Facade texture slice");
            }

            Require(AssetDatabase.CopyAsset(assetPath, folder + "/Standalone.asset"), "Standalone asset fixture");
            Expect<IOException>(() => ImpostorAuthoring.Build(source, folder + "/Standalone.prefab"), "Unpaired asset");
            Material finish = asset.Material;
            Mesh shell = asset.Card;
            Texture2DArray albedo = asset.Albedo;
            Texture2DArray surface = asset.Surface;
            Expect<ArgumentException>(() => ImpostorAuthoring.Build(prefab, folder + "/Nested.prefab"), "Recursively baked prefab");
            if (astc == false)
            {
                Expect<NotSupportedException>(() => ImpostorAuthoring.Build(source, prefabPath, compress: true, building: true), "Unsupported ASTC");
            }

            GameObject rebuilt = ImpostorAuthoring.Build(source, prefabPath, resolution: 64, compress: astc, building: true);
            Require(rebuilt.GetComponent<LODGroup>().fadeMode == LODFadeMode.None, "Crossfade opt-out");
            Require(asset.Material == finish && asset.Card == shell && asset.Albedo == albedo && asset.Surface == surface, "Rebake references");
            Require(AssetDatabase.LoadAllAssetsAtPath(assetPath).Length == 5, "Duplicate facade subassets");
            TextureFormat format = astc ? TextureFormat.ASTC_4x4 : TextureFormat.RGBA32;
            foreach (Texture2DArray array in new[] { albedo, surface })
            {
                Require(array.format == format && array.depth == 5 && array.width == 64 && array.mipmapCount == 7, "Rebaked texture layout");
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(assetPath);
            Require(asset.Albedo.format == format && asset.Surface.format == format && asset.Material.GetTexture("_Pigment") == asset.Albedo &&
                asset.Material.GetTexture("_Normals") == asset.Surface, "Reimported array bindings");
            albedo = asset.Albedo;
            surface = asset.Surface;
            ImpostorAuthoring.Build(source, prefabPath, resolution: 32, building: true);
            Require(asset.Albedo == albedo && asset.Surface == surface && albedo.format == TextureFormat.RGBA32 &&
                surface.format == TextureFormat.RGBA32 && albedo.width == 32 && surface.mipmapCount == 6, "Restore uncompressed format");
        }

        private static Renderer Level(GameObject root, string name, Mesh mesh, Material material, Vector3 scale)
        {
            GameObject level = new GameObject(name);
            SceneManager.MoveGameObjectToScene(level, root.scene);
            level.transform.SetParent(root.transform, false);
            level.transform.localScale = scale;
            level.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = level.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void Expect<T>(Action action, string label) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }

            throw new InvalidOperationException("Impostor check did not reject input. " + label);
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
