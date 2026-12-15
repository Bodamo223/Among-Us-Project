using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the non-skippable 3-second level intro cutscene (0.5s fade in, 2s hold, 0.5s fade out)
/// using CanvasGroup and Coroutine, then triggers RoleRevealUI.
/// </summary>
public class CutsceneController : MonoBehaviour
{
    private const float FadeInDuration = 0.5f;
    private const float HoldDuration = 2f;
    private const float FadeOutDuration = 0.5f;

    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private LevelSettings levelSettings;
    [SerializeField] private RoleRevealUI roleRevealUI;
    [SerializeField] private AudioManager audioManager;

    [Header("Cutscene UI")]
    [SerializeField] private GameObject cutscenePanel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image levelImage;
    [SerializeField] private Image themeAccentImage;
    [SerializeField] private TMP_Text levelTitleText;

    private Coroutine activeCutsceneCoroutine;

    public bool IsPlaying { get; private set; }

    public void PlayCutscene(Action onComplete = null)
    {
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning("CutsceneController: GameObject was inactive; activating before starting coroutine.");
            gameObject.SetActive(true);
        }

        if (activeCutsceneCoroutine != null)
        {
            StopCoroutine(activeCutsceneCoroutine);
        }

        activeCutsceneCoroutine = StartCoroutine(CutsceneRoutine(onComplete));
    }

    private IEnumerator CutsceneRoutine(Action onComplete)
    {
        IsPlaying = true;
        ApplyLevelVisuals();

        if (cutscenePanel != null)
        {
            cutscenePanel.SetActive(true);
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
        }

        if (audioManager != null)
        {
            audioManager.PlayCutsceneTransitionSFX();
        }

        yield return FadeCanvasGroup(0f, 1f, FadeInDuration);
        yield return new WaitForSeconds(HoldDuration);
        yield return FadeCanvasGroup(1f, 0f, FadeOutDuration);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        if (cutscenePanel != null)
        {
            cutscenePanel.SetActive(false);
        }

        IsPlaying = false;
        activeCutsceneCoroutine = null;

        if (roleRevealUI != null)
        {
            Role humanRole = gameManager != null && gameManager.HumanPlayer != null
                ? gameManager.HumanPlayer.Role
                : Role.Crewmate;
            roleRevealUI.ShowRoleReveal(humanRole, onComplete);
        }
        else if (onComplete != null)
        {
            onComplete.Invoke();
        }
        else if (gameManager != null)
        {
            gameManager.BeginGameplay();
        }
    }

    private void ApplyLevelVisuals()
    {
        LevelSettings activeSettings = levelSettings;
        if (activeSettings == null && gameManager != null)
        {
            activeSettings = gameManager.CurrentLevelSettings;
        }

        if (activeSettings == null)
        {
            return;
        }

        if (levelTitleText != null)
        {
            levelTitleText.text = activeSettings.LevelName;
            levelTitleText.color = activeSettings.ThemeColor;
        }

        if (themeAccentImage != null)
        {
            themeAccentImage.color = activeSettings.ThemeColor;
        }

        if (levelImage != null)
        {
            levelImage.sprite = activeSettings.CutsceneSprite;
            levelImage.enabled = activeSettings.CutsceneSprite != null;
        }
    }

    private IEnumerator FadeCanvasGroup(float startAlpha, float endAlpha, float duration)
    {
        if (canvasGroup == null || duration <= 0f)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = endAlpha;
            }
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        canvasGroup.alpha = endAlpha;
    }
}
