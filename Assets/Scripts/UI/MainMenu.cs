using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls Main Menu panel navigation, match configuration selection, and starting a level.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject levelSelectionPanel;
    [SerializeField] private GameObject gameConfigPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Optional Sub-Controllers")]
    [SerializeField] private LevelSelectionUI levelSelectionUI;
    [SerializeField] private SettingsUI settingsUI;
    [SerializeField] private AudioManager audioManager;

    [Header("Match Configuration UI")]
    [SerializeField] private TMP_Text selectedLevelText;
    [SerializeField] private TMP_Text totalPlayersText;
    [SerializeField] private TMP_Text impostorCountText;
    [SerializeField] private TMP_Text doctorInfoText;
    [SerializeField] private TMP_Text configErrorText;
    [SerializeField] private Button startMatchButton;

    private int selectedLevel = 1;
    private int selectedTotalPlayers = 6;
    private int selectedImpostorCount = 1;

    private void Start()
    {
        Time.timeScale = 1f;

        selectedLevel = GameConfiguration.IsValidLevel(GameConfiguration.SelectedLevel)
            ? GameConfiguration.SelectedLevel
            : 1;
        selectedTotalPlayers = GameConfiguration.TotalPlayers;
        selectedImpostorCount = GameConfiguration.ImpostorCount;

        if (!GameConfiguration.IsValidConfiguration(selectedTotalPlayers, selectedImpostorCount))
        {
            selectedTotalPlayers = 6;
            selectedImpostorCount = 1;
        }

        RefreshConfigurationUI();
        ShowMainMenu();

        if (audioManager == null)
        {
            audioManager = FindObjectOfType<AudioManager>();
        }
        if (audioManager != null)
        {
            audioManager.PlayMenuMusic();
        }
    }

    public void ShowMainMenu()
    {
        PlayClickSFX();
        SetActivePanel(mainMenuPanel);
    }

    public void OpenLevelSelection()
    {
        PlayClickSFX();
        SetActivePanel(levelSelectionPanel);

        if (levelSelectionUI != null)
        {
            levelSelectionUI.RefreshCards();
        }
    }

    public void OpenGameConfiguration(int selectedLevelNumber)
    {
        PlayClickSFX();
        if (!LevelManager.IsLevelUnlocked(selectedLevelNumber))
        {
            SetConfigError($"Level {selectedLevelNumber} is locked.");
            Debug.LogWarning($"MainMenu: Attempted to configure locked level {selectedLevelNumber}.");
            return;
        }

        selectedLevel = selectedLevelNumber;
        SetActivePanel(gameConfigPanel);
        RefreshConfigurationUI();
    }

    public void OpenHowToPlay()
    {
        PlayClickSFX();
        SetActivePanel(howToPlayPanel);
    }

    public void OpenSettings()
    {
        PlayClickSFX();
        SetActivePanel(settingsPanel);

        if (settingsUI != null)
        {
            settingsUI.SetInMatchPauseMode(false);
            settingsUI.LoadSettings();
        }
    }

    public void ExitGame()
    {
        PlayClickSFX();
        Application.Quit();
    }

    public void SelectTotalPlayers(int count)
    {
        PlayClickSFX();
        selectedTotalPlayers = count;
        RefreshConfigurationUI();
    }

    public void SelectImpostorCount(int count)
    {
        PlayClickSFX();
        selectedImpostorCount = count;
        RefreshConfigurationUI();
    }

    public void StartMatch()
    {
        PlayClickSFX();
        if (!LevelManager.IsLevelUnlocked(selectedLevel))
        {
            SetConfigError($"Level {selectedLevel} is locked.");
            return;
        }

        if (!GameConfiguration.TrySetMatchConfiguration(selectedLevel, selectedTotalPlayers, selectedImpostorCount))
        {
            RefreshConfigurationUI();
            return;
        }

        SetConfigError(string.Empty);
        LevelManager.LoadLevel(selectedLevel);
    }

    private void RefreshConfigurationUI()
    {
        if (selectedLevelText != null)
        {
            selectedLevelText.text = $"Level {selectedLevel}";
        }

        if (totalPlayersText != null)
        {
            totalPlayersText.text = selectedTotalPlayers.ToString();
        }

        if (impostorCountText != null)
        {
            impostorCountText.text = selectedImpostorCount.ToString();
        }

        if (doctorInfoText != null)
        {
            doctorInfoText.text = "Doctor: 1 (Fixed)";
        }

        bool isValidConfig = GameConfiguration.IsValidConfiguration(selectedTotalPlayers, selectedImpostorCount);
        bool isUnlocked = LevelManager.IsLevelUnlocked(selectedLevel);

        if (!isUnlocked)
        {
            SetConfigError($"Level {selectedLevel} is locked.");
        }
        else if (!isValidConfig)
        {
            if (selectedTotalPlayers == 6 && selectedImpostorCount == 3)
            {
                SetConfigError("6 players with 3 impostors is not allowed. Crewmates must outnumber Impostors.");
            }
            else
            {
                SetConfigError("Invalid configuration. Choose 6, 8, or 10 players and 1, 2, or 3 impostors.");
            }
        }
        else
        {
            SetConfigError(string.Empty);
        }

        if (startMatchButton != null)
        {
            startMatchButton.interactable = isUnlocked && isValidConfig;
        }
    }

    private void SetConfigError(string message)
    {
        if (configErrorText != null)
        {
            configErrorText.text = message;
        }
    }

    private void PlayClickSFX()
    {
        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }
    }

    private void SetActivePanel(GameObject activePanel)
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(mainMenuPanel == activePanel);
        }

        if (levelSelectionPanel != null)
        {
            levelSelectionPanel.SetActive(levelSelectionPanel == activePanel);
        }

        if (gameConfigPanel != null)
        {
            gameConfigPanel.SetActive(gameConfigPanel == activePanel);
        }

        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(howToPlayPanel == activePanel);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(settingsPanel == activePanel);
        }
    }
}
