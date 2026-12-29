using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Procedural UI sprites (rounded panels, bar fill sprite, geometric 64px HUD icons)
    /// so UI never relies on default uGUI skins or null sprites for Image.Type.Filled.
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        private static Sprite roundedPanel;
        private static Sprite solidBar;
        private static Sprite circleSprite;
        private static Sprite heartIcon;
        private static Sprite shardIcon;
        private static Sprite pauseIcon;
        private static Sprite dashIcon;
        private static Sprite pulseIcon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearCache()
        {
            roundedPanel = null;
            solidBar = null;
            circleSprite = null;
            heartIcon = null;
            shardIcon = null;
            pauseIcon = null;
            dashIcon = null;
            pulseIcon = null;
        }

        public static Sprite RoundedPanel()
        {
            if (roundedPanel != null) return roundedPanel;
            const int size = 64;
            const float radius = 12f;
            var tex = CreateTexture(size);
            Color opaque = SunspirePalette.TextLight;
            Color clear = SunspirePalette.WithAlpha(opaque, 0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, alpha > 0.01f ? SunspirePalette.WithAlpha(opaque, alpha) : clear);
                }
            }
            tex.Apply();
            roundedPanel = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
            roundedPanel.name = "RoundedPanelSprite";
            return roundedPanel;
        }

        public static Sprite SolidBar()
        {
            if (solidBar != null) return solidBar;
            const int size = 16;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, fill);
            tex.Apply();
            solidBar = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            solidBar.name = "SolidBarSprite";
            return solidBar;
        }

        public static Sprite Circle()
        {
            if (circleSprite != null) return circleSprite;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            float half = (size - 1) * 0.5f;
            float r = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float a = Mathf.Clamp01(r - d + 1f);
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, a));
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            circleSprite.name = "CircleSprite";
            return circleSprite;
        }

        public static Sprite HeartIcon()
        {
            if (heartIcon != null) return heartIcon;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2.6f - 1.3f;
                    float ny = (y / (float)(size - 1)) * 2.6f - 1.15f;
                    float eq = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;
                    float a = eq <= 0f ? 1f : 0f;
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, a));
                }
            }
            tex.Apply();
            heartIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            heartIcon.name = "HeartIcon";
            return heartIcon;
        }

        public static Sprite ShardIcon()
        {
            if (shardIcon != null) return shardIcon;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                    float ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
                    float diamond = nx * 1.35f + ny * 0.9f;
                    float a = Mathf.Clamp01((0.92f - diamond) * 14f);
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, a));
                }
            }
            tex.Apply();
            shardIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            shardIcon.name = "ShardIcon";
            return shardIcon;
        }

        public static Sprite PauseIcon()
        {
            if (pauseIcon != null) return pauseIcon;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inBar = y >= 14 && y <= 50 && ((x >= 16 && x <= 26) || (x >= 38 && x <= 48));
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, inBar ? 1f : 0f));
                }
            }
            tex.Apply();
            pauseIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            pauseIcon.name = "PauseIcon";
            return pauseIcon;
        }

        public static Sprite DashIcon()
        {
            if (dashIcon != null) return dashIcon;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    // Forward chevron arrow
                    float band = Mathf.Abs(nx + Mathf.Abs(ny) * 0.7f - 0.35f);
                    bool chevron = band < 0.22f && Mathf.Abs(ny) < 0.72f;
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, chevron ? 1f : 0f));
                }
            }
            tex.Apply();
            dashIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            dashIcon.name = "DashIcon";
            return dashIcon;
        }

        public static Sprite PulseIcon()
        {
            if (pulseIcon != null) return pulseIcon;
            const int size = 64;
            var tex = CreateTexture(size);
            Color fill = SunspirePalette.TextLight;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);
                    float star = 0.55f + 0.28f * Mathf.Cos(ang * 4f);
                    float a = Mathf.Clamp01((star - d) * 16f);
                    tex.SetPixel(x, y, SunspirePalette.WithAlpha(fill, a));
                }
            }
            tex.Apply();
            pulseIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            pulseIcon.name = "PulseIcon";
            return pulseIcon;
        }

        private static Texture2D CreateTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }
    }
}
