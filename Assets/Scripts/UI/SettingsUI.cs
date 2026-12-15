using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages player customization (MainMenu only) and audio volume settings (MainMenu and Pause).
/// </summary>
public class SettingsUI : MonoBehaviour
{
    private struct ColorOption
    {
        public readonly string Name;
        public readonly Color Color;

        public ColorOption(string name, Color32 color)
        {
            Name = name;
            Color = color;
        }
    }

    public const string PlayerNameKey = "PlayerName";
    public const string PlayerColorKey = "PlayerColor";
    public const string MusicVolumeKey = "MusicVolume";
    public const string SFXVolumeKey = "SFXVolume";

    private const string DefaultPlayerName = "Player";
    private const string DefaultPlayerColor = "Red";

    private static readonly ColorOption[] ApprovedColors =
    {
        new ColorOption("Red", new Color32(0xC5, 0x11, 0x11, 255)),     // #C51111
        new ColorOption("Blue", new Color32(0x13, 0x2E, 0xD1, 255)),    // #132ED1
        new ColorOption("Green", new Color32(0x11, 0x7F, 0x2D, 255)),   // #117F2D
        new ColorOption("Pink", new Color32(0xED, 0x54, 0xBA, 255)),    // #ED54BA
        new ColorOption("Orange", new Color32(0xEF, 0x7D, 0x0D, 255)),  // #EF7D0D
        new ColorOption("Yellow", new Color32(0xF5, 0xF5, 0x57, 255)),  // #F5F557
        new ColorOption("Black", new Color32(0x3F, 0x47, 0x4E, 255)),   // #3F474E
        new ColorOption("White", new Color32(0xD6, 0xE0, 0xF0, 255)),   // #D6E0F0
        new ColorOption("Purple", new Color32(0x6B, 0x2F, 0xBC, 255)),  // #6B2FBC
        new ColorOption("Brown", new Color32(0x71, 0x49, 0x1E, 255)),   // #71491E
        new ColorOption("Cyan", new Color32(0x38, 0xFE, 0xDC, 255)),    // #38FEDC
        new ColorOption("Lime", new Color32(0x50, 0xEF, 0x39, 255))     // #50EF39
    };

    [Header("Customization UI")]
    [SerializeField] private GameObject customizationSection;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private Image characterPreviewImage;

    [Header("Audio UI")]
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text musicPercentText;
    [SerializeField] private TMP_Text sfxPercentText;

    private bool isInMatchPauseMode;
    private bool isLoading;
    private string currentName = DefaultPlayerName;
    private string currentColorName = DefaultPlayerColor;
    private float currentMusicVolume = 1f;
    private float currentSfxVolume = 1f;

    private void OnEnable()
    {
        LoadSettings();
    }

    public static float GetSavedMusicVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
    }

    public static float GetSavedSFXVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolumeKey, 1f));
    }

    public void SetInMatchPauseMode(bool inMatch)
    {
        isInMatchPauseMode = inMatch;

        if (customizationSection != null)
        {
            customizationSection.SetActive(!inMatch);
        }
    }

    public void LoadSettings()
    {
        isLoading = true;

        currentName = SanitizeName(PlayerPrefs.GetString(PlayerNameKey, DefaultPlayerName));
        string savedColor = PlayerPrefs.GetString(PlayerColorKey, DefaultPlayerColor);
        ColorOption colorOption = FindColorOption(savedColor);
        currentColorName = colorOption.Name;

        currentMusicVolume = GetSavedMusicVolume();
        currentSfxVolume = GetSavedSFXVolume();

        if (customizationSection != null)
        {
            customizationSection.SetActive(!isInMatchPauseMode);
        }

        if (nameInput != null)
        {
            nameInput.characterLimit = GameConstants.MaxPlayerNameLength;
            nameInput.SetTextWithoutNotify(currentName);
        }

        if (characterPreviewImage != null)
        {
            characterPreviewImage.color = colorOption.Color;
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(currentMusicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(currentSfxVolume);
        }

        if (audioManager == null)
        {
            audioManager = FindObjectOfType<AudioManager>();
        }

        UpdateVolumeTexts();
        if (audioManager != null)
        {
            audioManager.ApplyVolumes(currentMusicVolume, currentSfxVolume);
        }
        isLoading = false;
    }

    public void SelectColorByName(string colorName)
    {
        if (isInMatchPauseMode)
        {
            return;
        }

        ColorOption colorOption = FindColorOption(colorName);
        currentColorName = colorOption.Name;

        if (characterPreviewImage != null)
        {
            characterPreviewImage.color = colorOption.Color;
        }

        SaveSettings();
    }

    public void OnNameChanged(string rawName)
    {
        if (isLoading || isInMatchPauseMode)
        {
            return;
        }

        currentName = SanitizeName(rawName);

        if (nameInput != null && nameInput.text != currentName)
        {
            nameInput.SetTextWithoutNotify(currentName);
        }

        SaveSettings();
    }

    public void OnMusicVolumeChanged(float value01)
    {
        if (isLoading)
        {
            return;
        }

        currentMusicVolume = Mathf.Clamp01(value01);
        UpdateVolumeTexts();
        if (audioManager != null)
        {
            audioManager.ApplyVolumes(currentMusicVolume, currentSfxVolume);
        }
        SaveSettings();
    }

    public void OnSFXVolumeChanged(float value01)
    {
        if (isLoading)
        {
            return;
        }

        currentSfxVolume = Mathf.Clamp01(value01);
        UpdateVolumeTexts();
        if (audioManager != null)
        {
            audioManager.ApplyVolumes(currentMusicVolume, currentSfxVolume);
        }
        SaveSettings();
    }

    public void SaveSettings()
    {
        if (!isInMatchPauseMode && nameInput != null && !isLoading)
        {
            currentName = SanitizeName(nameInput.text);
            nameInput.SetTextWithoutNotify(currentName);
        }

        if (!isInMatchPauseMode)
        {
            PlayerPrefs.SetString(PlayerNameKey, currentName);
            PlayerPrefs.SetString(PlayerColorKey, currentColorName);
        }

        PlayerPrefs.SetFloat(MusicVolumeKey, currentMusicVolume);
        PlayerPrefs.SetFloat(SFXVolumeKey, currentSfxVolume);
        PlayerPrefs.Save();
    }

    private void UpdateVolumeTexts()
    {
        if (musicPercentText != null)
        {
            musicPercentText.text = $"{Mathf.RoundToInt(currentMusicVolume * 100f)}%";
        }

        if (sfxPercentText != null)
        {
            sfxPercentText.text = $"{Mathf.RoundToInt(currentSfxVolume * 100f)}%";
        }
    }

    private static string SanitizeName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return DefaultPlayerName;
        }

        string trimmed = rawName.Trim();
        if (trimmed.Length > GameConstants.MaxPlayerNameLength)
        {
            trimmed = trimmed.Substring(0, GameConstants.MaxPlayerNameLength);
        }

        return string.IsNullOrEmpty(trimmed) ? DefaultPlayerName : trimmed;
    }

    private static ColorOption FindColorOption(string colorName)
    {
        if (!string.IsNullOrWhiteSpace(colorName))
        {
            string trimmed = colorName.Trim();
            for (int i = 0; i < ApprovedColors.Length; i++)
            {
                if (string.Equals(ApprovedColors[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return ApprovedColors[i];
                }
            }
        }

        return ApprovedColors[0];
    }
}
