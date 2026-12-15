using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// A colour theme for the whole game (title screen too). Every achievement can unlock one;
    /// pick it in Achievements (or Settings). "Default" is always there.
    ///
    /// Every colour the game draws comes from Theme.Current, through UI.Ink, UI.Background,
    /// UI.Shade(...), Art.HorseInk(...) and friends. So never write Color.Black / Color.White
    /// or a grey like new Color(200, 200, 200) in a scene: use UI.Ink, UI.Background or UI.Shade.
    ///
    /// To add a theme: add a line to All (built from 5 colours with FromPalette, see below)
    /// and give it the Id of the achievement that unlocks it.
    /// </summary>
    public sealed record Theme
    {
        /// <summary> Saved in settings.txt. Never change it once shipped. </summary>
        public required string Id { get; init; }
        public required string Name { get; init; }
        /// <summary> The achievement that unlocks it (null = always unlocked). </summary>
        public string? AchievementId { get; init; }
        /// <summary> The 5 colours it was made from, shown as little swatches. </summary>
        public Color[] Swatch { get; init; } = Array.Empty<Color>();

        public required Color Background { get; init; } // the screen, buttons, sidebar
        public required Color Paper { get; init; }      // pop-ups, tooltips
        public required Color Ink { get; init; }        // text and outlines
        public required Color Accent { get; init; }     // title subtitle, "personal best"...
        public required Color Good { get; init; }       // money, "unlocked", ON
        public required Color Bad { get; init; }        // warnings, damage
        public required Color Earth { get; init; }
        public required Color Unicorn { get; init; }
        public required Color Pegasus { get; init; }
        public required Color Alicorn { get; init; }
        public required Color Enemy { get; init; }
        public required Color Hay { get; init; }
        public required Color Fence { get; init; }

        /// <summary> In between the background (0) and the ink (1). Greys in the default theme. </summary>
        public Color Shade(float t) => Mix(Background, Ink, t);

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Color(
                (byte)MathF.Round(a.R + (b.R - a.R) * t),
                (byte)MathF.Round(a.G + (b.G - a.G) * t),
                (byte)MathF.Round(a.B + (b.B - a.B) * t),
                (byte)MathF.Round(a.A + (b.A - a.A) * t));
        }

        /// <summary> The original black-ink-on-white look. </summary>
        public static readonly Theme Default = new()
        {
            Id = "default",
            Name = "Default",
            Background = Color.White,
            Paper = new(252, 250, 244, 255),
            Ink = Color.Black,
            Accent = new(120, 50, 150, 255),
            Good = new(20, 120, 40, 255),
            Bad = new(190, 30, 30, 255),
            Earth = new(70, 45, 25, 255),
            Unicorn = new(215, 70, 150, 255),
            Pegasus = new(35, 85, 170, 255),
            Alicorn = new(120, 50, 150, 255),
            Enemy = new(185, 30, 30, 255),
            Hay = new(150, 110, 20, 255),
            Fence = new(110, 75, 40, 255),
        };

        public static Color Hex(string hex)
        {
            hex = hex.TrimStart('#');
            return new Color(Convert.ToByte(hex[0..2], 16), Convert.ToByte(hex[2..4], 16), Convert.ToByte(hex[4..6], 16), (byte)255);
        }

        /// <summary>
        /// Every theme, Default first. Order here = order in the picker.
        /// </summary>
        public static readonly Theme[] All =
        {
            Default,

            // ---- light themes (dark ink on a pale background)
            Light("harvest", "Harvest", "hay10k",
                  "515A47", "D7BE82", "7A4419", "755C1B", "400406",
                  bg: "D7BE82", ink: "400406", accent: "7A4419", good: "515A47", bad: "7A4419",
                  earth: "7A4419", unicorn: "755C1B", pegasus: "515A47", alicorn: "400406",
                  enemy: "400406", hay: "755C1B", fence: "7A4419", paperToward: "FFFFFF"),

            Light("silks", "Racing Silks", "race10k",
                  "272727", "2B50AA", "FF9FE5", "FFD4D4", "FF858D",
                  bg: "FFD4D4", ink: "272727", accent: "2B50AA", good: "2B50AA", bad: "FF858D",
                  earth: "272727", unicorn: "FF9FE5", pegasus: "2B50AA", alicorn: "FF858D",
                  enemy: "FF858D", hay: "FF858D", fence: "272727", paperToward: "FFFFFF"),

            Light("frost", "First Frost", "conquer",
                  "50514F", "CBD4C2", "FFFCFF", "247BA0", "C3B299",
                  bg: "FFFCFF", ink: "50514F", accent: "247BA0", good: "247BA0", bad: "C3B299",
                  earth: "C3B299", unicorn: "247BA0", pegasus: "CBD4C2", alicorn: "50514F",
                  enemy: "C3B299", hay: "C3B299", fence: "CBD4C2", paperToward: "CBD4C2"),

            Light("dream", "Alicorn Dream", "mythic",
                  "420039", "932F6D", "E07BE0", "DCCCFF", "F6F2FF",
                  bg: "F6F2FF", ink: "420039", accent: "932F6D", good: "E07BE0", bad: "932F6D",
                  earth: "420039", unicorn: "E07BE0", pegasus: "DCCCFF", alicorn: "932F6D",
                  enemy: "932F6D", hay: "DCCCFF", fence: "420039", paperToward: "DCCCFF"),

            Light("meadow", "Meadow", "fullpen",
                  "FAF3DD", "C8D5B9", "8FC0A9", "68B0AB", "4A7C59",
                  bg: "FAF3DD", ink: "4A7C59", accent: "68B0AB", good: "4A7C59", bad: "68B0AB",
                  earth: "4A7C59", unicorn: "8FC0A9", pegasus: "68B0AB", alicorn: "C8D5B9",
                  enemy: "68B0AB", hay: "C8D5B9", fence: "4A7C59", paperToward: "C8D5B9"),

            Light("ribbon", "Blue Ribbon", "leagues",
                  "1E91D6", "0072BB", "8FC93A", "E4CC37", "E18335",
                  bg: "FFFFFF", ink: "0072BB", accent: "E18335", good: "8FC93A", bad: "E18335",
                  earth: "E18335", unicorn: "1E91D6", pegasus: "0072BB", alicorn: "8FC93A",
                  enemy: "E18335", hay: "E4CC37", fence: "0072BB", paperToward: "E4CC37", bgTint: "E4CC37"),

            Light("leather", "Saddle Leather", "wrangler",
                  "F3E9DC", "C08552", "5E3023", "895737", "DAB49D",
                  bg: "F3E9DC", ink: "5E3023", accent: "C08552", good: "895737", bad: "C08552",
                  earth: "895737", unicorn: "C08552", pegasus: "DAB49D", alicorn: "5E3023",
                  enemy: "5E3023", hay: "C08552", fence: "895737", paperToward: "DAB49D"),

            Light("lavender", "Lavender Fields", "trader",
                  "7B3E19", "B28B84", "F5E5FC", "8AE1FC", "48B8D0",
                  bg: "F5E5FC", ink: "7B3E19", accent: "48B8D0", good: "48B8D0", bad: "7B3E19",
                  earth: "7B3E19", unicorn: "B28B84", pegasus: "48B8D0", alicorn: "8AE1FC",
                  enemy: "B28B84", hay: "B28B84", fence: "7B3E19", paperToward: "8AE1FC"),

            Light("candy", "Cotton Candy", "photo",
                  "FDC5F5", "F7AEF8", "B388EB", "8093F1", "72DDF7",
                  bg: "FDC5F5", ink: "B388EB", accent: "8093F1", good: "72DDF7", bad: "F7AEF8",
                  earth: "B388EB", unicorn: "F7AEF8", pegasus: "8093F1", alicorn: "72DDF7",
                  enemy: "F7AEF8", hay: "72DDF7", fence: "8093F1", paperToward: "FFFFFF"),

            Light("velvet", "Royal Velvet", "money100k",
                  "EABFCB", "C191A1", "A4508B", "5F0A87", "2F004F",
                  bg: "EABFCB", ink: "2F004F", accent: "5F0A87", good: "5F0A87", bad: "A4508B",
                  earth: "2F004F", unicorn: "A4508B", pegasus: "5F0A87", alicorn: "C191A1",
                  enemy: "A4508B", hay: "C191A1", fence: "2F004F", paperToward: "FFFFFF"),

            Light("seaglass", "Sea Glass", "pitchfork",
                  "A49E8D", "504136", "689689", "B2E6D4", "83E8BA",
                  bg: "B2E6D4", ink: "504136", accent: "689689", good: "689689", bad: "504136",
                  earth: "504136", unicorn: "A49E8D", pegasus: "689689", alicorn: "83E8BA",
                  enemy: "A49E8D", hay: "A49E8D", fence: "504136", paperToward: "FFFFFF"),

            Light("mint", "Mint Julep", "hay100k",
                  "32292F", "99E1D9", "F0F7F4", "70ABAF", "705D56",
                  bg: "F0F7F4", ink: "32292F", accent: "70ABAF", good: "70ABAF", bad: "705D56",
                  earth: "705D56", unicorn: "99E1D9", pegasus: "70ABAF", alicorn: "32292F",
                  enemy: "705D56", hay: "705D56", fence: "32292F", paperToward: "99E1D9"),

            Light("emerald", "Emerald City", "savings",
                  "23CE6B", "272D2D", "F6F8FF", "A846A0", "50514F",
                  bg: "F6F8FF", ink: "272D2D", accent: "A846A0", good: "23CE6B", bad: "A846A0",
                  earth: "50514F", unicorn: "A846A0", pegasus: "23CE6B", alicorn: "272D2D",
                  enemy: "A846A0", hay: "23CE6B", fence: "50514F", paperToward: "FFFFFF"),

            Light("skysurge", "Sky Surge", "marathon",
                  "084B83", "42BFDD", "BBE6E4", "F0F6F6", "FF66B3",
                  bg: "F0F6F6", ink: "084B83", accent: "FF66B3", good: "42BFDD", bad: "FF66B3",
                  earth: "084B83", unicorn: "FF66B3", pegasus: "42BFDD", alicorn: "BBE6E4",
                  enemy: "FF66B3", hay: "42BFDD", fence: "084B83", paperToward: "BBE6E4"),

            Light("tropical", "Tropical Punch", "battles",
                  "247BA0", "70C1B3", "B2DBBF", "F3FFBD", "FF1654",
                  bg: "F3FFBD", ink: "247BA0", accent: "FF1654", good: "70C1B3", bad: "FF1654",
                  earth: "247BA0", unicorn: "FF1654", pegasus: "70C1B3", alicorn: "B2DBBF",
                  enemy: "FF1654", hay: "70C1B3", fence: "247BA0", paperToward: "B2DBBF"),

            Light("lagoon", "Lagoon", "maxfit",
                  "4B1D3F", "0E7C7B", "17BEBB", "D4F4DD", "D62246",
                  bg: "D4F4DD", ink: "4B1D3F", accent: "D62246", good: "0E7C7B", bad: "D62246",
                  earth: "4B1D3F", unicorn: "D62246", pegasus: "17BEBB", alicorn: "0E7C7B",
                  enemy: "D62246", hay: "17BEBB", fence: "4B1D3F", paperToward: "FFFFFF"),

            Light("jockey", "Jockey Club", "pushed",
                  "191923", "FBFEF9", "0E79B2", "BF1363", "F39237",
                  bg: "FBFEF9", ink: "191923", accent: "0E79B2", good: "0E79B2", bad: "BF1363",
                  earth: "F39237", unicorn: "BF1363", pegasus: "0E79B2", alicorn: "191923",
                  enemy: "BF1363", hay: "F39237", fence: "191923", paperToward: "F39237"),

            // ---- dark themes (light ink on a dark background)
            Dark("firecracker", "Firecracker", "combust",
                 "2D3047", "1B998B", "ED217C", "FFFD82", "FF9B71",
                 bg: "2D3047", ink: "FFFD82", accent: "ED217C", good: "1B998B", bad: "ED217C",
                 earth: "FF9B71", unicorn: "ED217C", pegasus: "1B998B", alicorn: "FFFD82",
                 enemy: "ED217C", hay: "FF9B71", fence: "1B998B", paperToward: "1B998B"),

            Dark("electric", "Electric Night", "alicorns",
                 "35281D", "B74F6F", "ADBDFF", "3185FC", "34E5FF",
                 bg: "35281D", ink: "ADBDFF", accent: "34E5FF", good: "34E5FF", bad: "B74F6F",
                 earth: "B74F6F", unicorn: "ADBDFF", pegasus: "3185FC", alicorn: "34E5FF",
                 enemy: "B74F6F", hay: "3185FC", fence: "B74F6F", paperToward: "B74F6F"),

            Dark("lime", "Lime Rush", "lean",
                 "3C1642", "086375", "1DD3B0", "AFFC41", "B2FF9E",
                 bg: "3C1642", ink: "B2FF9E", accent: "AFFC41", good: "1DD3B0", bad: "AFFC41",
                 earth: "086375", unicorn: "1DD3B0", pegasus: "AFFC41", alicorn: "B2FF9E",
                 enemy: "086375", hay: "AFFC41", fence: "086375", paperToward: "086375"),

            Dark("scarlet", "Scarlet Rush", "sore",
                 "FF220C", "D33E43", "9B7874", "666370", "1C1F33",
                 bg: "1C1F33", ink: "D33E43", accent: "FF220C", good: "9B7874", bad: "FF220C",
                 earth: "9B7874", unicorn: "D33E43", pegasus: "666370", alicorn: "FF220C",
                 enemy: "FF220C", hay: "9B7874", fence: "666370", paperToward: "666370"),

            Dark("tide", "Midnight Tide", "graveyard",
                 "0A090C", "F0EDEE", "07393C", "2C666E", "90DDF0",
                 bg: "0A090C", ink: "F0EDEE", accent: "90DDF0", good: "90DDF0", bad: "2C666E",
                 earth: "2C666E", unicorn: "F0EDEE", pegasus: "90DDF0", alicorn: "07393C",
                 enemy: "2C666E", hay: "90DDF0", fence: "07393C", paperToward: "07393C"),

            Dark("blossom", "Cherry Blossom", "flawless",
                 "053225", "E34A6F", "F7B2BD", "B2A198", "60A561",
                 bg: "053225", ink: "F7B2BD", accent: "E34A6F", good: "60A561", bad: "E34A6F",
                 earth: "B2A198", unicorn: "F7B2BD", pegasus: "60A561", alicorn: "E34A6F",
                 enemy: "E34A6F", hay: "B2A198", fence: "B2A198", paperToward: "60A561"),

            Dark("nightmare", "Nightmare", "warhorse",
                 "070707", "553555", "755B69", "96C5B0", "ADF1D2",
                 bg: "070707", ink: "ADF1D2", accent: "96C5B0", good: "96C5B0", bad: "755B69",
                 earth: "755B69", unicorn: "553555", pegasus: "96C5B0", alicorn: "ADF1D2",
                 enemy: "755B69", hay: "96C5B0", fence: "553555", paperToward: "553555"),

            Dark("neon", "Neon Sprint", "speedrun",
                 "02394A", "043565", "5158BB", "F26DF9", "EB4B98",
                 bg: "02394A", ink: "F26DF9", accent: "EB4B98", good: "5158BB", bad: "EB4B98",
                 earth: "5158BB", unicorn: "F26DF9", pegasus: "043565", alicorn: "EB4B98",
                 enemy: "EB4B98", hay: "5158BB", fence: "043565", paperToward: "043565"),
        };

        // Text must be readable on the background; horse pictures a little less strictly.
        // Palette colours that are too faint get nudged toward the ink colour until they are (they keep their hue).
        private const float TextContrast = 3.2f, ArtContrast = 2.4f;

        private static Theme Light(string id, string name, string achievement, string s1, string s2, string s3, string s4, string s5,
            string bg, string ink, string accent, string good, string bad, string earth, string unicorn, string pegasus,
            string alicorn, string enemy, string hay, string fence, string paperToward, string? bgTint = null)
            => Build(id, name, achievement, new[] { s1, s2, s3, s4, s5 }, bg, ink, accent, good, bad, earth, unicorn, pegasus,
                     alicorn, enemy, hay, fence, paperToward, 0.25f, bgTint);

        private static Theme Dark(string id, string name, string achievement, string s1, string s2, string s3, string s4, string s5,
            string bg, string ink, string accent, string good, string bad, string earth, string unicorn, string pegasus,
            string alicorn, string enemy, string hay, string fence, string paperToward)
            => Build(id, name, achievement, new[] { s1, s2, s3, s4, s5 }, bg, ink, accent, good, bad, earth, unicorn, pegasus,
                     alicorn, enemy, hay, fence, paperToward, 0.18f, null);

        private static Theme Build(string id, string name, string achievement, string[] swatch,
            string bg, string ink, string accent, string good, string bad, string earth, string unicorn, string pegasus,
            string alicorn, string enemy, string hay, string fence, string paperToward, float paperMix, string? bgTint)
        {
            Color back = Hex(bg);
            if (bgTint != null) back = Mix(back, Hex(bgTint), 0.18f); // a palette with no pale colour: a pale wash of one
            Color i = Readable(Hex(ink), back, 4.5f, Color.Black, Color.White);
            Color T(string c) => Readable(Hex(c), back, TextContrast, i, i);
            Color A(string c) => Readable(Hex(c), back, ArtContrast, i, i);
            return new Theme
            {
                Id = id, Name = name, AchievementId = achievement,
                Swatch = swatch.Select(Hex).ToArray(),
                Background = back,
                Paper = Mix(back, Hex(paperToward), paperMix),
                Ink = i,
                Accent = T(accent), Good = T(good), Bad = T(bad),
                Earth = A(earth), Unicorn = A(unicorn), Pegasus = A(pegasus), Alicorn = A(alicorn),
                Enemy = A(enemy), Hay = A(hay), Fence = A(fence),
            };
        }

        /// <summary> Moves c toward `toward` (a bit at a time) until it stands out from the background enough. </summary>
        private static Color Readable(Color c, Color background, float minContrast, Color towardIfLightBg, Color towardIfDarkBg)
        {
            Color toward = Luminance(background) > 0.4f ? towardIfLightBg : towardIfDarkBg;
            if (Contrast(toward, background) < minContrast) toward = Luminance(background) > 0.4f ? Color.Black : Color.White;
            for (float t = 0; t <= 1f && Contrast(c, background) < minContrast; t += 0.05f)
                c = Mix(c, toward, 0.05f / (1.05f - t));
            return c;
        }

        public static float Luminance(Color c)
        {
            static float Ch(byte v) { float x = v / 255f; return x <= 0.03928f ? x / 12.92f : MathF.Pow((x + 0.055f) / 1.055f, 2.4f); }
            return 0.2126f * Ch(c.R) + 0.7152f * Ch(c.G) + 0.0722f * Ch(c.B);
        }

        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (MathF.Max(la, lb) + 0.05f) / (MathF.Min(la, lb) + 0.05f);
        }

        public static Theme Current { get; private set; } = Default;

        public static bool IsUnlocked(Theme t) =>
            t.AchievementId == null || Achievements.All.Any(a => a.Id == t.AchievementId && Achievements.IsUnlocked(a));

        public static Theme? ForAchievement(Achievement a) => All.FirstOrDefault(t => t.AchievementId == a.Id);

        /// <summary> Switches theme (if unlocked) and remembers it in settings.txt. </summary>
        public static void Use(Theme t)
        {
            if (!IsUnlocked(t)) return;
            Current = t;
            Settings.ThemeId = t.Id;
            Settings.Save();
        }

        /// <summary> At start-up, after Settings and Achievements are loaded. Unknown or locked = Default. </summary>
        public static void ApplySaved()
        {
            Theme? t = All.FirstOrDefault(x => x.Id == Settings.ThemeId);
            Current = t != null && IsUnlocked(t) ? t : Default;
        }
    }
}
