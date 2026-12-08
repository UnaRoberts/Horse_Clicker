namespace HorseClicker;

/// <summary>
/// Wipes the save and starts a brand-new ranch. The sidebar asks "Sure?" first.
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
        Toast.Show("A fresh new ranch! Buy your first horse.", Toast.Good);
    }
}
