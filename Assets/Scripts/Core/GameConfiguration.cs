/// <summary>
/// Holds static match settings passed from MainMenu to Level scenes.
/// </summary>
public static class GameConfiguration
{
    public static int SelectedLevel { get; private set; } = 1;
    public static int TotalPlayers { get; private set; } = 6;
    public static int ImpostorCount { get; private set; } = 1;

    public static bool IsValidLevel(int level)
    {
        return level >= 1 && level <= 3;
    }

    public static bool IsValidConfiguration(int totalPlayers, int impostorCount)
    {
        bool validPlayers = totalPlayers == 6 || totalPlayers == 8 || totalPlayers == 10;
        bool validImpostors = impostorCount == 1 || impostorCount == 2 || impostorCount == 3;

        if (!validPlayers || !validImpostors)
        {
            return false;
        }

        // Prevent 6 players with 3 impostors so Crewmates always outnumber Impostors at start.
        if (totalPlayers == 6 && impostorCount == 3)
        {
            return false;
        }

        return true;
    }

    public static bool TrySetMatchConfiguration(int level, int totalPlayers, int impostorCount)
    {
        if (!IsValidLevel(level) || !IsValidConfiguration(totalPlayers, impostorCount))
        {
            return false;
        }

        SelectedLevel = level;
        TotalPlayers = totalPlayers;
        ImpostorCount = impostorCount;
        return true;
    }

    public static void ResetToDefaults()
    {
        SelectedLevel = 1;
        TotalPlayers = 6;
        ImpostorCount = 1;
    }
}
