using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the in-game HUD (health, score, task progress, role, task list, ability buttons, and spectator UI).
/// Presentation only: reads state from managers and forwards button requests.
/// </summary>
public class GameplayUI : MonoBehaviour
{
    private static readonly Color CrewmateColor = new Color32(0x38, 0xFE, 0xDC, 255);
    private static readonly Color DoctorColor = new Color32(0x11, 0x7F, 0x2D, 255);
    private static readonly Color ImpostorColor = new Color32(0xC5, 0x11, 0x11, 255);

    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private WinConditionManager winConditionManager;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private ReviveSystem reviveSystem;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private EmergencyButton emergencyButton;
    [SerializeField] private AudioManager audioManager;

    [Header("Task Locations")]
    [SerializeField] private List<TaskLocation> taskLocations = new List<TaskLocation>();
    [SerializeField] private LayerMask wallsLayer;

    [Header("HUD Root & Status")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text roleText;
    [SerializeField] private TMP_Text taskProgressText;
    [SerializeField] private Slider taskProgressSlider;
    [SerializeField] private TMP_Text taskListHeaderText;
    [SerializeField] private TMP_Text taskListText;

    [Header("Ability Buttons")]
    [SerializeField] private Button killButton;
    [SerializeField] private TMP_Text killButtonText;
    [SerializeField] private Button reviveButton;
    [SerializeField] private TMP_Text reviveButtonText;
    [SerializeField] private Button reportButton;
    [SerializeField] private TMP_Text reportButtonText;
    [SerializeField] private Button useButton;
    [SerializeField] private TMP_Text useButtonText;
    [SerializeField] private Button pauseButton;

    [Header("Spectator UI")]
    [SerializeField] private GameObject spectatorPanel;
    [SerializeField] private TMP_Text spectatorTitleText;
    [SerializeField] private TMP_Text spectatorReviveInfoText;

    private readonly StringBuilder taskListBuilder = new StringBuilder(256);

    private void Start()
    {
        BindButtons();

        if (taskLocations.Count == 0)
        {
            TaskLocation[] foundLocations = FindObjectsOfType<TaskLocation>();
            taskLocations.AddRange(foundLocations);
        }
    }

    private void Update()
    {
        if (gameManager == null || !gameManager.IsMatchInitialized)
        {
            SetObjectActive(hudRoot, false);
            SetObjectActive(spectatorPanel, false);
            return;
        }

        bool isPlaying = gameManager.State == GameState.Playing;
        SetObjectActive(hudRoot, isPlaying);

        if (!isPlaying)
        {
            SetObjectActive(spectatorPanel, false);
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null)
        {
            return;
        }

        UpdateStatusHUD(human);
        UpdateTaskList(human);
        UpdateAbilityButtons(human);
        UpdateSpectatorPanel(human);
    }

    public void OnKillButtonClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || killSystem == null)
        {
            return;
        }

        killSystem.TryKill(human);
    }

    public void OnReviveButtonClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || reviveSystem == null)
        {
            return;
        }

        reviveSystem.TryStartRevive(human);
    }

    public void OnReportButtonClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null || meetingManager == null)
        {
            return;
        }

        List<GameObject> activeBodyObjects = BuildActiveBodyObjectList();
        meetingManager.TryReport(human, activeBodyObjects);
    }

    public void OnUseButtonClicked()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return;
        }

        if (taskManager != null && taskManager.HasOpenTaskPanel)
        {
            return;
        }

        Character human = gameManager.HumanPlayer;
        if (human == null)
        {
            return;
        }

        Vector3 humanPos = human.transform.position;
        TaskLocation nearestTask = FindNearestValidTaskLocation(human);
        float taskDist = nearestTask != null ? Vector2.Distance(humanPos, nearestTask.Position) : float.MaxValue;
        float emergencyDist = CanUseEmergencyButton(human) ? Vector2.Distance(humanPos, emergencyButton.Position) : float.MaxValue;

        if (emergencyDist < taskDist && meetingManager != null && meetingManager.TryEmergencyMeeting(human))
        {
            return;
        }

        if (nearestTask != null && taskManager != null && taskManager.TryOpenTask(human, nearestTask) && audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }
    }

    public void OnPauseButtonClicked()
    {
        if (audioManager != null)
        {
            audioManager.PlayButtonClickSFX();
        }

        if (gameManager != null)
        {
            gameManager.SetPaused(!gameManager.IsPaused);
        }
    }

    private void BindButtons()
    {
        if (killButton != null)
        {
            killButton.onClick.AddListener(OnKillButtonClicked);
        }

        if (reviveButton != null)
        {
            reviveButton.onClick.AddListener(OnReviveButtonClicked);
        }

        if (reportButton != null)
        {
            reportButton.onClick.AddListener(OnReportButtonClicked);
        }

        if (useButton != null)
        {
            useButton.onClick.AddListener(OnUseButtonClicked);
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.AddListener(OnPauseButtonClicked);
        }
    }

    private void UpdateStatusHUD(Character human)
    {
        if (healthText != null)
        {
            healthText.text = $"Health: {human.Health}%";
        }

        if (scoreText != null)
        {
            int score = gameManager.ScoreManager != null ? gameManager.ScoreManager.Score : 0;
            scoreText.text = $"Score: {score}";
        }

        if (roleText != null)
        {
            roleText.text = $"Role: {human.Role}";
            roleText.color = GetRoleColor(human.Role);
        }

        float progressPercent = winConditionManager != null
            ? winConditionManager.CalculateTaskProgressPercent(gameManager.CompletedTasks, gameManager.RequiredTasks)
            : 0f;

        if (taskProgressText != null)
        {
            taskProgressText.text = $"Team Tasks: {Mathf.RoundToInt(progressPercent)}%";
        }

        if (taskProgressSlider != null)
        {
            taskProgressSlider.value = progressPercent / 100f;
        }
    }

    private void UpdateTaskList(Character human)
    {
        if (taskListHeaderText != null)
        {
            taskListHeaderText.text = human.Role == Role.Impostor ? "Fake Tasks" : "Tasks";
        }

        if (taskListText == null || taskManager == null)
        {
            return;
        }

        List<TaskAssignment> assignments = taskManager.GetTasksForCharacter(human.Id);
        taskListBuilder.Clear();

        for (int i = 0; i < assignments.Count; i++)
        {
            TaskAssignment task = assignments[i];
            string label = FormatTaskName(task);

            if (human.Role == Role.Impostor)
            {
                taskListBuilder.Append("- ").Append(label).Append(" (Fake)");
            }
            else if (task.isCompleted)
            {
                taskListBuilder.Append("[Done] ").Append(label);
            }
            else
            {
                taskListBuilder.Append("- ").Append(label);
            }

            if (i < assignments.Count - 1)
            {
                taskListBuilder.Append('\n');
            }
        }

        taskListText.text = taskListBuilder.ToString();
    }

    private void UpdateAbilityButtons(Character human)
    {
        bool isAlive = human.IsAlive;
        bool isPaused = gameManager.IsPaused;

        // Kill button (Impostor only)
        if (killButton != null)
        {
            bool showKill = isAlive && human.Role == Role.Impostor;
            killButton.gameObject.SetActive(showKill);

            if (showKill)
            {
                bool hasTarget = !isPaused && killSystem != null && killSystem.FindNearestEligibleTarget(human) != null;
                killButton.interactable = hasTarget;

                if (killButtonText != null)
                {
                    killButtonText.text = human.KillCooldownRemaining > 0f
                        ? $"Kill [K] ({Mathf.CeilToInt(human.KillCooldownRemaining)}s)"
                        : "Kill [K]";
                }
            }
        }

        // Revive button (Doctor only)
        if (reviveButton != null)
        {
            bool showRevive = isAlive && human.Role == Role.Doctor;
            reviveButton.gameObject.SetActive(showRevive);

            if (showRevive)
            {
                bool isReviving = reviveSystem != null && reviveSystem.IsReviving;
                bool canRevive = !isPaused && !human.HasRevived && !isReviving
                    && reviveSystem != null && reviveSystem.FindNearestRevivableBody(human) != null;

                reviveButton.interactable = canRevive;

                if (reviveButtonText != null)
                {
                    if (human.HasRevived)
                    {
                        reviveButtonText.text = "Revive [F] (Used)";
                    }
                    else if (isReviving)
                    {
                        int pct = Mathf.RoundToInt(reviveSystem.ReviveProgress * 100f);
                        reviveButtonText.text = $"Reviving... {pct}%";
                    }
                    else
                    {
                        reviveButtonText.text = "Revive [F]";
                    }
                }
            }
        }

        // Report button
        if (reportButton != null)
        {
            reportButton.gameObject.SetActive(isAlive);
            if (isAlive)
            {
                bool canReport = !isPaused && HasReportableBodyInRange(human);
                reportButton.interactable = canReport;

                if (reportButtonText != null)
                {
                    reportButtonText.text = "Report [R]";
                }
            }
        }

        // Use button (Task or Emergency Button)
        if (useButton != null)
        {
            useButton.gameObject.SetActive(isAlive);
            if (isAlive)
            {
                bool canUseTask = !isPaused && FindNearestValidTaskLocation(human) != null;
                bool canUseEmergency = !isPaused && CanUseEmergencyButton(human);
                useButton.interactable = canUseTask || canUseEmergency;

                if (useButtonText != null)
                {
                    useButtonText.text = "Use [E]";
                }
            }
        }
    }

    private void UpdateSpectatorPanel(Character human)
    {
        bool showSpectator = !human.IsAlive;
        SetObjectActive(spectatorPanel, showSpectator);

        if (!showSpectator)
        {
            return;
        }

        if (spectatorTitleText != null)
        {
            spectatorTitleText.text = "YOU ARE DEAD";
        }

        if (spectatorReviveInfoText != null)
        {
            bool canBeRevived = human.Status == CharacterStatus.Killed
                && HasDoctorWithAvailableRevive()
                && HasRevivableBodyFor(human.Id);
            spectatorReviveInfoText.gameObject.SetActive(canBeRevived);
            if (canBeRevived)
            {
                spectatorReviveInfoText.text = "You can still be revived by the Doctor.";
            }
        }
    }

    private bool HasRevivableBodyFor(int characterId)
    {
        if (killSystem == null || killSystem.ActiveBodies == null)
        {
            return false;
        }

        IReadOnlyList<DeadBody> bodies = killSystem.ActiveBodies;
        for (int i = 0; i < bodies.Count; i++)
        {
            DeadBody body = bodies[i];
            if (body != null && body.VictimId == characterId && body.IsRevivable)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasDoctorWithAvailableRevive()
    {
        if (gameManager == null || gameManager.Characters == null)
        {
            return false;
        }

        List<Character> characters = gameManager.Characters;
        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.IsAlive && character.Role == Role.Doctor && !character.HasRevived)
            {
                return true;
            }
        }

        return false;
    }

    private TaskLocation FindNearestValidTaskLocation(Character human)
    {
        if (taskManager == null || human == null)
        {
            return null;
        }

        TaskLocation nearest = null;
        float nearestDistance = float.MaxValue;
        Vector3 humanPos = human.transform.position;

        for (int i = 0; i < taskLocations.Count; i++)
        {
            TaskLocation location = taskLocations[i];
            if (location == null || !taskManager.CanOpenTask(human, location))
            {
                continue;
            }

            float distance = Vector2.Distance(humanPos, location.Position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = location;
            }
        }

        return nearest;
    }

    private bool CanUseEmergencyButton(Character human)
    {
        if (human == null || !human.IsAlive || human.EmergencyUsed || emergencyButton == null)
        {
            return false;
        }

        return emergencyButton.IsInRange(human.transform.position);
    }

    private bool HasReportableBodyInRange(Character human)
    {
        if (human == null || !human.IsAlive || killSystem == null || killSystem.ActiveBodies == null)
        {
            return false;
        }

        Vector2 humanPos = human.transform.position;
        IReadOnlyList<DeadBody> bodies = killSystem.ActiveBodies;

        for (int i = 0; i < bodies.Count; i++)
        {
            DeadBody body = bodies[i];
            if (body == null || !body.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector2 bodyPos = body.transform.position;
            if (Vector2.Distance(humanPos, bodyPos) > GameConstants.ActionRange)
            {
                continue;
            }

            RaycastHit2D wallHit = Physics2D.Linecast(humanPos, bodyPos, wallsLayer);
            if (wallHit.collider == null)
            {
                return true;
            }
        }

        return false;
    }

    private List<GameObject> BuildActiveBodyObjectList()
    {
        List<GameObject> result = new List<GameObject>();
        if (killSystem == null || killSystem.ActiveBodies == null)
        {
            return result;
        }

        IReadOnlyList<DeadBody> bodies = killSystem.ActiveBodies;
        for (int i = 0; i < bodies.Count; i++)
        {
            if (bodies[i] != null)
            {
                result.Add(bodies[i].gameObject);
            }
        }

        return result;
    }

    private static string FormatTaskName(TaskAssignment task)
    {
        switch (task.taskType)
        {
            case TaskType.Wiring:
                return "Fix Wiring";
            case TaskType.SwipeCard:
                return "Swipe Card";
            case TaskType.Download:
                return "Download Data";
            case TaskType.Towels:
                return $"Collect Towels ({task.GetCollectedTowelCount()}/4)";
            default:
                return task.taskType.ToString();
        }
    }

    private static Color GetRoleColor(Role role)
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

    private static void SetObjectActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
        {
            target.SetActive(active);
        }
    }
}
