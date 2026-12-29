using TMPro;
using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Short-lived rising world-space floating text popup ("+100") destroyed within 0.7s.
    /// </summary>
    public class FloatingPopupText : MonoBehaviour
    {
        private TextMeshPro tmp;
        private float elapsed;
        private float duration = 0.62f;
        private Vector3 startPos;
        private Color baseColor;

        public static FloatingPopupText Spawn(Vector3 worldPos, string text, Color color)
        {
            var go = new GameObject("FloatingPopup");
            go.transform.position = worldPos + Vector3.up * 0.9f;
            var popup = go.AddComponent<FloatingPopupText>();
            popup.Initialize(text, color);
            return popup;
        }

        private void Initialize(string text, Color color)
        {
            startPos = transform.position;
            baseColor = color;
            tmp = gameObject.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.2f;
            tmp.outlineColor = SunspirePalette.ShadowIndigo;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            float rise = Ease.OutCubic(u) * 0.85f;
            transform.position = startPos + Vector3.up * rise;

            if (Camera.main != null)
            {
                transform.rotation = Camera.main.transform.rotation;
            }

            if (tmp != null)
            {
                float alpha = u < 0.55f ? 1f : 1f - Ease.OutCubic((u - 0.55f) / 0.45f);
                tmp.color = SunspirePalette.WithAlpha(baseColor, alpha);
            }

            if (elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
