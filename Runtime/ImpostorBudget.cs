using System.Collections.Generic;
using UnityEngine;

namespace AdvancedImposters
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Rendering/Directional Impostor Unity/Impostor Budget")]
    public sealed class ImpostorBudget : MonoBehaviour
    {
        [SerializeField, Tooltip("Uses the main camera when left empty.")]
        private Camera view;
        [SerializeField, Min(0), Tooltip("Zero only measures. A positive target allows earlier LOD transitions for this hierarchy.")]
        private int triangleTarget;
        [SerializeField, Range(0.25f, 1.0f), Tooltip("How close the transition may move. 0.5 allows half the usual distance.")]
        private float minimumScale = 0.5f;

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Entry> visible = new List<Entry>();
        private readonly Plane[] planes = new Plane[6];
        private float nextSample;
        private float desiredScale = 1.0f;

        public int GroupCount => entries.Count;
        public int VisibleGroups { get; private set; }
        public int BlendingGroups { get; private set; }
        public long FullTriangles { get; private set; }
        public long EstimatedTriangles { get; private set; }
        public float DistanceScale { get; private set; } = 1.0f;
        public bool HasCamera { get; private set; }

        public void Refresh()
        {
            ResetGroups();
            if (isActiveAndEnabled == false || Application.isPlaying == false)
            {
                return;
            }

            foreach (LODGroup group in GetComponentsInChildren<LODGroup>(true))
            {
                if (group.GetComponentInParent<ImpostorBudget>(true) != this)
                {
                    continue;
                }

                LOD[] levels = group.GetLODs();
                if (levels.Length < 2)
                {
                    continue;
                }

                Renderer[] far = levels[levels.Length - 1].renderers;
                if (far.Length != 1 || far[0] == null || far[0].sharedMaterial == null)
                {
                    continue;
                }

                Shader shader = far[0].sharedMaterial.shader;
                if (shader != null && (shader.name == "Advanced Imposters/Directional" || shader.name == "Advanced Imposters/Facade"))
                {
                    entries.Add(new Entry(group, levels, far[0]));
                }
            }

            visible.Capacity = Mathf.Max(visible.Capacity, entries.Count);
            Sample();
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDisable()
        {
            ResetGroups();
        }

        private void ResetGroups()
        {
            ApplyScale(1.0f);
            entries.Clear();
            visible.Clear();
            desiredScale = 1.0f;
            HasCamera = false;
            VisibleGroups = BlendingGroups = 0;
            FullTriangles = EstimatedTriangles = 0;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextSample)
            {
                Sample();
            }

            if (triangleTarget <= 0 || HasCamera == false)
            {
                ApplyScale(1.0f);
                return;
            }

            ApplyScale(Mathf.MoveTowards(DistanceScale, desiredScale, Time.unscaledDeltaTime * 0.5f));
        }

        private void ApplyScale(float value)
        {
            if (value == DistanceScale)
            {
                return;
            }

            DistanceScale = value;
            foreach (Entry entry in entries)
            {
                if (entry.Group != null)
                {
                    entry.Group.size = value * entry.Size;
                }
            }
        }

        private void Sample()
        {
            visible.Clear();
            nextSample = Time.unscaledTime + 0.2f;
            VisibleGroups = BlendingGroups = 0;
            FullTriangles = EstimatedTriangles = 0;
            Camera camera = view != null ? view : Camera.main;
            HasCamera = camera != null;
            if (HasCamera == false)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            float projection = 0.5f * QualitySettings.lodBias * Mathf.Abs(camera.projectionMatrix.m11);
            Vector3 origin = camera.transform.position;
            int mask = camera.cullingMask;
            int first = QualitySettings.maximumLODLevel;
            bool orthographic = camera.orthographic;
            foreach (Entry entry in entries)
            {
                if (entry.Project(planes, mask, origin, projection, orthographic))
                {
                    visible.Add(entry);
                    VisibleGroups++;
                    FullTriangles += entry.Triangles[0];
                    EstimatedTriangles += entry.Cost(DistanceScale, first, out bool blending);
                    if (blending)
                    {
                        BlendingGroups++;
                    }
                }
            }

            desiredScale = triangleTarget > 0 ? ChooseScale(first) : 1.0f;
        }

        private float ChooseScale(int first)
        {
            if (DistanceScale == 1.0f && EstimatedTriangles <= triangleTarget)
            {
                return 1.0f;
            }

            float best = 1.0f;
            long lowest = long.MaxValue;
            for (int i = 0; i <= 8; i++)
            {
                float scale = Mathf.Lerp(1.0f, minimumScale, i / 8.0f);
                long cost = 0;
                foreach (Entry entry in visible)
                {
                    cost += entry.Cost(scale, first, out _);
                }

                if (cost <= triangleTarget)
                {
                    return scale;
                }

                if (cost < lowest)
                {
                    best = scale;
                    lowest = cost;
                }
            }

            return best;
        }

        private sealed class Entry
        {
            internal readonly LODGroup Group;
            internal readonly long[] Triangles;
            internal readonly float Size;
            private bool spatial;
            private readonly LOD[] levels;
            private readonly Renderer far;
            private float height;

            internal Entry(LODGroup group, LOD[] lods, Renderer renderer)
            {
                Group = group;
                Size = group.size;
                levels = lods;
                far = renderer;
                Triangles = new long[levels.Length];
                for (int i = 0; i < levels.Length; i++)
                {
                    foreach (Renderer part in levels[i].renderers)
                    {
                        if (part == null)
                        {
                            continue;
                        }

                        Mesh mesh = part is SkinnedMeshRenderer skin ? skin.sharedMesh : part.GetComponent<MeshFilter>()?.sharedMesh;
                        if (mesh == null)
                        {
                            continue;
                        }

                        for (int s = 0; s < mesh.subMeshCount; s++)
                        {
                            if (mesh.GetTopology(s) == MeshTopology.Triangles)
                            {
                                Triangles[i] += mesh.GetIndexCount(s) / 3;
                            }
                        }
                    }
                }
            }

            internal bool Project(Plane[] planes, int mask, Vector3 origin, float projection, bool orthographic)
            {
                if (Group == null || Group.enabled == false || far == null || far.enabled == false ||
                    far.gameObject.activeInHierarchy == false || (mask & (1 << far.gameObject.layer)) == 0)
                {
                    return false;
                }

                Transform root = Group.transform;
                Vector3 center = root.TransformPoint(Group.localReferencePoint);
                Vector3 scale = root.lossyScale;
                float size = Size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
                if (GeometryUtility.TestPlanesAABB(planes, new Bounds(center, Vector3.one * size)) == false)
                {
                    return false;
                }

                float distance = orthographic ? 1.0f : Mathf.Max(0.0001f, Vector3.Distance(center, origin));
                spatial = Group.fadeMode == LODFadeMode.CrossFade && Group.animateCrossFading == false;
                height = size * projection / distance;
                return true;
            }

            internal long Cost(float scale, int first, out bool blending)
            {
                float fraction = height * scale;
                int last = levels.Length - 1;
                int index = Mathf.Clamp(first, 0, last);
                while (index < last && fraction < levels[index].screenRelativeTransitionHeight)
                {
                    index++;
                }

                float upper = index == 0 ? 1.0f : levels[index - 1].screenRelativeTransitionHeight;
                float start = Mathf.Lerp(levels[index].screenRelativeTransitionHeight, upper, levels[index].fadeTransitionWidth);
                blending = index < last && fraction < start && spatial;
                return Triangles[index] + (blending ? Triangles[index + 1] : 0);
            }
        }
    }
}
