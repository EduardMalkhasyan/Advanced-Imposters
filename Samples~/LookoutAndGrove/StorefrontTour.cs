using UnityEngine;

namespace AdvancedImposters.Samples
{
    [RequireComponent(typeof(Camera))]
    public sealed class StorefrontTour : MonoBehaviour
    {
        private enum Level
        {
            Automatic,
            Full,
            Reduced,
            Shell
        }

        [SerializeField] private LODGroup storefront;
        [SerializeField] private bool fly = true;
        [SerializeField, Range(20.0f, 2000.0f)] private float distance = 29.0f;
        [SerializeField, Range(0.0f, 360.0f)] private float angle = 28.0f;
        [SerializeField] private Level detail;
        private Camera view;
        private float threshold;
        private float clock;
        private int lastLevel = -2;

        private void OnEnable()
        {
            view = GetComponent<Camera>();
            if (storefront != null && storefront.lodCount >= 2)
            {
                threshold = storefront.GetLODs()[storefront.lodCount - 2].screenRelativeTransitionHeight;
            }
        }

        private void LateUpdate()
        {
            if (storefront == null)
            {
                return;
            }

            if (fly)
            {
                clock += Time.deltaTime;
                float size = storefront.size * Mathf.Abs(view.projectionMatrix.m11) * QualitySettings.lodBias;
                float close = Mathf.Clamp(29.0f * QualitySettings.lodBias, 21.0f, 29.0f);
                float far = Mathf.Clamp(size * 0.65f / Mathf.Max(threshold, 0.001f), 85.0f, 2000.0f);
                distance = close * Mathf.Pow(far / close, 0.5f - 0.5f * Mathf.Cos(clock * Mathf.PI / 9.0f));
                angle = Mathf.Repeat(28.0f + clock * 20.0f, 360.0f);
            }

            int level = (int)detail - 1;
            if (lastLevel != level)
            {
                storefront.ForceLOD(level);
                lastLevel = level;
            }

            Vector3 center = storefront.transform.TransformPoint(storefront.localReferencePoint);
            Quaternion rotation = Quaternion.Euler(16.0f, angle, 0.0f);
            transform.SetPositionAndRotation(center - rotation * Vector3.forward * distance, rotation);
        }

        private void OnDisable()
        {
            if (storefront != null)
            {
                storefront.ForceLOD(-1);
            }

            lastLevel = -2;
        }
    }
}
