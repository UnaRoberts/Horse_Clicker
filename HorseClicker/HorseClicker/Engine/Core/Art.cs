using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// Loads every picture once so scenes can share them.
    ///
    /// Our ASCII art PNGs are black text on a solid white background. LoadInk() turns
    /// them into "ink": the white becomes see-through and the dark text becomes
    /// solid. The result is drawn in white, so whatever Tint we pass becomes the
    /// ink colour (that's how Unicorns are purple and enemy horses are red).
    /// </summary>
    public static class Art
    {
        public static Texture2D Earth;
        public static Texture2D Unicorn;
        public static Texture2D Pegasus;
        public static Texture2D Hay;
        public static Texture2D Home;
        public static Texture2D Pen;
        public static Texture2D FinishFlag;

        // Ink colours for each horse type (GDD 2.1: "Subtle Visual Differences")
        public static readonly Color EarthInk = new(70, 45, 25, 255);
        public static readonly Color UnicornInk = new(120, 50, 150, 255);
        public static readonly Color PegasusInk = new(35, 85, 170, 255);
        public static readonly Color EnemyInk = new(185, 30, 30, 255);
        public static readonly Color HayInk = new(150, 110, 20, 255);
        public static readonly Color FenceInk = new(110, 75, 40, 255);

        private const float InkBoost = 2f; // make faint ASCII lines darker

        public static void LoadAll()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Assets");
            Earth = LoadInk(Path.Combine(dir, "Horses", "Horse.png"));
            Unicorn = LoadInk(Path.Combine(dir, "Horses", "Unicorn.png"));
            Pegasus = LoadInk(Path.Combine(dir, "Horses", "Pegasus.png"));
            Hay = LoadInk(Path.Combine(dir, "Assets", "Hay.png"));
            Home = LoadInk(Path.Combine(dir, "Assets", "Home.png"));
            Pen = LoadInk(Path.Combine(dir, "Assets", "Pen.png"), thicken: false);
            FinishFlag = LoadInk(Path.Combine(dir, "Assets", "Finish_Line.png"));
        }

        public static Texture2D HorseTexture(HorseType type) => type switch
        {
            HorseType.Unicorn => Unicorn,
            HorseType.Pegasus => Pegasus,
            _ => Earth,
        };

        public static Color HorseInk(HorseType type) => type switch
        {
            HorseType.Unicorn => UnicornInk,
            HorseType.Pegasus => PegasusInk,
            _ => EarthInk,
        };

        private static Texture2D LoadInk(string path, bool thicken = true)
        {
            if (!File.Exists(path))
            {
                Console.WriteLine($"Missing art: {path}");
                Image missing = Raylib.GenImageChecked(64, 64, 8, 8, Color.Magenta, Color.Black);
                Texture2D t = Raylib.LoadTextureFromImage(missing);
                Raylib.UnloadImage(missing);
                return t;
            }

            Image picture = Raylib.LoadImage(path);

            int w = picture.Width, h = picture.Height;

            // 1. How dark is every pixel? (0 = white paper, 1 = black ink)
            float[] dark = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = Raylib.GetImageColor(picture, x, y);
                    dark[y * w + x] = (1f - (c.R + c.G + c.B) / (3f * 255f)) * (c.A / 255f);
                }
            }

            // 2. Our ASCII lines are thin, so thicken them a little ("dilate") and boost them.
            //    Otherwise they almost vanish when the picture is drawn small.
            int r = thicken ? Math.Max(1, w / 220) : 0;
            float[] thick = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float best = 0;
                    for (int dy = -r; dy <= r; dy++)
                    {
                        int yy = y + dy;
                        if (yy < 0 || yy >= h) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int xx = x + dx;
                            if (xx < 0 || xx >= w) continue;
                            best = MathF.Max(best, dark[yy * w + xx]);
                        }
                    }
                    thick[y * w + x] = best;
                }
            }

            // 3. A white picture that is solid where the ink was and see-through elsewhere
            Image ink = Raylib.GenImageColor(w, h, Color.Blank);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float alpha = Math.Clamp(thick[y * w + x] * InkBoost, 0f, 1f);
                    if (alpha > 0.02f)
                        Raylib.ImageDrawPixel(ref ink, x, y, new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255)));
                }
            }

            Texture2D texture = Raylib.LoadTextureFromImage(ink);
            // Our art is big and gets drawn small; mipmaps keep the thin ASCII lines from flickering
            Raylib.GenTextureMipmaps(ref texture);
            Raylib.SetTextureFilter(texture, TextureFilter.Trilinear);
            Raylib.SetTextureWrap(texture, TextureWrap.Clamp); // no stray lines at the edges

            Raylib.UnloadImage(picture);
            Raylib.UnloadImage(ink);
            return texture;
        }
    }
}
