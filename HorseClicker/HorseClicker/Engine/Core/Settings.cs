using System.Globalization;
using Raylib_cs;

namespace HorseClicker
{
    /// <summary>
    /// Player settings, saved next to the save file in settings.txt (same "key: value" style).
    /// Settings are kept separate from the save so "New Game" doesn't reset them.
    /// </summary>
    public static class Settings
    {
        public static bool Fullscreen;
        public static bool ShowFps;
        public static bool Autosave = true;
        public static bool ConfirmSell = true;
        public static bool Tutorials = true; // new games start with the tutorial pop-ups

        public static string SettingsPath => Path.Combine(SaveButton.SaveFolder, "settings.txt");

        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (string raw in File.ReadAllLines(SettingsPath))
                {
                    int colon = raw.IndexOf(':');
                    if (colon < 0) continue;
                    string key = raw[..colon].Trim();
                    bool on = raw[(colon + 1)..].Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
                    switch (key)
                    {
                        case "fullscreen": Fullscreen = on; break;
                        case "showFps": ShowFps = on; break;
                        case "autosave": Autosave = on; break;
                        case "confirmSell": ConfirmSell = on; break;
                        case "tutorials": Tutorials = on; break;
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't read settings: {e.Message}");
            }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(SaveButton.SaveFolder);
                File.WriteAllLines(SettingsPath, new[]
                {
                    $"fullscreen: {Fullscreen}",
                    $"showFps: {ShowFps}",
                    $"autosave: {Autosave}",
                    $"confirmSell: {ConfirmSell}",
                    $"tutorials: {Tutorials}",
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"Couldn't save settings: {e.Message}");
            }
        }

        /// <summary> Makes the real window match the Fullscreen setting. </summary>
        public static void ApplyFullscreen()
        {
            bool isFull = Raylib.IsWindowState(ConfigFlags.BorderlessWindowMode);
            if (isFull != Fullscreen)
                Raylib.ToggleBorderlessWindowed();
        }
    }
}
