namespace HorseClicker;

/// <summary>
/// Wipes the CURRENT save slot and starts a brand-new ranch. Used by "New Game" on the title screen
/// (which asks "Start over in slot N?" first if that slot has a ranch) and "Play again".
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
