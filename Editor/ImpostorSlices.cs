using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public static partial class ImpostorBaker
    {
        public static Texture2DArray CompactSlices(Texture2DArray source, out int[] indices)
        {
            if (source == null || source.isReadable == false || source.depth > 256 ||
                (source.format != TextureFormat.RGBA32 && source.format != TextureFormat.ASTC_4x4))
            {
                throw new ArgumentException("Use a readable RGBA32 or ASTC 4×4 array with at most 256 slices.", nameof(source));
            }

            indices = new int[source.depth];
            List<int> unique = new List<int>();
            Dictionary<int, List<int>> candidates = new Dictionary<int, List<int>>();
            for (int slice = 0; slice < source.depth; slice++)
            {
                int key = Fingerprint(source, slice);
                if (candidates.TryGetValue(key, out List<int> bucket) == false)
                {
                    bucket = new List<int>();
                    candidates.Add(key, bucket);
                }

                int index = unique.Count;
                foreach (int candidate in bucket)
                {
                    if (SameSlice(source, slice, unique[candidate]))
                    {
                        index = candidate;
                        break;
                    }
                }

                if (index == unique.Count)
                {
                    bucket.Add(index);
                    unique.Add(slice);
                }

                indices[slice] = index;
            }

            if (unique.Count == source.depth)
            {
                return source;
            }

            Texture2DArray result = new Texture2DArray(source.width, source.height, unique.Count, source.format,
                source.mipmapCount, source.isDataSRGB == false)
            {
                name = source.name,
                filterMode = source.filterMode,
                wrapModeU = source.wrapModeU,
                wrapModeV = source.wrapModeV,
                wrapModeW = source.wrapModeW,
                anisoLevel = source.anisoLevel,
                mipMapBias = source.mipMapBias
            };
            try
            {
                for (int target = 0; target < unique.Count; target++)
                {
                    for (int mip = 0; mip < source.mipmapCount; mip++)
                    {
                        result.SetPixelData(source.GetPixelData<byte>(mip, unique[target]), mip, target);
                    }
                }

                return result;
            }
            catch
            {
                Object.DestroyImmediate(result);
                throw;
            }
        }

        public static Texture2D SliceMap(int[] colors, int[] surfaces, bool keepReadable = false)
        {
            if (colors == null || surfaces == null || colors.Length != surfaces.Length || colors.Length < 1 || colors.Length > 256)
            {
                throw new ArgumentException("Provide one color and surface index per view, up to 256 views.");
            }

            Color32[] pairs = new Color32[colors.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                if ((uint)colors[i] >= pairs.Length || (uint)surfaces[i] >= pairs.Length)
                {
                    throw new ArgumentException("Invalid texture slice index.");
                }

                pairs[i] = new Color32((byte)colors[i], (byte)surfaces[i], 0, 255);
            }

            Texture2D map = new Texture2D(pairs.Length, 1, TextureFormat.RGBA32, false, true)
            {
                name = "Slice map",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            map.SetPixels32(pairs);
            map.Apply(false, keepReadable == false);
            return map;
        }

        private static int Fingerprint(Texture2DArray source, int slice)
        {
            var pixels = source.GetPixelData<uint>(0, slice);
            int stride = Mathf.Max(1, pixels.Length / 127);
            int value = 17;
            for (int i = 0; i < pixels.Length; i += stride)
            {
                value = unchecked(value * 31 + (int)pixels[i]);
            }

            return value;
        }

        private static bool SameSlice(Texture2DArray source, int first, int second)
        {
            for (int mip = source.mipmapCount - 1; mip >= 0; mip--)
            {
                var left = source.GetPixelData<uint>(mip, first);
                var right = source.GetPixelData<uint>(mip, second);
                for (int i = 0; i < left.Length; i++)
                {
                    if (left[i] != right[i])
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
