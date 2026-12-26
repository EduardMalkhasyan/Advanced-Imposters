using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public static class ImpostorBaker
    {
        public static ImpostorAsset Bake(string assetPath, IReadOnlyList<ImpostorPart[]> frames, int views = 12, int rows = 1, int resolution = 128, float framesPerSecond = 0.0f,
            bool compress = false, bool building = false)
        {
            if (building)
            {
                if (frames?.Count != 1 || framesPerSecond != 0.0f)
                {
                    throw new ArgumentException("A facade requires one static model.");
                }

                views = ImpostorFacades.Count;
                rows = 1;
            }

            if (frames == null || frames.Count < 1 || views < 1 || rows < 1 || resolution < 16 || resolution > 1024 ||
                Mathf.IsPowerOfTwo(resolution) == false || framesPerSecond < 0.0f)
            {
                throw new ArgumentException("Invalid frame count, view layout, rate or resolution.");
            }

            int slices = checked(views * rows * frames.Count);
            if (slices > Mathf.Min(256, SystemInfo.maxTextureArraySlices) || (long)resolution * resolution * slices > 12582912)
            {
                throw new ArgumentException("Use at most 256 slices and 12 megapixels per array.");
            }

            if (assetPath.StartsWith("Assets/", StringComparison.Ordinal) == false || Path.GetExtension(assetPath) != ".asset" || assetPath.Contains(".."))
            {
                throw new ArgumentException("Choose an .asset path under Assets.");
            }

            ImpostorAsset asset = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(assetPath);
            if (asset == null && File.Exists(assetPath))
            {
                throw new IOException("Unrelated asset at " + assetPath);
            }

            Shader shader = Shader.Find(building ? "Advanced Imposters/Facade" : "Advanced Imposters/Directional");
            if (shader == null || ShaderUtil.ShaderHasError(shader))
            {
                throw new InvalidOperationException("Check the Directional Impostor Unity shader imports before baking.");
            }

            if (compress && SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) == false)
            {
                throw new NotSupportedException("This editor GPU lacks ASTC 4×4 support. Bake uncompressed textures instead.");
            }

            Bounds box = Measure(frames);
            if (building && Mathf.Min(box.size.x, box.size.y, box.size.z) < 0.0001f)
            {
                throw new ArgumentException("A facade needs width, height and depth.");
            }

            float diameter = box.size.magnitude * 1.05f;
            float width = new Vector2(box.size.x, box.size.z).magnitude * 1.05f;
            Vector3 span = new Vector3(width, rows == 1 ? box.size.y * 1.05f : diameter, diameter);
            if (Mathf.Min(span.x, span.y) < 0.0001f)
            {
                throw new ArgumentException("Cannot bake a zero-sized model.");
            }

            bool[] union = new bool[resolution * resolution];
            Texture2DArray colors = ArrayTexture(resolution, slices, "Color and coverage");
            Texture2DArray surface = ArrayTexture(resolution, slices, "Normals and depth");
            Mesh hull = null;
            Material finish = null;
            try
            {
                using ImpostorCapture capture = new ImpostorCapture(resolution);
                if (building)
                {
                    hull = ImpostorFacades.Bake(capture, frames[0], box, colors, surface, union);
                }
                else
                {
                    for (int i = 0; i < frames.Count; i++)
                    {
                        capture.Render(frames[i], box.center, span, views, rows, i * views * rows, colors, surface, union);
                    }

                    hull = ImpostorFilter.Trim(union, resolution, new Bounds(box.center, Vector3.one * Mathf.Sqrt(span.x * span.x + span.y * span.y)));
                }

                colors = Finish(colors, compress);
                surface = Finish(surface, compress);
                finish = new Material(shader) { name = building ? "Facade LOD" : "Directional LOD", enableInstancing = true };
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<ImpostorAsset>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                colors = Store(asset, colors, asset.Albedo);
                surface = Store(asset, surface, asset.Surface);
                hull = Store(asset, hull, asset.Card);
                finish.SetTexture("_Pigment", colors);
                finish.SetTexture("_Normals", surface);
                if (building == false)
                {
                    finish.SetVector("_Center", box.center);
                    finish.SetVector("_Span", span);
                    finish.SetVector("_Layout", new Vector4(views, rows, frames.Count, framesPerSecond));
                }

                finish = Store(asset, finish, asset.Material);
                asset.Configure(hull, finish, colors, surface, box, views, rows, frames.Count, framesPerSecond);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                return asset;
            }
            finally
            {
                Release(colors);
                Release(surface);
                Release(hull);
                Release(finish);
            }
        }

        public static Texture2DArray ArrayTexture(int size, int count, string name)
        {
            return new Texture2DArray(size, size, count, TextureFormat.RGBA32, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
        }

        public static T Store<T>(Object root, T fresh, T old) where T : Object
        {
            if (old == null)
            {
                AssetDatabase.AddObjectToAsset(fresh, root);
                return fresh;
            }

            if (AssetDatabase.GetAssetPath(old) != AssetDatabase.GetAssetPath(root))
            {
                throw new InvalidOperationException("Refusing to replace data from another asset.");
            }

            EditorUtility.CopySerialized(fresh, old);
            EditorUtility.SetDirty(old);
            Object.DestroyImmediate(fresh);
            return old;
        }

        private static Texture2DArray Finish(Texture2DArray source, bool compress)
        {
            if (compress == false)
            {
                source.Apply(false, true);
                return source;
            }

            const TextureFormat format = TextureFormat.ASTC_4x4;
            Texture2DArray result = new Texture2DArray(source.width, source.height, source.depth, format, true, true)
            {
                name = source.name,
                wrapMode = source.wrapMode,
                filterMode = source.filterMode
            };
            try
            {
                for (int slice = 0; slice < source.depth; slice++)
                {
                    CompressSlice(source, result, slice);
                }

                result.Apply(false, true);
                Release(source);
                return result;
            }
            catch
            {
                Release(result);
                throw;
            }
        }

        private static void CompressSlice(Texture2DArray source, Texture2DArray target, int slice)
        {
            Texture2D image = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true, true);
            try
            {
                for (int mip = 0; mip < source.mipmapCount; mip++)
                {
                    image.SetPixelData(source.GetPixelData<byte>(mip, slice), mip);
                }

                image.Apply(false, false);
                EditorUtility.CompressTexture(image, target.format, TextureCompressionQuality.Normal);
                if (image.format != target.format || image.mipmapCount != source.mipmapCount)
                {
                    throw new InvalidOperationException("ASTC compression did not retain every mip level.");
                }

                for (int mip = 0; mip < source.mipmapCount; mip++)
                {
                    target.SetPixelData(image.GetPixelData<byte>(mip), mip, slice);
                }
            }
            finally
            {
                Release(image);
            }
        }

        private static void Release(Object value)
        {
            if (value != null && EditorUtility.IsPersistent(value) == false)
            {
                Object.DestroyImmediate(value);
            }
        }

        private static Bounds Measure(IReadOnlyList<ImpostorPart[]> frames)
        {
            Bounds box = default;
            bool found = false;
            foreach (ImpostorPart[] frame in frames)
            {
                if (frame == null || frame.Length == 0)
                {
                    throw new ArgumentException("An animation frame has no geometry.");
                }

                foreach (ImpostorPart part in frame)
                {
                    if (part.Mesh == null || part.Source == null || part.Submesh < 0 || part.Submesh >= part.Mesh.subMeshCount)
                    {
                        throw new ArgumentException("Missing mesh, material or submesh.");
                    }

                    Bounds b = part.Mesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                        Vector3 point = part.Transform.MultiplyPoint3x4(p);
                        if (found == false)
                        {
                            box = new Bounds(point, Vector3.zero);
                            found = true;
                        }

                        box.Encapsulate(point);
                    }
                }
            }

            return box;
        }
    }
}
