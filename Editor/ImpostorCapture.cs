using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AdvancedImposters.Editor
{
    public sealed class ImpostorCapture : IDisposable
    {
        private readonly int size;
        private readonly RenderTexture target;
        private readonly Texture2D readback;
        private readonly Material paint;
        private readonly bool own;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly CommandBuffer commands = new CommandBuffer { name = "Bake impostor views" };

        public ImpostorCapture(int resolution, Material customCapture = null)
        {
            size = resolution;
            own = customCapture == null;
            paint = own ? new Material(Shader.Find("Hidden/Advanced Imposters/Capture")) : customCapture;
            target = RenderTexture.GetTemporary(size * 2, size * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            readback = new Texture2D(size * 2, size * 2, TextureFormat.RGBA32, false, true);
        }

        public void Render(ImpostorPart[] parts, Vector3 center, Vector3 span, int views, int rows, int offset, Texture2DArray colors, Texture2DArray surface, bool[] union)
        {
            for (int row = 0; row < rows; row++)
            {
                float pitch = rows == 1 ? 0.0f : 90.0f * row / (rows - 1);
                for (int i = 0; i < views; i++)
                {
                    Quaternion orientation = Quaternion.Euler(pitch, 360.0f * i / views, 0.0f);
                    RenderSlice(parts, center, orientation * Vector3.right * (2.0f / span.x),
                        orientation * Vector3.up * (2.0f / span.y), orientation * Vector3.forward / span.z,
                        offset + row * views + i, colors, surface, union);
                }
            }
        }

        internal void RenderSlice(ImpostorPart[] parts, Vector3 center, Vector3 right, Vector3 up, Vector3 forward,
            int slice, Texture2DArray colors, Texture2DArray surface, bool[] union)
        {
            block.Clear();
            Axis("_BakeRight", right, center);
            Axis("_BakeUp", up, center);
            Axis("_BakeForward", forward, center);
            Color32[] pigment = Draw(parts, 0.0f);
            if (Array.Exists(pigment, c => c.a > 0) == false)
            {
                throw new InvalidOperationException("No visible surface in impostor slice " + slice);
            }

            Color32[] data = surface == null ? null : Draw(parts, 1.0f);
            ImpostorFilter.Resolve(pigment, data, size, colors, surface, slice, union);
        }

        public void Dispose()
        {
            commands.Dispose();
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(readback);
            if (own)
            {
                Object.DestroyImmediate(paint);
            }
        }

        private void Axis(string key, Vector3 unit, Vector3 center)
        {
            block.SetVector(key, new Vector4(unit.x, unit.y, unit.z, -Vector3.Dot(unit, center)));
        }

        private Color32[] Draw(ImpostorPart[] parts, float channel)
        {
            RenderTexture previous = RenderTexture.active;
            try
            {
                commands.Clear();
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true, true, Color.clear);
                ShaderUtil.SetAsyncCompilation(commands, false);
                block.SetFloat("_BakeSurface", channel);
                foreach (ImpostorPart part in parts)
                {
                    if (own)
                    {
                        Bind(part.Source);
                    }

                    commands.DrawMesh(part.Mesh, part.Transform, paint, part.Submesh, 0, block);
                }

                ShaderUtil.RestoreAsyncCompilation(commands);
                Graphics.ExecuteCommandBuffer(commands);
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                return readback.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private void Bind(Material source)
        {
            string map = source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            string color = source.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            bool mapped = source.HasProperty(map);
            Vector2 scale = mapped ? source.GetTextureScale(map) : Vector2.one;
            Vector2 offset = mapped ? source.GetTextureOffset(map) : Vector2.zero;
            Texture texture = mapped ? source.GetTexture(map) : null;
            bool cut = source.IsKeywordEnabled("_ALPHATEST_ON") || (source.HasProperty("_AlphaClip") && source.GetFloat("_AlphaClip") > 0.5f);
            block.SetTexture("_BakeMap", texture == null ? Texture2D.whiteTexture : texture);
            block.SetVector("_BakeMap_ST", new Vector4(scale.x, scale.y, offset.x, offset.y));
            block.SetColor("_BakeTint", source.HasProperty(color) ? source.GetColor(color) : Color.white);
            block.SetFloat("_BakeCutoff", cut && source.HasProperty("_Cutoff") ? source.GetFloat("_Cutoff") : 0.0f);
        }
    }
}
