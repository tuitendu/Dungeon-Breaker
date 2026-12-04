using System.Collections.Generic;
using UnityEngine;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Tạo và cache bộ sprite pixel-art gọn nhẹ (Point filter) cho Player, Landmark, Quái và Mũi tên chỉ đường.
    /// Giúp Minimap luôn có icon sắc nét ngay cả khi chưa gán sprite thủ công trong Inspector.
    /// </summary>
    public static class MinimapIconSprites
    {
        private static readonly Dictionary<string, Sprite> _cache = new();

        public static Sprite GetPlayerArrow()  => GetOrBuild("player_arrow", BuildPlayerArrow);
        public static Sprite GetRing()         => GetOrBuild("ring", BuildTargetRing);
        public static Sprite GetWhiteSquare()  => GetOrBuild("white_sq", BuildSolidSquare);
        public static Sprite GetCircle()       => GetOrBuild("circle", BuildCircle);
        public static Sprite GetEdgeArrow()    => GetOrBuild("edge_arrow", BuildEdgeArrow);

        public static Sprite GetForType(MinimapMarkerType type)
        {
            switch (type)
            {
                case MinimapMarkerType.GuildHall:        return GetOrBuild("guild", BuildShieldIcon);
                case MinimapMarkerType.Blacksmith:       return GetOrBuild("blacksmith", BuildAnvilIcon);
                case MinimapMarkerType.QuestBoard:       return GetOrBuild("quest", BuildExclamationIcon);
                case MinimapMarkerType.TeleportMapNPC:   return GetOrBuild("tele_map", BuildPortalDiamondIcon);
                case MinimapMarkerType.TeleportLocalNPC: return GetOrBuild("tele_local", BuildDiamondIcon);
                case MinimapMarkerType.ClassAdvancement: return GetOrBuild("class", BuildCrownIcon);
                case MinimapMarkerType.Boss:             return GetOrBuild("boss", BuildSkullCrownIcon);
                case MinimapMarkerType.EnemyZone:        return GetOrBuild("enemy", BuildEnemyDot);
                case MinimapMarkerType.TutorialTarget:   return GetOrBuild("tutorial", BuildTargetRing);
                default:                                 return GetCircle();
            }
        }

        public static Color GetDefaultColor(MinimapMarkerType type)
        {
            switch (type)
            {
                case MinimapMarkerType.GuildHall:        return new Color(1.00f, 0.84f, 0.25f, 1f); // Vàng Hội Quán
                case MinimapMarkerType.Blacksmith:       return new Color(1.00f, 0.56f, 0.18f, 1f); // Cam Lò Rèn
                case MinimapMarkerType.QuestBoard:       return new Color(0.98f, 0.90f, 0.35f, 1f); // Vàng Nhiệm Vụ
                case MinimapMarkerType.TeleportMapNPC:   return new Color(0.68f, 0.45f, 1.00f, 1f); // Tím Cổng Map 2
                case MinimapMarkerType.TeleportLocalNPC: return new Color(0.32f, 0.82f, 1.00f, 1f); // Xanh lam Dịch chuyển
                case MinimapMarkerType.ClassAdvancement: return new Color(0.35f, 0.95f, 0.65f, 1f); // Ngọc Chuyển Chức
                case MinimapMarkerType.Boss:             return new Color(1.00f, 0.22f, 0.28f, 1f); // Đỏ Boss
                case MinimapMarkerType.EnemyZone:        return new Color(0.95f, 0.34f, 0.34f, 1f); // Đỏ Bãi Quái
                case MinimapMarkerType.TutorialTarget:   return new Color(0.25f, 0.98f, 0.72f, 1f); // Xanh ngọc Tutorial
                default:                                 return Color.white;
            }
        }

        public static string GetDefaultLabel(MinimapMarkerType type)
        {
            switch (type)
            {
                case MinimapMarkerType.GuildHall:        return "Guild Hall";
                case MinimapMarkerType.Blacksmith:       return "Nhà Thợ Rèn";
                case MinimapMarkerType.QuestBoard:       return "Bảng Nhiệm Vụ";
                case MinimapMarkerType.TeleportMapNPC:   return "Mây rinh (Chuyển Map)";
                case MinimapMarkerType.TeleportLocalNPC: return "Người Lính (Dịch chuyển)";
                case MinimapMarkerType.ClassAdvancement: return "Phòng Chuyển Chức";
                case MinimapMarkerType.Boss:             return "Boss";
                case MinimapMarkerType.EnemyZone:        return "Bãi Quái";
                default:                                 return "";
            }
        }

        private static Sprite GetOrBuild(string key, System.Func<Texture2D> factory)
        {
            if (_cache.TryGetValue(key, out Sprite existing) && existing != null)
                return existing;

            Texture2D tex = factory();
            tex.filterMode = FilterMode.Point;
            tex.wrapMode   = TextureWrapMode.Clamp;
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                16f
            );
            _cache[key] = sprite;
            return sprite;
        }

        private static Texture2D CreateBlank(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            tex.SetPixels32(pixels);
            return tex;
        }

        private static void PaintPattern(Texture2D tex, string[] rows, Color32 fg, Color32 outline)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char c = row[x];
                    if (c == '#') tex.SetPixel(x, y, fg);
                    else if (c == 'o') tex.SetPixel(x, y, outline);
                }
            }
        }

        private static Texture2D BuildSolidSquare()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            return tex;
        }

        private static Texture2D BuildPlayerArrow()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                ".......oo.......",
                "......o##o......",
                ".....o####o.....",
                "....o######o....",
                "...o########o...",
                "..o##########o..",
                ".o############o.",
                ".o#####oo#####o.",
                "o#####o..o#####o",
                "o####o....o####o",
                "o###o......o###o",
                ".ooo........ooo.",
                "................",
                "................",
                "................",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(10, 16, 30, 255));
            return tex;
        }

        private static Texture2D BuildEdgeArrow()
        {
            Texture2D tex = CreateBlank(12);
            string[] rows =
            {
                ".....oo.....",
                "....o##o....",
                "...o####o...",
                "..o######o..",
                ".o########o.",
                ".ooo####ooo.",
                "....o##o....",
                "....o##o....",
                "....o##o....",
                ".....oo.....",
                "............",
                "............"
            };
            PaintPattern(tex, rows, new Color32(255, 232, 90, 255), new Color32(20, 15, 10, 255));
            return tex;
        }

        private static Texture2D BuildTargetRing()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                ".....oooooo.....",
                "...oo######oo...",
                "..o##oooooo##o..",
                ".o##o......o##o.",
                ".o#o........o#o.",
                "o#o..........o#o",
                "o#o..........o#o",
                "o#o..........o#o",
                "o#o..........o#o",
                "o#o..........o#o",
                "o#o..........o#o",
                ".o#o........o#o.",
                ".o##o......o##o.",
                "..o##oooooo##o..",
                "...oo######oo...",
                ".....oooooo....."
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(18, 22, 34, 220));
            return tex;
        }

        private static Texture2D BuildCircle()
        {
            Texture2D tex = CreateBlank(12);
            string[] rows =
            {
                "...oooooo...",
                "..o######o..",
                ".o########o.",
                "o##########o",
                "o##########o",
                "o##########o",
                "o##########o",
                "o##########o",
                "o##########o",
                ".o########o.",
                "..o######o..",
                "...oooooo..."
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(12, 16, 26, 255));
            return tex;
        }

        private static Texture2D BuildEnemyDot()
        {
            Texture2D tex = CreateBlank(10);
            string[] rows =
            {
                "...oooo...",
                "..o####o..",
                ".o######o.",
                "o########o",
                "o########o",
                "o########o",
                "o########o",
                ".o######o.",
                "..o####o..",
                "...oooo..."
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(30, 8, 8, 255));
            return tex;
        }

        private static Texture2D BuildShieldIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                "..oooooooooooo..",
                ".o############o.",
                ".o##oooooooo##o.",
                ".o#o########o#o.",
                ".o#o###oo###o#o.",
                ".o#o##o##o##o#o.",
                ".o#o###oo###o#o.",
                ".o#o########o#o.",
                ".o##o######o##o.",
                "..o##o####o##o..",
                "..o###oooo###o..",
                "...o########o...",
                "....o######o....",
                ".....o####o.....",
                "......oooo......",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(20, 14, 6, 255));
            return tex;
        }

        private static Texture2D BuildAnvilIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                "................",
                "....oooooooo....",
                "...o########o...",
                ".oo##########oo.",
                "o##############o",
                "o##############o",
                ".oo##########oo.",
                "...oo######oo...",
                ".....o####o.....",
                ".....o####o.....",
                "....o######o....",
                "...o########o...",
                "..o##########o..",
                "..oooooooooooo..",
                "................",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(22, 12, 4, 255));
            return tex;
        }

        private static Texture2D BuildExclamationIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                ".....oooooo.....",
                "....o######o....",
                "....o######o....",
                "....o######o....",
                "....o######o....",
                ".....o####o.....",
                ".....o####o.....",
                ".....o####o.....",
                "......oooo......",
                "................",
                ".....oooooo.....",
                "....o######o....",
                "....o######o....",
                ".....oooooo.....",
                "................",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(22, 16, 4, 255));
            return tex;
        }

        private static Texture2D BuildPortalDiamondIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                ".......oo.......",
                "......o##o......",
                ".....o####o.....",
                "....o##oo##o....",
                "...o##o..o##o...",
                "..o##o.##.o##o..",
                ".o##o.o##o.o##o.",
                "o##o..o##o..o##o",
                "o##o..o##o..o##o",
                ".o##o.o##o.o##o.",
                "..o##o.##.o##o..",
                "...o##o..o##o...",
                "....o##oo##o....",
                ".....o####o.....",
                "......o##o......",
                ".......oo......."
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(16, 10, 32, 255));
            return tex;
        }

        private static Texture2D BuildDiamondIcon()
        {
            Texture2D tex = CreateBlank(14);
            string[] rows =
            {
                "......oo......",
                ".....o##o.....",
                "....o####o....",
                "...o######o...",
                "..o########o..",
                ".o##########o.",
                "o############o",
                "o############o",
                ".o##########o.",
                "..o########o..",
                "...o######o...",
                "....o####o....",
                ".....o##o.....",
                "......oo......"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(10, 20, 34, 255));
            return tex;
        }

        private static Texture2D BuildCrownIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                "................",
                ".oo...oooo...oo.",
                "o##o.o####o.o##o",
                "o##oo######oo##o",
                "o##############o",
                "o##############o",
                "o##############o",
                "o##############o",
                ".o############o.",
                ".o############o.",
                ".o############o.",
                "..oooooooooooo..",
                "................",
                "................",
                "................",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(16, 14, 10, 255));
            return tex;
        }

        private static Texture2D BuildSkullCrownIcon()
        {
            Texture2D tex = CreateBlank(16);
            string[] rows =
            {
                "....oooooooo....",
                "..oo########oo..",
                ".o############o.",
                "o##############o",
                "o###oo####oo###o",
                "o##oooo##oooo##o",
                "o###oo####oo###o",
                "o######oo######o",
                ".o####o##o####o.",
                ".o############o.",
                "..oo########oo..",
                "...o#o#o#o#o#o..",
                "...ooooooooooo..",
                "................",
                "................",
                "................"
            };
            PaintPattern(tex, rows, new Color32(255, 255, 255, 255), new Color32(28, 6, 8, 255));
            return tex;
        }
    }
}

