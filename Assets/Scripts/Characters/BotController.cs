using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls bot decision-making using a simple BotState switch and shared gameplay systems.
/// </summary>
public class BotController : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Character character;
    [SerializeField] private BotMovement botMovement;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private ReviveSystem reviveSystem;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private VotingManager votingManager;

    [Header("Navigation Waypoints")]
    [SerializeField] private Waypoint[] roomWaypoints;
    [SerializeField] private Waypoint[] taskWaypoints;
    [SerializeField] private TaskLocation[] taskLocations;

    private readonly List<GameObject> bodyObjectsBuffer = new List<GameObject>();
    private readonly List<Character> livingVoteCandidates = new List<Character>();

    private BotState currentState = BotState.Idle;
    private float idleTimer;
    private float taskTimer;
    private float voteTimer = -1f;
    private bool hasVotedThisMeeting;

    private bool hasTargetTask;
    private TaskType targetTaskType;
    private Waypoint currentRoomWaypoint;
    private Waypoint pendingDestinationWaypoint;
    private bool isReturningToHall;

    public BotState CurrentState => currentState;

    public void InitializeSystems(
        GameManager gm,
        TaskManager tasks,
        KillSystem kill,
        ReviveSystem revive,
        MeetingManager meeting,
        VotingManager voting,
        Waypoint[] waypoints,
        TaskLocation[] locations = null)
    {
        gameManager = gm;
        taskManager = tasks;
        killSystem = kill;
        reviveSystem = revive;
        meetingManager = meeting;
        votingManager = voting;
        roomWaypoints = waypoints;
        taskWaypoints = waypoints;
        taskLocations = locations;
    }

    private void Awake()
    {
        if (character == null)
        {
            character = GetComponent<Character>();
        }

        if (botMovement == null)
        {
            botMovement = GetComponent<BotMovement>();
        }

        idleTimer = UnityEngine.Random.Range(1f, 3f);
    }

    private void Update()
    {
        if (character == null || !character.IsAlive)
        {
            currentState = BotState.Dead;
            ResetNavigationState();
            botMovement?.StopMovement();
            return;
        }

        // If bot was just revived inside a room, detect the enclosing room waypoint so it exits via ReturnToHall.
        if (currentState == BotState.Dead)
        {
            currentState = BotState.Idle;
            idleTimer = UnityEngine.Random.Range(0.5f, 1.5f);
            currentRoomWaypoint = FindNearestRoomWaypoint(transform.position, 4.5f);
        }

        if (gameManager == null)
        {
            return;
        }

        if (gameManager.State == GameState.Voting)
        {
            HandleVotingState();
            return;
        }

        if (gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            botMovement?.StopMovement();

            if (gameManager.State != GameState.Playing)
            {
                hasVotedThisMeeting = false;
                voteTimer = -1f;
                ResetNavigationState();

                if (currentState == BotState.Voting || currentState == BotState.Reviving)
                {
                    currentState = BotState.Idle;
                }
            }

            return;
        }

        hasVotedThisMeeting = false;
        voteTimer = -1f;

        if (currentState == BotState.Dead || currentState == BotState.Voting)
        {
            ResetNavigationState();
            EnterIdleState();
        }

        if (HandleRoleActions())
        {
            return;
        }

        switch (currentState)
        {
            case BotState.Idle:
                idleTimer -= Time.deltaTime;
                if (idleTimer <= 0f)
                {
                    StartNextDestination();
                }
                break;

            case BotState.Moving:
                HandleMovingState();
                break;

            case BotState.PerformingTask:
                taskTimer -= Time.deltaTime;
                if (taskTimer <= 0f)
                {
                    if (character.Team == Team.Crewmates && hasTargetTask)
                    {
                        taskManager?.CompleteTask(character, targetTaskType);
                    }

                    hasTargetTask = false;
                    EnterIdleState();
                }
                break;

            case BotState.Reviving:
                botMovement?.StopMovement();
                if (reviveSystem == null || !reviveSystem.IsReviving)
                {
                    EnterIdleState();
                }
                break;

            case BotState.Voting:
            case BotState.Dead:
            default:
                break;
        }
    }

    private void HandleVotingState()
    {
        currentState = BotState.Voting;
        botMovement?.StopMovement();
        ResetNavigationState();

        if (gameManager.IsPaused || votingManager == null)
        {
            return;
        }

        if (hasVotedThisMeeting || votingManager.HasVoted(character.Id))
        {
            hasVotedThisMeeting = true;
            return;
        }

        if (voteTimer < 0f)
        {
            voteTimer = UnityEngine.Random.Range(1f, 4f);
        }

        voteTimer -= Time.deltaTime;
        if (voteTimer <= 0f)
        {
            int chosenTargetId = ChooseRandomVoteTargetId();
            votingManager.TryVote(character.Id, chosenTargetId, gameManager.Characters);
            hasVotedThisMeeting = true;
            voteTimer = -1f;
        }
    }

    private int ChooseRandomVoteTargetId()
    {
        livingVoteCandidates.Clear();
        List<Character> roster = gameManager.Characters;

        if (roster != null)
        {
            for (int i = 0; i < roster.Count; i++)
            {
                Character candidate = roster[i];
                if (candidate != null && candidate.IsAlive && candidate.Id != character.Id)
                {
                    livingVoteCandidates.Add(candidate);
                }
            }
        }

        // Last index represents SkipVoteId so bots can randomly choose either a living player or Skip.
        int choiceIndex = UnityEngine.Random.Range(0, livingVoteCandidates.Count + 1);
        if (choiceIndex >= livingVoteCandidates.Count)
        {
            return GameConstants.SkipVoteId;
        }

        return livingVoteCandidates[choiceIndex].Id;
    }

    private bool HandleRoleActions()
    {
        if (character.Role == Role.Impostor)
        {
            bool didKill = killSystem != null && killSystem.TryKill(character);
            if (!didKill && TryReportNearestBody())
            {
                return true;
            }

            return false;
        }

        if (character.Role == Role.Doctor)
        {
            if (reviveSystem != null && reviveSystem.IsReviving)
            {
                currentState = BotState.Reviving;
                botMovement?.StopMovement();
                return false;
            }

            if (reviveSystem != null && reviveSystem.TryStartRevive(character))
            {
                currentState = BotState.Reviving;
                botMovement?.StopMovement();
                return true;
            }

            if (currentState != BotState.Reviving && TryReportNearestBody())
            {
                return true;
            }

            return false;
        }

        return TryReportNearestBody();
    }

    private bool TryReportNearestBody()
    {
        if (meetingManager == null)
        {
            return false;
        }

        if (meetingManager.TryReport(character))
        {
            return true;
        }

        if (killSystem == null || killSystem.ActiveBodies == null || killSystem.ActiveBodies.Count == 0)
        {
            return false;
        }

        bodyObjectsBuffer.Clear();
        for (int i = 0; i < killSystem.ActiveBodies.Count; i++)
        {
            DeadBody body = killSystem.ActiveBodies[i];
            if (body != null)
            {
                bodyObjectsBuffer.Add(body.gameObject);
            }
        }

        return bodyObjectsBuffer.Count > 0 && meetingManager.TryReport(character, bodyObjectsBuffer);
    }

    private void StartNextDestination()
    {
        if (botMovement == null)
        {
            EnterIdleState();
            return;
        }

        Waypoint targetWaypoint = ChooseNextDestination();
        if (targetWaypoint == null)
        {
            EnterIdleState();
            return;
        }

        if (currentRoomWaypoint != null && !currentRoomWaypoint.IsHallPoint && currentRoomWaypoint != targetWaypoint)
        {
            isReturningToHall = true;
            pendingDestinationWaypoint = targetWaypoint;
            botMovement.ReturnToHall(currentRoomWaypoint);
            currentState = BotState.Moving;
            return;
        }

        MoveDirectlyToWaypoint(targetWaypoint);
    }

    private void MoveDirectlyToWaypoint(Waypoint targetWaypoint)
    {
        if (targetWaypoint == null || botMovement == null)
        {
            EnterIdleState();
            return;
        }

        currentRoomWaypoint = targetWaypoint.IsHallPoint ? null : targetWaypoint;
        botMovement.MoveToRoomFromHall(targetWaypoint);
        currentState = BotState.Moving;
    }

    private void HandleMovingState()
    {
        if (botMovement == null)
        {
            EnterIdleState();
            return;
        }

        if (botMovement.HasReachedDestination)
        {
            if (isReturningToHall)
            {
                isReturningToHall = false;
                currentRoomWaypoint = null;

                if (pendingDestinationWaypoint != null)
                {
                    Waypoint nextDestination = pendingDestinationWaypoint;
                    pendingDestinationWaypoint = null;
                    MoveDirectlyToWaypoint(nextDestination);
                    return;
                }

                EnterIdleState();
                return;
            }

            botMovement.StopMovement();
            taskTimer = UnityEngine.Random.Range(5f, 10f);
            currentState = BotState.PerformingTask;
            return;
        }

        if (!botMovement.IsMoving)
        {
            EnterIdleState();
        }
    }

    private Waypoint ChooseNextDestination()
    {
        hasTargetTask = false;

        if (character.Team == Team.Crewmates && taskManager != null)
        {
            List<TaskAssignment> assignments = taskManager.GetTasksForCharacter(character.Id);
            List<TaskAssignment> incompleteTasks = new List<TaskAssignment>();

            for (int i = 0; i < assignments.Count; i++)
            {
                if (assignments[i] != null && !assignments[i].isCompleted)
                {
                    incompleteTasks.Add(assignments[i]);
                }
            }

            if (incompleteTasks.Count > 0)
            {
                TaskAssignment chosenTask = incompleteTasks[UnityEngine.Random.Range(0, incompleteTasks.Count)];
                hasTargetTask = true;
                targetTaskType = chosenTask.taskType;

                Waypoint matchedWaypoint = FindWaypointForTask(targetTaskType);
                if (matchedWaypoint != null)
                {
                    return matchedWaypoint;
                }

                hasTargetTask = false;
            }
        }

        Waypoint randomRoom = PickRandomWaypoint(roomWaypoints);
        if (randomRoom != null)
        {
            return randomRoom;
        }

        return PickRandomWaypoint(taskWaypoints);
    }

    private Waypoint FindWaypointForTask(TaskType taskType)
    {
        // Match by closest room Waypoint to the actual TaskLocation of this TaskType.
        if (taskLocations != null && roomWaypoints != null)
        {
            for (int i = 0; i < taskLocations.Length; i++)
            {
                TaskLocation loc = taskLocations[i];
                if (loc != null && loc.TaskType == taskType)
                {
                    Waypoint nearest = FindNearestRoomWaypoint(loc.Position, float.MaxValue);
                    if (nearest != null)
                    {
                        return nearest;
                    }
                }
            }
        }

        string taskName = taskType.ToString();
        Waypoint match = FindMatchingWaypoint(taskWaypoints, taskName);
        if (match != null)
        {
            return match;
        }

        return FindMatchingWaypoint(roomWaypoints, taskName);
    }

    private Waypoint FindNearestRoomWaypoint(Vector3 position, float maxDistance)
    {
        if (roomWaypoints == null)
        {
            return null;
        }

        Waypoint nearest = null;
        float bestDist = maxDistance;
        for (int i = 0; i < roomWaypoints.Length; i++)
        {
            Waypoint wp = roomWaypoints[i];
            if (wp == null || wp.IsHallPoint)
            {
                continue;
            }

            float d = Vector2.Distance(position, wp.Position);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = wp;
            }
        }

        return nearest;
    }

    private static Waypoint FindMatchingWaypoint(Waypoint[] waypoints, string taskName)
    {
        if (waypoints == null || string.IsNullOrEmpty(taskName))
        {
            return null;
        }

        for (int i = 0; i < waypoints.Length; i++)
        {
            Waypoint waypoint = waypoints[i];
            if (waypoint == null)
            {
                continue;
            }

            if ((!string.IsNullOrEmpty(waypoint.RoomName)
                 && waypoint.RoomName.IndexOf(taskName, StringComparison.OrdinalIgnoreCase) >= 0)
                || waypoint.name.IndexOf(taskName, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return waypoint;
            }
        }

        return null;
    }

    private static Waypoint PickRandomWaypoint(Waypoint[] waypoints)
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            return null;
        }

        List<Waypoint> validWaypoints = new List<Waypoint>();
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] != null)
            {
                validWaypoints.Add(waypoints[i]);
            }
        }

        if (validWaypoints.Count == 0)
        {
            return null;
        }

        return validWaypoints[UnityEngine.Random.Range(0, validWaypoints.Count)];
    }

    private void EnterIdleState()
    {
        currentState = BotState.Idle;
        idleTimer = UnityEngine.Random.Range(1f, 3f);
    }

    private void ResetNavigationState()
    {
        currentRoomWaypoint = null;
        pendingDestinationWaypoint = null;
        isReturningToHall = false;
    }
}
