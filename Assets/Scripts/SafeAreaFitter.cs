using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Resizes a HUD/menu root RectTransform to stay inside Screen.safeArea
    /// while scrims, pause dim, and fade overlays stay full-bleed outside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastApplied;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(Screen.safeArea);
        }

        private void Update()
        {
            if (Screen.safeArea != lastApplied)
            {
                ApplySafeArea(Screen.safeArea);
            }
        }

        public void ApplySafeArea(Rect safeArea)
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();

            lastApplied = safeArea;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);

            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01(safeArea.xMin / w),
                Mathf.Clamp01(safeArea.yMin / h));
            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01(safeArea.xMax / w),
                Mathf.Clamp01(safeArea.yMax / h));

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
