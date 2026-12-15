using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the in-match pause menu and audio-only settings panel during pause.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private SettingsUI settingsUI;
    [SerializeField] private AudioManager audioManager;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartMatchButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button mainMenuButton;

    private bool wasPaused;
    private bool isShowingSettings;

    private void Start()
    {
        BindButtons();
        HideAllPanels();
    }

    private void Update()
    {
        bool isPaused = gameManager != null && gameManager.IsPaused;

        if (isPaused != wasPaused)
        {
            wasPaused = isPaused;
            if (isPaused)
            {
                isShowingSettings = false;
                RefreshPanelVisibility();
            }
            else
            {
                isShowingSettings = false;
                HideAllPanels();

                if (audioManager != null)
                {
                    audioManager.RefreshVolumesFromSettings();
                }
            }
        }
    }

    public void OnResumeClicked()
    {
        PlayClickSFX();

        if (gameManager != null)
        {
            gameManager.SetPaused(false);
        }
    }

    public void OnRestartMatchClicked()
    {
        PlayClickSFX();
        Time.timeScale = 1f;
        LevelManager.LoadLevel(GetCurrentLevelNumber());
    }

    public void OnSettingsClicked()
    {
        PlayClickSFX();
        isShowingSettings = true;

        if (settingsUI != null)
        {
            settingsUI.SetInMatchPauseMode(true);
        }

        RefreshPanelVisibility();
    }

    public void OnCloseSettingsClicked()
    {
        PlayClickSFX();
        isShowingSettings = false;

        if (audioManager != null)
        {
            audioManager.RefreshVolumesFromSettings();
        }

        RefreshPanelVisibility();
    }

    public void OnMainMenuClicked()
    {
        PlayClickSFX();
        Time.timeScale = 1f;
        LevelManager.LoadMainMenu();
    }

    private void BindButtons()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(OnResumeClicked);
        }

        if (restartMatchButton != null)
        {
            restartMatchButton.onClick.AddListener(OnRestartMatchClicked);
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OnSettingsClicked);
        }

        if (settingsBackButton != null)
        {
            settingsBackButton.onClick.AddListener(OnCloseSettingsClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }
    }

    private void RefreshPanelVisibility()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(!isShowingSettings);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(isShowingSettings);
        }
    }

    private void HideAllPanels()
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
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

    private void PlayClickSFX()
    {
        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }
    }
}
