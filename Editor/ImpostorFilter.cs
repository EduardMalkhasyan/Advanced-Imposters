using System;
using UnityEngine;

namespace AdvancedImposters.Editor
{
    public static class ImpostorFilter
    {
        private const int Threshold = 102;

        private struct Footprint
        {
            internal Vector3 Color;
            internal Vector3 Normal;
            internal float Depth;
            internal int Covered;
            internal int Area;
        }

        public static void Resolve(Color32[] pigment, Color32[] surface, int size, Texture2DArray colors, Texture2DArray normals, int slice, bool[] union)
        {
            ValidateMask(union, size);
            int count = size * size;
            bool hasNormals = (normals == null) == false;
            bool correctColorSize = pigment?.Length == count * 4;
            bool correctSurfaceSize = hasNormals == false || surface?.Length == count * 4;
            if (correctColorSize == false || correctSurfaceSize == false)
            {
                throw new ArgumentException("Each capture must be twice the output width and height.");
            }

            bool validColors = colors?.width == size && colors.height == size && slice >= 0 && slice < colors.depth;
            bool validSurface = hasNormals == false || (normals.width == size && normals.height == size &&
                slice < normals.depth && normals.mipmapCount == colors?.mipmapCount);
            if (validColors == false || validSurface == false)
            {
                throw new ArgumentException("The capture does not match the output texture arrays.");
            }

            Footprint[] samples = new Footprint[count];
            int covered = 0;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;
                    int source = y * size * 4 + x * 2;
                    ref Footprint pixel = ref samples[index];
                    pixel.Area = 4;
                    for (int row = 0; row < 2; row++)
                    {
                        for (int column = 0; column < 2; column++)
                        {
                            int offset = source + row * size * 2 + column;
                            Color32 color = pigment[offset];
                            if (color.a == 0)
                            {
                                continue;
                            }

                            pixel.Covered++;
                            pixel.Color += new Vector3(color.r, color.g, color.b);
                            if (hasNormals)
                            {
                                Color32 detail = surface[offset];
                                pixel.Normal += new Vector3(detail.r * 2 - 255, detail.g * 2 - 255, detail.b * 2 - 255);
                                pixel.Depth += detail.a;
                            }
                        }
                    }

                    if (pixel.Covered > 0)
                    {
                        union[index] = true;
                    }

                    if (pixel.Covered >= 2)
                    {
                        covered++;
                    }
                }
            }

            int width = size;
            int[] histogram = new int[256];
            for (int level = 0; level < colors.mipmapCount; level++)
            {
                Color32[] albedo = new Color32[width * width];
                Color32[] details = hasNormals ? new Color32[albedo.Length] : null;
                Array.Clear(histogram, 0, histogram.Length);
                int visible = 0;
                for (int i = 0; i < albedo.Length; i++)
                {
                    ref Footprint source = ref samples[i];
                    int alpha = Mathf.RoundToInt(255.0f * source.Covered / source.Area);
                    histogram[alpha]++;
                    if (alpha >= Threshold)
                    {
                        visible++;
                    }

                    Footprint value = source.Covered == 0 ? Border(samples, width, i) : source;
                    float inverse = 1.0f / Mathf.Max(1, value.Covered);
                    Vector3 rgb = value.Color * inverse;
                    albedo[i] = new Color32(Channel(rgb.x), Channel(rgb.y), Channel(rgb.z), (byte)alpha);
                    if (hasNormals)
                    {
                        Vector3 unit = value.Normal.sqrMagnitude > 0.0f ? value.Normal.normalized : Vector3.forward;
                        Vector3 normal = (unit + Vector3.one) * 127.5f;
                        byte depth = value.Covered > 0 ? Channel(value.Depth * inverse) : (byte)128;
                        details[i] = new Color32(Channel(normal.x), Channel(normal.y), Channel(normal.z), depth);
                    }
                }

                int target = (int)(((long)covered * albedo.Length + count / 2) / count);
                MatchCoverage(albedo, histogram, visible, target);
                colors.SetPixels32(albedo, slice, level);
                if (hasNormals)
                {
                    normals.SetPixels32(details, slice, level);
                }

                if (level + 1 < colors.mipmapCount)
                {
                    width = Reduce(samples, width);
                }
            }
        }

        public static Mesh Trim(bool[] union, int size, Bounds bounds)
        {
            ValidateMask(union, size);
            int left = size;
            int right = 0;
            int bottom = size;
            int top = 0;
            int sumMin = 2 * size;
            int sumMax = 0;
            int differenceMin = size;
            int differenceMax = -size;
            for (int i = 0; i < union.Length; i++)
            {
                if (union[i] == false)
                {
                    continue;
                }

                int x = i % size;
                int y = i / size;
                left = Math.Min(left, x - 1);
                right = Math.Max(right, x + 2);
                bottom = Math.Min(bottom, y - 1);
                top = Math.Max(top, y + 2);
                sumMin = Math.Min(sumMin, x + y - 2);
                sumMax = Math.Max(sumMax, x + y + 4);
                differenceMin = Math.Min(differenceMin, x - y - 3);
                differenceMax = Math.Max(differenceMax, x - y + 3);
            }

            bool empty = left > right;
            left = empty ? 0 : Math.Max(0, left);
            right = empty ? size : Math.Min(size, right);
            bottom = empty ? 0 : Math.Max(0, bottom);
            top = empty ? size : Math.Min(size, top);
            Vector2[] shape = new Vector2[8];
            Vector2[] buffer = new Vector2[8];
            shape[0] = new Vector2(left, bottom);
            shape[1] = new Vector2(left, top);
            shape[2] = new Vector2(right, top);
            shape[3] = new Vector2(right, bottom);
            int length = 4;
            if (empty == false)
            {
                length = Cut(shape, buffer, length, new Vector2(1.0f, 1.0f), sumMax);
                length = Cut(buffer, shape, length, new Vector2(-1.0f, -1.0f), -sumMin);
                length = Cut(shape, buffer, length, new Vector2(1.0f, -1.0f), differenceMax);
                length = Cut(buffer, shape, length, new Vector2(-1.0f, 1.0f), -differenceMin);
            }

            Vector3[] positions = new Vector3[length];
            Vector2[] uv = new Vector2[length];
            int[] indices = new int[(length - 2) * 3];
            for (int i = 0; i < length; i++)
            {
                uv[i] = shape[i] / size;
                positions[i] = new Vector3(uv[i].x - 0.5f, uv[i].y - 0.5f, 0.0f);
                if (i >= 2)
                {
                    int first = (i - 2) * 3;
                    indices[first] = 0;
                    indices[first + 1] = i - 1;
                    indices[first + 2] = i;
                }
            }

            return new Mesh { name = "Impostor silhouette", vertices = positions, uv = uv, triangles = indices, bounds = bounds };
        }

        private static void ValidateMask(bool[] mask, int size)
        {
            if (size < 1 || (mask?.Length == (long)size * size) == false)
            {
                throw new ArgumentException("Expected a square silhouette mask.");
            }
        }

        private static byte Channel(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
        }

        private static void Accumulate(ref Footprint result, in Footprint pixel)
        {
            result.Color += pixel.Color;
            result.Normal += pixel.Normal;
            result.Depth += pixel.Depth;
            result.Covered += pixel.Covered;
            result.Area += pixel.Area;
        }

        private static Footprint Border(Footprint[] samples, int width, int index)
        {
            int x = index % width;
            int y = index / width;
            Footprint result = default;
            for (int row = Math.Max(0, y - 1); row <= Math.Min(width - 1, y + 1); row++)
            {
                for (int column = Math.Max(0, x - 1); column <= Math.Min(width - 1, x + 1); column++)
                {
                    Accumulate(ref result, samples[row * width + column]);
                }
            }

            return result;
        }

        private static int Reduce(Footprint[] samples, int width)
        {
            int next = Math.Max(1, width / 2);
            for (int y = 0; y < next; y++)
            {
                int bottom = y * width / next;
                int top = (y + 1) * width / next;
                for (int x = 0; x < next; x++)
                {
                    int left = x * width / next;
                    int right = (x + 1) * width / next;
                    Footprint result = default;
                    for (int row = bottom; row < top; row++)
                    {
                        for (int column = left; column < right; column++)
                        {
                            Accumulate(ref result, samples[row * width + column]);
                        }
                    }

                    samples[y * next + x] = result;
                }
            }

            return next;
        }

        private static void MatchCoverage(Color32[] pixels, int[] histogram, int visible, int target)
        {
            target = Math.Min(target, pixels.Length - histogram[0]);
            if (visible == target)
            {
                return;
            }

            bool promote = visible < target;
            int pivot = promote ? Threshold - 1 : Threshold;
            int difference = Math.Abs(target - visible);
            while (difference > histogram[pivot])
            {
                difference -= histogram[pivot];
                pivot += promote ? -1 : 1;
            }

            int carry = histogram[pivot] / 2;
            for (int i = 0; i < pixels.Length; i++)
            {
                int alpha = pixels[i].a;
                if (alpha == pivot)
                {
                    carry += difference;
                    if (carry >= histogram[pivot])
                    {
                        carry -= histogram[pivot];
                        pixels[i].a = promote ? (byte)(Threshold + 1) : (byte)(Threshold - 1);
                    }
                }
                else if (promote && alpha > pivot && alpha < Threshold)
                {
                    pixels[i].a = Threshold + 1;
                }
                else if (promote == false && alpha < pivot && alpha >= Threshold)
                {
                    pixels[i].a = Threshold - 1;
                }
            }
        }

        private static int Cut(Vector2[] source, Vector2[] result, int length, Vector2 normal, float limit)
        {
            int count = 0;
            Vector2 previous = source[length - 1];
            float before = Vector2.Dot(normal, previous) - limit;
            for (int i = 0; i < length; i++)
            {
                Vector2 current = source[i];
                float after = Vector2.Dot(normal, current) - limit;
                if ((before < 0.0f && after > 0.0f) || (before > 0.0f && after < 0.0f))
                {
                    result[count++] = previous + (current - previous) * (before / (before - after));
                }

                if (after <= 0.0f)
                {
                    result[count++] = current;
                }

                previous = current;
                before = after;
            }

            return count;
        }
    }
}
