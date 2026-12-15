using UnityEngine;

/// <summary>
/// Plays background music and sound effects using serialized AudioSources and AudioClips.
/// Reads saved volume preferences from SettingsUI PlayerPrefs keys.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource footstepSource;

    [Header("Music Clips")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameplayMusic;
    [SerializeField] private AudioClip meetingMusic;
    [SerializeField] private AudioClip victoryMusic;
    [SerializeField] private AudioClip defeatMusic;

    [Header("SFX Clips")]
    [SerializeField] private AudioClip buttonClickSFX;
    [SerializeField] private AudioClip footstepSFX;
    [SerializeField] private AudioClip roleRevealSFX;
    [SerializeField] private AudioClip killSFX;
    [SerializeField] private AudioClip reviveSFX;
    [SerializeField] private AudioClip reportSFX;
    [SerializeField] private AudioClip meetingAlarmSFX;
    [SerializeField] private AudioClip voteSFX;
    [SerializeField] private AudioClip ejectionSFX;
    [SerializeField] private AudioClip taskCompleteSFX;
    [SerializeField] private AudioClip levelUnlockSFX;
    [SerializeField] private AudioClip cutsceneTransitionSFX;

    private void Awake()
    {
        RefreshVolumesFromSettings();
    }

    public void RefreshVolumesFromSettings()
    {
        float musicVolume = SettingsUI.GetSavedMusicVolume();
        float sfxVolume = SettingsUI.GetSavedSFXVolume();
        ApplyVolumes(musicVolume, sfxVolume);
    }

    public void ApplyVolumes(float music, float sfx)
    {
        float clampedMusic = Mathf.Clamp01(music);
        float clampedSfx = Mathf.Clamp01(sfx);

        if (musicSource != null)
        {
            musicSource.volume = clampedMusic;
        }

        if (sfxSource != null)
        {
            sfxSource.volume = clampedSfx;
        }

        if (footstepSource != null)
        {
            footstepSource.volume = clampedSfx;
        }
    }

    public void PlayMenuMusic()
    {
        PlayMusic(menuMusic, true);
    }

    public void PlayGameplayMusic()
    {
        PlayMusic(gameplayMusic, true);
    }

    public void PlayMeetingMusic()
    {
        StopFootsteps();
        PlayMusic(meetingMusic, true);
    }

    public void PlayVictoryMusic()
    {
        StopFootsteps();
        PlayMusic(victoryMusic, false);
    }

    public void PlayDefeatMusic()
    {
        StopFootsteps();
        PlayMusic(defeatMusic, false);
    }

    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null)
        {
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    public void SetFootstepsPlaying(bool isMoving)
    {
        if (footstepSource == null || footstepSFX == null)
        {
            return;
        }

        if (isMoving)
        {
            if (footstepSource.clip != footstepSFX)
            {
                footstepSource.clip = footstepSFX;
            }

            if (!footstepSource.isPlaying)
            {
                footstepSource.loop = true;
                footstepSource.Play();
            }
        }
        else if (footstepSource.isPlaying)
        {
            footstepSource.Stop();
        }
    }

    public void StopFootsteps()
    {
        if (footstepSource != null && footstepSource.isPlaying)
        {
            footstepSource.Stop();
        }
    }

    public void PlayKillSFX()
    {
        PlaySFX(killSFX);
    }

    public void PlayReviveSFX()
    {
        PlaySFX(reviveSFX);
    }

    public void PlayReportSFX()
    {
        PlaySFX(reportSFX);
    }

    public void PlayMeetingAlarmSFX()
    {
        PlaySFX(meetingAlarmSFX);
    }

    public void PlayVoteSFX()
    {
        PlaySFX(voteSFX);
    }

    public void PlayEjectionSFX()
    {
        PlaySFX(ejectionSFX);
    }

    public void PlayTaskCompleteSFX()
    {
        PlaySFX(taskCompleteSFX);
    }

    public void PlayButtonClickSFX()
    {
        PlaySFX(buttonClickSFX);
    }

    public void PlayRoleRevealSFX()
    {
        PlaySFX(roleRevealSFX);
    }

    public void PlayLevelUnlockSFX()
    {
        PlaySFX(levelUnlockSFX);
    }

    public void PlayCutsceneTransitionSFX()
    {
        PlaySFX(cutsceneTransitionSFX);
    }

    private void PlayMusic(AudioClip clip, bool loop)
    {
        if (musicSource == null || clip == null)
        {
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = clip;
        musicSource.loop = loop;
        musicSource.Play();
    }
}
