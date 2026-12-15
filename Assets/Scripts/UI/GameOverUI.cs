using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays match results, score/role statistics, level unlock notice, and Play Again / Main Menu buttons.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    private static readonly Color VictoryColor = new Color32(0x38, 0xFE, 0xDC, 255);
    private static readonly Color DefeatColor = new Color32(0xC5, 0x11, 0x11, 255);

    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private AudioManager audioManager;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text outcomeTitleText;
    [SerializeField] private TMP_Text winningTeamText;
    [SerializeField] private TMP_Text humanRoleText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text statsSummaryText;
    [SerializeField] private TMP_Text unlockedLevelNoticeText;

    [Header("Buttons")]
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button mainMenuButton;

    private bool hasShownResults;

    private void Start()
    {
        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (gameManager == null)
        {
            return;
        }

        if (gameManager.State == GameState.GameOver && !hasShownResults)
        {
            ShowGameOverResults();
        }
        else if (gameManager.State != GameState.GameOver && hasShownResults)
        {
            hasShownResults = false;
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }
    }

    public void OnPlayAgainClicked()
    {
        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }

        LevelManager.LoadLevel(GetCurrentLevelNumber());
    }

    public void OnMainMenuClicked()
    {
        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }

        LevelManager.LoadMainMenu();
    }

    private void ShowGameOverResults()
    {
        hasShownResults = true;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Character human = gameManager.HumanPlayer;
        bool isVictory = human != null && gameManager.HasWinner && human.Team == gameManager.Winner;

        if (outcomeTitleText != null)
        {
            outcomeTitleText.text = isVictory ? "VICTORY" : "YOU LOSE!!!";
            outcomeTitleText.color = isVictory ? VictoryColor : DefeatColor;
        }

        if (winningTeamText != null)
        {
            winningTeamText.text = gameManager.Winner == Team.Impostors
                ? "Impostors Win"
                : "Crewmates Win";
        }

        if (humanRoleText != null)
        {
            string roleName = human != null ? human.Role.ToString() : "Unknown";
            humanRoleText.text = $"Your Role: {roleName}";
        }

        ScoreManager scoreManager = gameManager.ScoreManager;
        if (finalScoreText != null)
        {
            int finalScore = scoreManager != null ? scoreManager.Score : 0;
            finalScoreText.text = $"Final Score: {finalScore}";
        }

        if (statsSummaryText != null)
        {
            statsSummaryText.text = BuildStatsSummary(human, scoreManager);
        }

        HandleVictoryLevelUnlock(isVictory);
        PlayOutcomeAudio(isVictory);
    }

    private void HandleVictoryLevelUnlock(bool isVictory)
    {
        if (unlockedLevelNoticeText == null)
        {
            if (isVictory)
            {
                LevelManager.UnlockNextLevelOnVictory(GetCurrentLevelNumber());
            }
            return;
        }

        if (!isVictory)
        {
            unlockedLevelNoticeText.gameObject.SetActive(false);
            return;
        }

        int currentLevel = GetCurrentLevelNumber();
        int previousHighest = LevelManager.GetHighestUnlockedLevel();
        LevelManager.UnlockNextLevelOnVictory(currentLevel);
        int newHighest = LevelManager.GetHighestUnlockedLevel();

        if (newHighest > previousHighest)
        {
            unlockedLevelNoticeText.gameObject.SetActive(true);
            unlockedLevelNoticeText.text = $"Level {newHighest} Unlocked!";

            if (audioManager != null)
            {
                audioManager.PlayLevelUnlockSFX();
            }
        }
        else
        {
            unlockedLevelNoticeText.gameObject.SetActive(false);
        }
    }

    private void PlayOutcomeAudio(bool isVictory)
    {
        if (audioManager == null)
        {
            return;
        }

        if (isVictory)
        {
            audioManager.PlayVictoryMusic();
        }
        else
        {
            audioManager.PlayDefeatMusic();
        }
    }

    private static string BuildStatsSummary(Character human, ScoreManager scoreManager)
    {
        int tasksCompleted = scoreManager != null ? scoreManager.TasksCompleted : 0;
        int killsCount = scoreManager != null ? scoreManager.KillsCount : 0;
        int revivalsCount = scoreManager != null ? scoreManager.RevivalsCount : 0;

        if (human == null)
        {
            return $"Tasks Completed: {tasksCompleted}";
        }

        switch (human.Role)
        {
            case Role.Impostor:
                return $"Kills: {killsCount}";
            case Role.Doctor:
                return $"Tasks Completed: {tasksCompleted}  |  Revivals: {revivalsCount}";
            default:
                return $"Tasks Completed: {tasksCompleted}";
        }
    }

    private int GetCurrentLevelNumber()
    {
        if (gameManager != null && gameManager.CurrentLevelSettings != null)
        {
            return gameManager.CurrentLevelSettings.LevelNumber;
        }

        return GameConfiguration.IsValidLevel(GameConfiguration.SelectedLevel)
            ? GameConfiguration.SelectedLevel
            : 1;
    }
}
