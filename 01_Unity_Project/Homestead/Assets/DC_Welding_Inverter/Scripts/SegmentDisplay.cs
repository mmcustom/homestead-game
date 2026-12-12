using UnityEngine;

namespace DC.WeldingInverter
{
    [ExecuteAlways]
    public class SegmentDisplay : MonoBehaviour
    {
        [Header("Display Settings")]
        [Range(0, 999)]
        [SerializeField] private int value = 140;
        [SerializeField] private bool hideLeadingZeros = true;

        [Header("Digit Quads")]
        [SerializeField] private MeshRenderer hundredsQuad;
        [SerializeField] private MeshRenderer tensQuad;
        [SerializeField] private MeshRenderer onesQuad;

        private const float DigitStep = 0.1f;
        private MaterialPropertyBlock propBlock;

        public int Value
        {
            get => value;
            set
            {
                this.value = Mathf.Clamp(value, 0, 999);
                UpdateDisplay();
            }
        }

        public bool HideLeadingZeros
        {
            get => hideLeadingZeros;
            set
            {
                hideLeadingZeros = value;
                UpdateDisplay();
            }
        }

        private void OnEnable()
        {
            UpdateDisplay();
        }

        private void OnValidate()
        {
            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (propBlock == null)
            {
                propBlock = new MaterialPropertyBlock();
            }

            int clamped = Mathf.Clamp(value, 0, 999);

            SetDigit(hundredsQuad, clamped / 100, !hideLeadingZeros || clamped >= 100);
            SetDigit(tensQuad, (clamped % 100) / 10, !hideLeadingZeros || clamped >= 10);
            SetDigit(onesQuad, clamped % 10, true);
        }

        private void SetDigit(MeshRenderer quad, int digit, bool isVisible)
        {
            if (quad == null) return;

            quad.enabled = isVisible;
            if (!isVisible) return;

            quad.GetPropertyBlock(propBlock);
            propBlock.SetVector("_BaseMap_ST", new Vector4(1f, 1f, digit * DigitStep, 0f));
            propBlock.SetVector("_EmissionMap_ST", new Vector4(1f, 1f, digit * DigitStep, 0f));
            quad.SetPropertyBlock(propBlock);
        }
    }
}
