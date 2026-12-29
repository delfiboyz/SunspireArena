using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Single source of truth for SunspireArena's art bible palette.
    /// Style: Stylized sunlit temple arena — warm sandstone and obsidian basalt
    /// with solar-amber accents and cool indigo shadow bounce.
    /// </summary>
    public static class SunspirePalette
    {
        public static readonly Color FloorBasalt = Hex("#2C3242");
        public static readonly Color FloorTrim = Hex("#474E63");
        public static readonly Color WallSandstone = Hex("#B99770");
        public static readonly Color CharacterPrimary = Hex("#D96838");
        public static readonly Color CharacterSecondary = Hex("#F5E5C8");
        public static readonly Color EnemyPrimary = Hex("#6E2B4B");
        public static readonly Color EnemyCore = Hex("#FF5722");
        public static readonly Color PropsJade = Hex("#4B8B7B");
        public static readonly Color ShadowIndigo = Hex("#1B2030");
        public static readonly Color AccentSolar = Hex("#FFBE3B");
        public static readonly Color TextLight = Hex("#F7EFE1");
        public static readonly Color TextMuted = Hex("#B9B2A6");
        public static readonly Color DangerCrimson = Hex("#E63946");
        public static readonly Color HealthFill = Hex("#4EBF8A");

        public static readonly Color KeyLightWarm = Hex("#FFE6C2");
        public static readonly Color AmbientSky = Hex("#5D78A8");
        public static readonly Color AmbientEquator = Hex("#49526B");
        public static readonly Color AmbientGround = Hex("#362A24");
        public static readonly Color SkyTint = Hex("#3A4C72");

        public static readonly Color PanelDark = Hex("#22283A");
        public static readonly Color PanelMid = Hex("#2F3750");
        public static readonly Color PanelBorder = Hex("#647091");

        public static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        public static Color ScaleBrightness(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color parsed)
                ? parsed
                : new Color(0.17f, 0.20f, 0.26f, 1f);
        }
    }
}
