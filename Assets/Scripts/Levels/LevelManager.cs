using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages level unlock progression and scene transitions between MainMenu and Level scenes.
/// </summary>
public static class LevelManager
{
    public const string HighestUnlockedLevelKey = "HighestUnlockedLevel";

    private const int MinLevel = 1;
    private const int MaxLevel = 3;
    private const string MainMenuSceneName = "MainMenu";

    public static int GetHighestUnlockedLevel()
    {
        int savedLevel = PlayerPrefs.GetInt(HighestUnlockedLevelKey, MinLevel);
        return Mathf.Clamp(savedLevel, MinLevel, MaxLevel);
    }

    public static bool IsLevelUnlocked(int level)
    {
        if (!GameConfiguration.IsValidLevel(level))
        {
            return false;
        }

        return level <= GetHighestUnlockedLevel();
    }

    /// <summary>
    /// Unlocks the next level only after a match victory. Never call on defeat.
    /// </summary>
    public static void UnlockNextLevelOnVictory(int completedLevel)
    {
        if (!GameConfiguration.IsValidLevel(completedLevel))
        {
            return;
        }

        int nextLevel = Mathf.Clamp(completedLevel + 1, MinLevel, MaxLevel);
        int currentHighest = GetHighestUnlockedLevel();

        if (nextLevel > currentHighest)
        {
            PlayerPrefs.SetInt(HighestUnlockedLevelKey, nextLevel);
            PlayerPrefs.Save();
        }
    }

    public static string GetLevelSceneName(int level)
    {
        switch (level)
        {
            case 1:
                return "Level1";
            case 2:
                return "Level2";
            case 3:
                return "Level3";
            default:
                return string.Empty;
        }
    }

    public static void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuSceneName);
    }

    public static void LoadLevel(int level)
    {
        if (!GameConfiguration.IsValidLevel(level) || !IsLevelUnlocked(level))
        {
            Debug.LogWarning($"LevelManager: Cannot load level {level}. It is either invalid or locked.");
            return;
        }

        string sceneName = GetLevelSceneName(level);
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError($"LevelManager: No scene name mapped for level {level}.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public static void ReloadCurrentLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void ResetAllProgress()
    {
        PlayerPrefs.SetInt(HighestUnlockedLevelKey, MinLevel);
        PlayerPrefs.Save();
    }
}
