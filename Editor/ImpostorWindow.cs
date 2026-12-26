using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace AdvancedImposters.Editor
{
    public sealed class ImpostorWindow : EditorWindow
    {
        private const string Title = "Directional Impostor Unity";
        private const string Menu = "Tools/" + Title + "/";
        private const float DefaultFade = 0.02f;
        private enum Preset { Vegetation, Vehicle, Building, Custom }
        private static readonly string[] Sizes = { "64 px", "128 px", "256 px", "512 px" };
        private static readonly int[] Values = { 64, 128, 256, 512 };
        [SerializeField] private GameObject source;
        [SerializeField] private Preset preset;
        [SerializeField] private float fadeWidth = DefaultFade;
        [SerializeField] private float verticalFov = 60.0f;
        [SerializeField] private bool compress;
        [SerializeField] private bool shareSlices = true;
        [SerializeField] private AnimationClip clip;
        [SerializeField] private int frames = 8;
        [SerializeField] private int views = 12;
        [SerializeField] private int rows = 1;
        [SerializeField] private int resolution = 128;
        [SerializeField] private float threshold = 0.08f;
        [SerializeField] private ImpostorAsset result;
        private Vector2 scroll;
        private int slice;
        private bool surface;
        private Texture2D preview;
        private Texture2DArray displayed;
        private int shown = -1;

        [MenuItem(Menu + "Baker")]
        private static void Open()
        {
            ImpostorWindow window = GetWindow<ImpostorWindow>(Title);
            window.minSize = new Vector2(360.0f, 400.0f);
            if (Selection.activeGameObject != null)
            {
                window.source = Selection.activeGameObject;
            }

            if (Selection.activeObject is ImpostorAsset selected)
            {
                window.result = selected;
            }
        }

        [MenuItem(Menu + "Bake Selected", true)]
        private static bool CanBake()
        {
            return Selection.activeGameObject != null && EditorApplication.isPlayingOrWillChangePlaymode == false;
        }

        [MenuItem(Menu + "Bake Selected")]
        private static void QuickBake()
        {
            GameObject input = Selection.activeGameObject;
            string path = Destination(input);
            if (string.IsNullOrEmpty(path) == false)
            {
                try
                {
                    Debug.Log("Created " + path, ImpostorAuthoring.Build(input, path, fadeWidth: DefaultFade, shareSlices: true));
                }
                catch (System.Exception error)
                {
                    EditorUtility.DisplayDialog("Could not bake selection", error.Message, "OK");
                }
            }
        }

        private static string Destination(GameObject input)
        {
            string name = input.name;
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '-');
            }

            return EditorUtility.SaveFilePanelInProject("Bake LOD prefab", name + " LOD", "prefab",
                "Choose a location for the generated prefab and its companion asset.");
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            source = (GameObject)EditorGUILayout.ObjectField("Model or hierarchy", source, typeof(GameObject), true);
            Preset next = (Preset)EditorGUILayout.EnumPopup("Preset", preset);
            if (next != preset)
            {
                ApplyPreset(next);
            }

            bool building = preset == Preset.Building;
            if (building)
            {
                EditorGUILayout.HelpBox("For box-shaped buildings. Bakes four walls and a roof into 10 triangles. Align walls with the model’s local axes.", MessageType.Info);
            }
            else
            {
                clip = (AnimationClip)EditorGUILayout.ObjectField("Loop (optional)", clip, typeof(AnimationClip), false);
                if (clip != null)
                {
                    frames = EditorGUILayout.IntSlider("Loop frames", frames, 1, 32);
                }
            }

            EditorGUI.BeginChangeCheck();
            if (building == false)
            {
                views = EditorGUILayout.IntSlider("Views around Y", views, 4, 32);
                rows = EditorGUILayout.IntSlider("Elevation rows", rows, 1, 5);
            }

            resolution = EditorGUILayout.IntPopup(building ? "Per face" : "Per view", resolution, Sizes, Values);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Mesh to imposter", EditorStyles.boldLabel);
            threshold = EditorGUILayout.Slider("Screen height (%)", threshold * 100.0f, 0.5f, 50.0f) / 100.0f;
            fadeWidth = EditorGUILayout.Slider(new GUIContent("Fade width (%)", "Fraction of the outgoing LOD range. Set to zero for a hard switch."), fadeWidth * 100.0f, 0.0f, 100.0f) / 100.0f;
            if (EditorGUI.EndChangeCheck() && building == false)
            {
                preset = Preset.Custom;
            }

            verticalFov = EditorGUILayout.Slider("Vertical FOV (°)", verticalFov, 10.0f, 150.0f);
            string problem = DrawDistance();
            if (fadeWidth > 0.0f)
            {
                EditorGUILayout.LabelField("Enable LOD Cross Fade in URP and use compatible mesh shaders. Set fade width to 0 for a hard switch.", EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Texture budget", EditorStyles.boldLabel);
            compress = EditorGUILayout.Toggle("ASTC 4×4", compress);
            shareSlices = EditorGUILayout.Toggle(new GUIContent("Share identical slices",
                "Store byte-identical views once. Color and surface are compared separately across every mip."), shareSlices);
            AnimationClip loop = building ? null : clip;
            int count = loop == null ? 1 : frames;
            int layers = building ? ImpostorFacades.Count : count * rows * views;
            double mib = ImpostorBaker.SliceBytes(resolution, compress) * layers * 2.0 / 1048576.0;
            EditorGUILayout.LabelField($"{layers} slices   ·   {mib:0.00} MiB with mips" + (shareSlices ? " before sharing" : ""));
            if (compress)
            {
                EditorGUILayout.LabelField("Use only on targets with ASTC support.", EditorStyles.wordWrappedMiniLabel);
            }

            if (mib > 64.0)
            {
                EditorGUILayout.HelpBox("Check the texture memory budget on the target device.", MessageType.Warning);
            }

            problem ??= ValidateBake(layers, loop);
            if (problem != null)
            {
                EditorGUILayout.HelpBox(problem, MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(source == null || problem != null))
            {
                if (GUILayout.Button("Bake LOD prefab…", GUILayout.Height(28.0f)))
                {
                    string path = Destination(source);
                    if (string.IsNullOrEmpty(path) == false)
                    {
                        try
                        {
                            ImpostorAuthoring.Build(source, path, views, rows, resolution, threshold, loop, count, fadeWidth, compress, building, shareSlices);
                            result = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(Path.ChangeExtension(path, ".asset"));
                            shown = -1;
                        }
                        catch (System.Exception error)
                        {
                            EditorUtility.DisplayDialog("Could not bake prefab", error.Message, "OK");
                        }
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Inspect baked views", EditorStyles.boldLabel);
            result = (ImpostorAsset)EditorGUILayout.ObjectField("Asset", result, typeof(ImpostorAsset), false);
            if (result != null && result.Albedo != null && result.Surface != null)
            {
                DrawSlice();
            }

            EditorGUILayout.EndScrollView();
        }

        private void ApplyPreset(Preset value)
        {
            preset = value;
            if (value == Preset.Custom)
            {
                return;
            }

            views = value == Preset.Vehicle ? 24 : 12;
            rows = 1;
            resolution = value == Preset.Vegetation ? 128 : 256;
            threshold = value == Preset.Building ? 0.12f : value == Preset.Vehicle ? 0.06f : 0.08f;
            fadeWidth = DefaultFade;
        }

        private string ValidateBake(int layers, AnimationClip loop)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return "Exit Play Mode before baking.";
            }

            if (SystemInfo.supports2DArrayTextures == false)
            {
                return "Baking requires a GPU with texture array support.";
            }

            if (compress && SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) == false)
            {
                return "This editor GPU lacks ASTC support. Turn off ASTC 4×4.";
            }

            int limit = Mathf.Min(256, SystemInfo.maxTextureArraySlices);
            if (layers > limit || (long)layers * resolution * resolution > 12582912)
            {
                return $"Reduce views, rows, frames or resolution. Each array allows up to {limit} slices and 12,582,912 pixels.";
            }

            if (loop != null && frames > 1 && loop.length <= 0.0f)
            {
                return "Choose a nonempty animation clip.";
            }

            return null;
        }

        private string DrawDistance()
        {
            if (source == null)
            {
                EditorGUILayout.LabelField("Choose a model to estimate switch distance.", EditorStyles.miniLabel);
                return null;
            }

            LODGroup[] groups = source.GetComponentsInChildren<LODGroup>(true);
            float upper = 1.0f;
            float size;
            if (groups.Length == 0)
            {
                size = ModelSize();
            }
            else
            {
                LODGroup group = groups[0];
                if (groups.Length > 1 || group.gameObject != source || group.enabled == false)
                {
                    return "Select one enabled LOD Group at the root. Bake nested groups separately.";
                }

                LOD[] levels = group.GetLODs();
                if (levels.Length < 1 || levels.Length > 7)
                {
                    return "Use one to seven mesh levels to leave room for the imposter.";
                }

                if (levels.Length > 1)
                {
                    upper = levels[levels.Length - 2].screenRelativeTransitionHeight;
                    if (threshold >= upper)
                    {
                        return $"Set screen height below {upper * 100.0f:0.##}% to preserve the previous LOD.";
                    }
                }

                size = group.size;
            }

            Vector3 scale = source.transform.localScale;
            float worldSize = size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            if (worldSize <= 0.0f)
            {
                return "Choose a model with visible geometry and nonzero LOD size.";
            }

            float bias = QualitySettings.lodBias;
            float factor = worldSize * bias / (2.0f * Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad));
            float start = Mathf.Lerp(threshold, upper, fadeWidth);
            string distance = fadeWidth > 0.0f ? $"{factor / start:0.#} – {factor / threshold:0.#} m" : $"{factor / threshold:0.#} m";
            EditorGUILayout.LabelField($"≈ {distance}   ·   LOD bias {bias:0.##}×", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Perspective estimate at prefab scale, 1 unit = 1 m. Pose, quality and instance scale can change it. FOV affects this preview only.", EditorStyles.wordWrappedMiniLabel);
            return null;
        }

        private float ModelSize()
        {
            Bounds bounds = default;
            bool found = false;
            Matrix4x4 toRoot = source.transform.worldToLocalMatrix;
            foreach (Renderer renderer in source.GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled == false || (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) == false)
                {
                    continue;
                }

                Matrix4x4 matrix = toRoot * renderer.transform.localToWorldMatrix;
                Bounds box = renderer.localBounds;
                if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    box = filter.sharedMesh.bounds;
                }
                for (int i = 0; i < 8; i++)
                {
                    Vector3 point = matrix.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? box.min.x : box.max.x,
                        (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z));
                    if (found == false)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        found = true;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        }

        private void DrawSlice()
        {
            surface = GUILayout.Toolbar(surface ? 1 : 0, new[] { "Albedo", "Surface" }) == 1;
            Texture2DArray array = surface ? result.Surface : result.Albedo;
            int count = result.Views * result.Rows * result.Frames;
            int stored = result.Albedo.depth + result.Surface.depth;
            int saved = count * 2 - stored;
            Texture2D map = saved > 0 && result.Material != null && result.Material.HasProperty("_SliceMap")
                ? result.Material.GetTexture("_SliceMap") as Texture2D : null;
            long bytes = ImpostorBaker.SliceBytes(array.width, array.format == TextureFormat.ASTC_4x4);
            double total = bytes * stored + (map == null ? 0 : 4 * map.width);
            EditorGUILayout.LabelField($"Stored {stored} of {2 * count} slices   ·   {total / 1048576.0:0.00} MiB");
            if (saved > 0 && (map == null || map.isReadable == false || map.width != count))
            {
                EditorGUILayout.HelpBox("Inspect the packed arrays directly or rebake to preview individual views.", MessageType.Info);
                return;
            }

            slice = EditorGUILayout.IntSlider("Slice", Mathf.Clamp(slice, 0, count - 1), 0, count - 1);
            if ((SystemInfo.copyTextureSupport & CopyTextureSupport.DifferentTypes) == 0)
            {
                EditorGUILayout.HelpBox("Inspect the array subasset on this GPU.", MessageType.Info);
                return;
            }

            if (displayed != array || preview == null || shown != slice)
            {
                ReleasePreview();
                preview = new Texture2D(array.width, array.height, array.graphicsFormat, TextureCreationFlags.None)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                int storedSlice = slice;
                if (map != null)
                {
                    Color32 pair = map.GetPixel(slice, 0);
                    storedSlice = surface ? pair.g : pair.r;
                }

                Graphics.CopyTexture(array, storedSlice, 0, preview, 0, 0);
                displayed = array;
                shown = slice;
            }

            Rect area = GUILayoutUtility.GetAspectRect(1.0f, GUILayout.MaxHeight(360.0f));
            if (surface)
            {
                EditorGUI.DrawPreviewTexture(area, preview, null, ScaleMode.ScaleToFit);
            }
            else
            {
                EditorGUI.DrawTextureTransparent(area, preview, ScaleMode.ScaleToFit);
            }
        }

        private void OnProjectChange()
        {
            shown = -1;
            Repaint();
        }

        private void OnDisable()
        {
            ReleasePreview();
        }

        private void ReleasePreview()
        {
            if (preview != null)
            {
                DestroyImmediate(preview);
            }

            displayed = null;
        }
    }
}
