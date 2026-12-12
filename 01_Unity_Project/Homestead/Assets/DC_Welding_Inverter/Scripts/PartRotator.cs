using UnityEngine;

namespace DC.WeldingInverter
{
    [ExecuteAlways]
    public class PartRotator : MonoBehaviour
    {
        [Range(0f, 1f)]
        [SerializeField] private float normalizedValue = 0.5f;
        [SerializeField] private float minAngle = -135f;
        [SerializeField] private float maxAngle = 135f;

        public float NormalizedValue
        {
            get => normalizedValue;
            set
            {
                normalizedValue = Mathf.Clamp01(value);
                ApplyRotation();
            }
        }

        private void OnEnable() => ApplyRotation();
        private void OnValidate() => ApplyRotation();

        public void ApplyRotation()
        {
            float angle = Mathf.Lerp(minAngle, maxAngle, normalizedValue);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
