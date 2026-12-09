using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Single source of truth for the Tactical Neon-Cyber Arcade 2D palette.
    /// Shared across procedural sprites, VFX particles, floating popups, and HUD accents.
    /// </summary>
    public static class ArenaPalette
    {
        public static readonly Color FloorDeep = Hex("#111827");
        public static readonly Color FloorTileAlt = Hex("#151F33");
        public static readonly Color FloorGrid = Hex("#1F2D4A");
        public static readonly Color FloorCircuit = Hex("#2B416E");
        public static readonly Color PropPlate = Hex("#1A253B");
        public static readonly Color PropGlow = Hex("#22D3EE");

        public static readonly Color PlayerPrimary = Hex("#22D3EE");
        public static readonly Color PlayerArmorDark = Hex("#0E7490");
        public static readonly Color PlayerVisor = Hex("#E0F2FE");
        public static readonly Color PlayerGun = Hex("#94A3B8");

        public static readonly Color EnemyPrimary = Hex("#84CC16");
        public static readonly Color EnemyDark = Hex("#3F6212");
        public static readonly Color EnemyEye = Hex("#F59E0B");

        public static readonly Color BulletCore = Hex("#F0F9FF");
        public static readonly Color BulletGlow = Hex("#38BDF8");
        public static readonly Color BulletTrailEnd = Hex("#FACC15");

        public static readonly Color ExpPrimary = Hex("#34D399");
        public static readonly Color ExpBright = Hex("#A7F3D0");
        public static readonly Color ExpDark = Hex("#047857");

        public static readonly Color LevelUpGold = Hex("#FDE047");
        public static readonly Color DangerRed = Hex("#EF4444");
        public static readonly Color OutlineDark = Hex("#060913");
        public static readonly Color ContactShadow = new(0.02f, 0.04f, 0.08f, 0.48f);

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : Color.magenta;
        }
    }
}
