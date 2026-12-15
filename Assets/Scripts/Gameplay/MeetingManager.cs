using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages body reports, emergency meetings, voting/result timers, body cleanup, and post-meeting respawn.
/// </summary>
public class MeetingManager : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private VotingManager votingManager;
    [SerializeField] private EmergencyButton emergencyButton;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private AudioManager audioManager;

    [Header("Report Validation")]
    [SerializeField] private LayerMask wallsLayer;
    [SerializeField] private float reportRange = GameConstants.ActionRange;

    private readonly List<GameObject> trackedBodies = new List<GameObject>();
    private Character pendingEjectedCharacter;

    public bool IsMeetingActive { get; private set; }
    public float VotingTimeRemaining { get; private set; }
    public float ResultTimeRemaining { get; private set; }
    public int LastEjectedCharacterId { get; private set; } = GameConstants.SkipVoteId;
    public bool LastVoteWasTie { get; private set; }
    public bool LastVoteWasSkipped { get; private set; }

    public void RegisterDeadBody(GameObject body)
    {
        if (body != null && !trackedBodies.Contains(body))
        {
            trackedBodies.Add(body);
        }
    }

    public void ClearAllBodies()
    {
        for (int i = 0; i < trackedBodies.Count; i++)
        {
            if (trackedBodies[i] != null)
            {
                Destroy(trackedBodies[i]);
            }
        }

        trackedBodies.Clear();

        if (killSystem != null)
        {
            killSystem.ClearAllBodies();
        }
    }

    public bool TryReport(Character reporter, List<GameObject> bodyObjects = null)
    {
        if (!CanStartMeeting(reporter))
        {
            return false;
        }

        List<GameObject> candidates = bodyObjects ?? trackedBodies;
        Vector3 reporterPosition = reporter.transform.position;

        for (int i = 0; i < candidates.Count; i++)
        {
            GameObject body = candidates[i];
            if (body == null || !body.activeInHierarchy)
            {
                continue;
            }

            Vector3 bodyPosition = body.transform.position;
            if (Vector2.Distance(reporterPosition, bodyPosition) > reportRange)
            {
                continue;
            }

            RaycastHit2D wallHit = Physics2D.Linecast(reporterPosition, bodyPosition, wallsLayer);
            if (wallHit.collider != null)
            {
                continue;
            }

            if (audioManager != null)
            {
                audioManager.PlayReportSFX();
            }
            StartMeeting();
            return true;
        }

        return false;
    }

    public bool TryEmergencyMeeting(Character caller)
    {
        if (!CanStartMeeting(caller) || caller.EmergencyUsed)
        {
            return false;
        }

        if (emergencyButton == null || !emergencyButton.IsInRange(caller.transform.position))
        {
            return false;
        }

        caller.MarkEmergencyUsed();
        if (audioManager != null)
        {
            audioManager.PlayMeetingAlarmSFX();
        }
        StartMeeting();
        return true;
    }

    private void Update()
    {
        if (gameManager == null || !IsMeetingActive)
        {
            return;
        }

        if (gameManager.IsMatchEnded || gameManager.State == GameState.GameOver)
        {
            IsMeetingActive = false;
            return;
        }

        if (gameManager.IsPaused)
        {
            return;
        }

        if (gameManager.State == GameState.Voting)
        {
            VotingTimeRemaining = Mathf.Max(0f, VotingTimeRemaining - Time.deltaTime);

            bool allVoted = votingManager != null && votingManager.HaveAllLivingVoted();
            if (VotingTimeRemaining <= 0f || allVoted)
            {
                FinishVotingPhase();
            }
        }
        else if (gameManager.State == GameState.MeetingResult)
        {
            ResultTimeRemaining = Mathf.Max(0f, ResultTimeRemaining - Time.deltaTime);
            if (ResultTimeRemaining <= 0f)
            {
                FinishMeetingResultPhase();
            }
        }
    }

    private bool CanStartMeeting(Character actor)
    {
        if (gameManager == null || votingManager == null)
        {
            return false;
        }

        if (gameManager.State != GameState.Playing || gameManager.IsPaused || IsMeetingActive)
        {
            return false;
        }

        return actor != null && actor.IsAlive;
    }

    private void StartMeeting()
    {
        LastEjectedCharacterId = GameConstants.SkipVoteId;
        LastVoteWasTie = false;
        LastVoteWasSkipped = false;

        if (taskManager != null)
        {
            taskManager.CloseActiveTaskPanel();
        }

        gameManager.EnterVotingState();
        votingManager.StartVoting(gameManager.Characters);
        VotingTimeRemaining = GameConstants.VotingDuration;
        ResultTimeRemaining = 0f;
        IsMeetingActive = true;
    }

    private void FinishVotingPhase()
    {
        int ejectedId = GameConstants.SkipVoteId;
        bool wasTie = false;
        bool wasSkipped = false;

        if (votingManager != null)
        {
            votingManager.TallyVotes(out ejectedId, out wasTie, out wasSkipped);
        }

        LastEjectedCharacterId = ejectedId;
        LastVoteWasTie = wasTie;
        LastVoteWasSkipped = wasSkipped;

        gameManager.EnterMeetingResultState();
        ResultTimeRemaining = GameConstants.MeetingResultDuration;

        Character ejectedCharacter = ejectedId != GameConstants.SkipVoteId
            ? gameManager.GetCharacterById(ejectedId)
            : null;

        if (ejectedCharacter != null && ejectedCharacter.IsAlive)
        {
            ejectedCharacter.MarkEjected();
        }

        ClearAllBodies();
        pendingEjectedCharacter = ejectedCharacter;

        int completed = gameManager.CompletedTasks;
        int required = gameManager.RequiredTasks;
        if (taskManager != null)
        {
            taskManager.CalculateProgress(gameManager.Characters, out completed, out required);
        }

        // Sync task progress immediately while keeping State = MeetingResult for the full 3 seconds.
        gameManager.UpdateTaskProgress(completed, required);
    }

    private void FinishMeetingResultPhase()
    {
        int completed = gameManager.CompletedTasks;
        int required = gameManager.RequiredTasks;
        if (taskManager != null)
        {
            taskManager.CalculateProgress(gameManager.Characters, out completed, out required);
        }

        Character ejected = pendingEjectedCharacter;
        pendingEjectedCharacter = null;

        gameManager.OnCharacterEjected(ejected, completed, required);

        if (!gameManager.IsMatchEnded)
        {
            ReturnLivingCharactersToSpawnPoints();
            gameManager.ResumePlayingAfterMeeting();
            if (audioManager != null)
            {
                audioManager.PlayGameplayMusic();
            }
        }

        IsMeetingActive = false;
    }

    private void ReturnLivingCharactersToSpawnPoints()
    {
        LevelSettings levelSettings = gameManager.CurrentLevelSettings;
        if (levelSettings == null)
        {
            return;
        }

        Transform[] spawnPoints = levelSettings.SpawnPoints;
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            return;
        }

        List<Character> characters = gameManager.Characters;
        if (characters == null)
        {
            return;
        }

        int spawnIndex = 0;
        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character == null || !character.IsAlive)
            {
                continue;
            }

            Transform spawnPoint = spawnPoints[spawnIndex % spawnPoints.Length];
            if (spawnPoint != null)
            {
                character.transform.position = spawnPoint.position;
            }

            spawnIndex++;
        }
    }
}
