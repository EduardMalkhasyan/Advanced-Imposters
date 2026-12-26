using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace AdvancedImposters.Editor
{
    public sealed class ImpostorWindow : EditorWindow
    {
        private const string Menu = "Tools/Advanced Imposters/";
        private static readonly string[] Sizes = { "64 px", "128 px", "256 px", "512 px" };
        private static readonly int[] Values = { 64, 128, 256, 512 };
        [SerializeField] private GameObject source;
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
            ImpostorWindow window = GetWindow<ImpostorWindow>("Advanced Imposters");
            window.minSize = new Vector2(340.0f, 370.0f);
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
                Debug.Log("Created " + path, ImpostorAuthoring.Build(input, path));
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
            clip = (AnimationClip)EditorGUILayout.ObjectField("Loop (optional)", clip, typeof(AnimationClip), false);
            if (clip != null)
            {
                frames = EditorGUILayout.IntSlider("Loop frames", frames, 1, 32);
            }

            views = EditorGUILayout.IntSlider("Views around Y", views, 4, 32);
            rows = EditorGUILayout.IntSlider("Elevation rows", rows, 1, 5);
            resolution = EditorGUILayout.IntPopup("Per view", resolution, Sizes, Values);
            threshold = EditorGUILayout.Slider("Relative screen height", threshold, 0.005f, 0.5f);
            int count = clip == null ? 1 : frames;
            int layers = count * rows * views;
            double mib = layers * (double)resolution * resolution * 8.0 * 4.0 / (3.0 * 1048576.0);
            EditorGUILayout.LabelField($"{layers} slices     ~{mib:0.0} MiB in two RGBA32 arrays with mips");
            bool supported = SystemInfo.supports2DArrayTextures && layers <= Mathf.Min(256, SystemInfo.maxTextureArraySlices) &&
                             (long)layers * resolution * resolution <= 12582912;
            if (supported == false)
            {
                EditorGUILayout.HelpBox("Reduce the number of views, rows, frames or size. The limit is 256 slices and 12,582,912 pixels per array, subject to GPU support.", MessageType.Warning);
            }
            else if (mib > 64.0)
            {
                EditorGUILayout.HelpBox("Check the target device array limit and memory budget before baking.", MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(source == null || supported == false || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Bake LOD prefab…", GUILayout.Height(28.0f)))
                {
                    string path = Destination(source);
                    if (string.IsNullOrEmpty(path) == false)
                    {
                        ImpostorAuthoring.Build(source, path, views, rows, resolution, threshold, clip, count);
                        result = AssetDatabase.LoadAssetAtPath<ImpostorAsset>(Path.ChangeExtension(path, ".asset"));
                        shown = -1;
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

        private void DrawSlice()
        {
            surface = GUILayout.Toolbar(surface ? 1 : 0, new[] { "Albedo", "Surface" }) == 1;
            Texture2DArray array = surface ? result.Surface : result.Albedo;
            slice = Mathf.Clamp(slice, 0, array.depth - 1);
            slice = EditorGUILayout.IntSlider("Slice", slice, 0, array.depth - 1);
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
                Graphics.CopyTexture(array, slice, 0, preview, 0, 0);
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
