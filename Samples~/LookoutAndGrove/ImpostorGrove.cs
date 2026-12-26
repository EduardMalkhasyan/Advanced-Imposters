using UnityEngine;
using UnityEngine.Rendering;

namespace AdvancedImposters.Samples
{
    [RequireComponent(typeof(Camera))]
    public sealed class ImpostorGrove : MonoBehaviour
    {
        [SerializeField] private GameObject tree = null;
        [SerializeField] private ImpostorAsset impostor = null;
        [SerializeField] private bool moveCamera = true;
        [SerializeField] private bool useImpostors = true;
        [SerializeField, Range(8.0f, 120.0f)] private float switchDistance = 40.0f;
        private const int BatchSize = 256;
        private const int Rows = 64;
        private const int Columns = 32;
        private readonly Matrix4x4[] grove = new Matrix4x4[Rows * Columns];
        private readonly Matrix4x4[] near = new Matrix4x4[BatchSize];
        private readonly Matrix4x4[] far = new Matrix4x4[BatchSize];
        private readonly Plane[] planes = new Plane[6];
        private Camera view;
        private Mesh geometry;
        private Material[] materials;
        private int meshTriangles;
        private int cardTriangles;
        private float elapsed;

        public int NearCount { get; private set; }
        public int FarCount { get; private set; }
        public int Triangles { get; private set; }
        public int Submissions { get; private set; }
        public int MeshOnlyTriangles => (NearCount + FarCount) * meshTriangles;

        private void Awake()
        {
            if (tree == null || impostor == null)
            {
                enabled = false;
                return;
            }

            view = GetComponent<Camera>();
            geometry = tree.GetComponent<MeshFilter>().sharedMesh;
            materials = tree.GetComponent<MeshRenderer>().sharedMaterials;
            for (int i = 0; i < geometry.subMeshCount; i++)
            {
                meshTriangles += (int)geometry.GetIndexCount(i) / 3;
            }

            cardTriangles = (int)impostor.Card.GetIndexCount(0) / 3;
            System.Random random = new System.Random(743);
            for (int z = 0; z < Rows; z++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    float side = x - (Columns - 1) * 0.5f;
                    float lateral = side * 4.2f + Mathf.Sign(side) * 2.6f;
                    Vector3 position = new Vector3(lateral + Jitter(random), 0.0f, z * 4.0f + Jitter(random));
                    Quaternion rotation = Quaternion.Euler(0.0f, (float)random.NextDouble() * 360.0f, 0.0f);
                    Vector3 scale = Vector3.one * (0.72f + (float)random.NextDouble() * 0.54f);
                    grove[z * Columns + x] = Matrix4x4.TRS(position, rotation, scale);
                }
            }
        }

        private static float Jitter(System.Random random)
        {
            return ((float)random.NextDouble() - 0.5f) * 2.1f;
        }

        private void LateUpdate()
        {
            if (moveCamera)
            {
                elapsed += Time.deltaTime;
                float t = (1.0f - Mathf.Cos(elapsed * 0.18f)) * 0.5f;
                transform.position = new Vector3(0.0f, 1.9f + Mathf.Sin(t * Mathf.PI) * 5.8f, t * 155.0f - 8.0f);
                transform.rotation = Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * 8.0f, Mathf.Sin(elapsed * 0.38f) * 17.0f, 0.0f);
            }

            NearCount = 0;
            FarCount = 0;
            Submissions = 0;
            int close = 0;
            int distant = 0;
            Vector3 eye = transform.position;
            float radius = switchDistance * switchDistance;
            bool cards = useImpostors && SystemInfo.supports2DArrayTextures && impostor.Material.shader.isSupported;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            foreach (Matrix4x4 matrix in grove)
            {
                Vector3 bottom = matrix.GetColumn(3);
                Bounds box = new Bounds(bottom + Vector3.up * 3.5f, new Vector3(7.0f, 8.0f, 7.0f));
                if (GeometryUtility.TestPlanesAABB(planes, box) == false)
                {
                    continue;
                }

                if (cards && (eye - bottom).sqrMagnitude > radius)
                {
                    far[distant++] = matrix;
                    FarCount++;
                    if (distant == BatchSize)
                    {
                        Submit(impostor.Card, impostor.Material, 0, far, distant);
                        distant = 0;
                    }
                }
                else
                {
                    near[close++] = matrix;
                    NearCount++;
                    if (close == BatchSize)
                    {
                        DrawGeometry(close);
                        close = 0;
                    }
                }
            }

            DrawGeometry(close);
            Submit(impostor.Card, impostor.Material, 0, far, distant);
            Triangles = NearCount * meshTriangles + FarCount * cardTriangles;
        }

        private void DrawGeometry(int count)
        {
            for (int i = 0; i < geometry.subMeshCount; i++)
            {
                Submit(geometry, materials[i], i, near, count);
            }
        }

        private void Submit(Mesh mesh, Material material, int submesh, Matrix4x4[] matrices, int count)
        {
            if (count == 0)
            {
                return;
            }

            RenderParams settings = new RenderParams(material)
            {
                camera = view,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                motionVectorMode = MotionVectorGenerationMode.ForceNoMotion,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
                lightProbeUsage = LightProbeUsage.Off
            };
            if (SystemInfo.supportsInstancing && material.enableInstancing)
            {
                Graphics.RenderMeshInstanced(settings, mesh, submesh, matrices, count);
                Submissions++;
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Graphics.RenderMesh(settings, mesh, submesh, matrices[i]);
                Submissions++;
            }
        }
    }
}
