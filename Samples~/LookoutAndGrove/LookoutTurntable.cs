using UnityEngine;

namespace AdvancedImposters.Samples
{
    public sealed class LookoutTurntable : MonoBehaviour
    {
        [SerializeField] private Transform original = null;
        [SerializeField] private Transform card = null;
        [SerializeField] private bool turn = true;
        [SerializeField, Range(0.0f, 360.0f)] private float angle;

        private void LateUpdate()
        {
            if (turn)
            {
                angle = Mathf.Repeat(angle + Time.deltaTime * 12.0f, 360.0f);
            }

            Quaternion rotation = Quaternion.Euler(0.0f, angle, 0.0f);
            original.localRotation = rotation;
            card.localRotation = rotation;
        }
    }
}
