using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the human player's assigned role and instructions for 2 seconds before gameplay starts.
/// </summary>
public class RoleRevealUI : MonoBehaviour
{
    private static readonly Color CrewmateColor = new Color32(0x38, 0xFE, 0xDC, 255); // Cyan
    private static readonly Color DoctorColor = new Color32(0x11, 0x7F, 0x2D, 255);   // Green
    private static readonly Color ImpostorColor = new Color32(0xC5, 0x11, 0x11, 255); // Red

    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private AudioManager audioManager;

    [Header("Role Reveal UI")]
    [SerializeField] private GameObject roleRevealPanel;
    [SerializeField] private TMP_Text roleTitleText;
    [SerializeField] private TMP_Text roleInstructionsText;
    [SerializeField] private Image roleAccentImage;

    private Coroutine activeRevealCoroutine;

    public bool IsShowing { get; private set; }

    public void ShowRoleReveal()
    {
        Role humanRole = gameManager != null && gameManager.HumanPlayer != null
            ? gameManager.HumanPlayer.Role
            : Role.Crewmate;
        ShowRoleReveal(humanRole, null);
    }

    public void ShowRoleReveal(Role role, Action onComplete = null)
    {
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning("RoleRevealUI: GameObject was inactive; activating before starting coroutine.");
            gameObject.SetActive(true);
        }

        if (activeRevealCoroutine != null)
        {
            StopCoroutine(activeRevealCoroutine);
        }

        activeRevealCoroutine = StartCoroutine(RoleRevealRoutine(role, onComplete));
    }

    private IEnumerator RoleRevealRoutine(Role role, Action onComplete)
    {
        IsShowing = true;
        ApplyRoleContent(role);

        if (roleRevealPanel != null)
        {
            roleRevealPanel.SetActive(true);
        }

        if (audioManager != null)
        {
            audioManager.PlayRoleRevealSFX();
        }

        yield return new WaitForSeconds(GameConstants.RoleRevealDuration);

        if (roleRevealPanel != null)
        {
            roleRevealPanel.SetActive(false);
        }

        IsShowing = false;
        activeRevealCoroutine = null;

        if (onComplete != null)
        {
            onComplete.Invoke();
        }
        else if (gameManager != null)
        {
            gameManager.BeginGameplay();
        }
    }

    private void ApplyRoleContent(Role role)
    {
        Color roleColor = GetColorForRole(role);
        string title;
        string instructions;

        switch (role)
        {
            case Role.Doctor:
                title = "DOCTOR";
                instructions = "Complete all tasks and revive one killed Crewmate.";
                break;
            case Role.Impostor:
                title = "IMPOSTOR";
                instructions = "Eliminate the Crewmates without getting caught.";
                break;
            default:
                title = "CREWMATE";
                instructions = "Complete all tasks and vote out the Impostors.";
                break;
        }

        if (roleTitleText != null)
        {
            roleTitleText.text = title;
            roleTitleText.color = roleColor;
        }

        if (roleInstructionsText != null)
        {
            roleInstructionsText.text = instructions;
        }

        if (roleAccentImage != null)
        {
            roleAccentImage.color = roleColor;
        }
    }

    private static Color GetColorForRole(Role role)
    {
        switch (role)
        {
            case Role.Doctor:
                return DoctorColor;
            case Role.Impostor:
                return ImpostorColor;
            default:
                return CrewmateColor;
        }
    }
}
