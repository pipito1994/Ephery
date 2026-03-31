using UnityEngine;
using UnityEngine.UI;

namespace AR.TattooPreview
{
    public class TattooSizeController : MonoBehaviour
    {
        [Header("Referencias")]
        public TattooPlacementController placementController;

        [Header("UI Elements")]
        public Slider sizeSlider;
        public Button increaseButton;
        public Button decreaseButton;
        public Button resetButton;
        public Text sizeText;

        [Header("Configuración")]
        public float minScale = 0.05f;
        public float maxScale = 1.5f;
        public float stepSize = 0.05f;
        public float defaultScale = 0.3f;

        private float currentScale;

        private void Start()
        {
            currentScale = defaultScale;
            InitializeUI();
        }

        private void InitializeUI()
        {
            if (sizeSlider != null)
            {
                sizeSlider.minValue = minScale;
                sizeSlider.maxValue = maxScale;
                sizeSlider.value = currentScale;
                sizeSlider.onValueChanged.AddListener(OnSliderValueChanged);
            }

            if (increaseButton != null)
                increaseButton.onClick.AddListener(IncreaseSize);

            if (decreaseButton != null)
                decreaseButton.onClick.AddListener(DecreaseSize);

            if (resetButton != null)
                resetButton.onClick.AddListener(ResetSize);

            UpdateSizeText();
        }

        public void SetScale(float scale)
        {
            currentScale = Mathf.Clamp(scale, minScale, maxScale);
            ApplyScale();
            UpdateSliderIfExists();
            UpdateSizeText();
        }

        private void OnSliderValueChanged(float value)
        {
            currentScale = value;
            ApplyScale();
            UpdateSizeText();
        }

        private void IncreaseSize()
        {
            SetScale(currentScale + stepSize);
        }

        private void DecreaseSize()
        {
            SetScale(currentScale - stepSize);
        }

        private void ResetSize()
        {
            SetScale(defaultScale);
        }

        private void ApplyScale()
        {
            if (placementController != null && placementController.SpawnedTattoo != null)
            {
                Vector3 newScale = Vector3.one * currentScale;
                placementController.SpawnedTattoo.transform.localScale = newScale;
            }
        }

        private void UpdateSliderIfExists()
        {
            if (sizeSlider != null)
            {
                sizeSlider.value = currentScale;
            }
        }

        private void UpdateSizeText()
        {
            if (sizeText != null)
            {
                int percentage = Mathf.RoundToInt((currentScale / maxScale) * 100f);
                sizeText.text = $"{percentage}%";
            }
        }

        public float GetCurrentScale()
        {
            return currentScale;
        }

        private void OnDestroy()
        {
            if (sizeSlider != null)
                sizeSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
        }
    }
}
