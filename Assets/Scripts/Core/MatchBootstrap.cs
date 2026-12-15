using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bootstraps a level match: configures character collision layers, spawns characters,
/// assigns roles and tasks, wires runtime system references, and starts the intro cutscene.
/// </summary>
public class MatchBootstrap : MonoBehaviour
{
    [Header("Core Systems")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private LevelSettings levelSettings;
    [SerializeField] private CharacterSpawner characterSpawner;
    [SerializeField] private RoleAssigner roleAssigner;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private ReviveSystem reviveSystem;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private VotingManager votingManager;

    [Header("Scene & UI")]
    [SerializeField] private CutsceneController cutsceneController;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private EmergencyButton emergencyButton;
    [SerializeField] private TaskLocation[] taskLocations;
    [SerializeField] private Waypoint[] roomWaypoints;

    private const int CharactersLayer = 9;

    private void Awake()
    {
        // Characters collide with walls (Layer 8) but pass through each other (Layer 9).
        Physics2D.IgnoreLayerCollision(CharactersLayer, CharactersLayer, true);
    }

    private void Start()
    {
        if (gameManager == null || levelSettings == null || characterSpawner == null || roleAssigner == null || taskManager == null)
        {
            Debug.LogError("MatchBootstrap: Missing required core system references.");
            return;
        }

        if (taskLocations == null || taskLocations.Length == 0)
        {
            taskLocations = FindObjectsOfType<TaskLocation>();
        }

        if (roomWaypoints == null || roomWaypoints.Length == 0)
        {
            roomWaypoints = FindObjectsOfType<Waypoint>();
        }

        if (roomWaypoints != null && roomWaypoints.Length > 0)
        {
            List<Waypoint> destinationWaypoints = new List<Waypoint>();
            for (int i = 0; i < roomWaypoints.Length; i++)
            {
                Waypoint wp = roomWaypoints[i];
                if (wp != null && !wp.IsHallPoint && wp.OrderedPathFromHall != null && wp.OrderedPathFromHall.Length > 0)
                {
                    destinationWaypoints.Add(wp);
                }
            }
            roomWaypoints = destinationWaypoints.ToArray();
        }

        if (emergencyButton == null)
        {
            emergencyButton = FindObjectOfType<EmergencyButton>();
        }

        List<Character> roster = characterSpawner.SpawnCharacters(levelSettings);
        if (roster == null || roster.Count == 0)
        {
            Debug.LogError("MatchBootstrap: Failed to spawn characters.");
            return;
        }

        if (!roleAssigner.AssignRoles(roster, GameConfiguration.ImpostorCount))
        {
            Debug.LogError("MatchBootstrap: Failed to assign roles.");
            return;
        }

        taskManager.AssignTasks(roster, levelSettings.TasksPerCrewmate);

        for (int i = 0; i < roster.Count; i++)
        {
            Character character = roster[i];
            if (character == null)
            {
                continue;
            }

            if (character.IsHuman)
            {
                PlayerController player = character.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.InitializeSystems(gameManager, taskManager, killSystem, reviveSystem, meetingManager, emergencyButton, taskLocations, audioManager);
                }
            }
            else
            {
                BotMovement botMove = character.GetComponent<BotMovement>();
                if (botMove != null)
                {
                    botMove.SetGameManager(gameManager);
                }

                BotController bot = character.GetComponent<BotController>();
                if (bot != null)
                {
                    bot.InitializeSystems(gameManager, taskManager, killSystem, reviveSystem, meetingManager, votingManager, roomWaypoints, taskLocations);
                }
            }
        }

        gameManager.InitializeMatch(roster);
        taskManager.SyncProgressAfterRosterChange();

        if (audioManager != null)
        {
            audioManager.PlayGameplayMusic();
        }

        if (cutsceneController != null)
        {
            cutsceneController.PlayCutscene();
        }
        else
        {
            gameManager.BeginGameplay();
        }
    }
}
