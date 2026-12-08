namespace HorseClicker;

/// <summary>
/// Wipes the save and starts a brand-new ranch. Used by "New Game" on the title screen
/// (which asks "Start a new ranch?" first if there's a save).
/// </summary>
public static class RestartGameButton
{
    public static void Restart()
    {
        try
        {
            if (File.Exists(SaveButton.SavePath))
                File.Delete(SaveButton.SavePath);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Couldn't delete save: {e.Message}");
        }

        GameState.Current = new GameState();
        Toast.Clear();
        FloatingText.Clear();
    }
}
