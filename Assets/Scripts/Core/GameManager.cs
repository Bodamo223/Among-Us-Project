using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orchestrates match lifecycle, state transitions, pause, action callbacks, and match end.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private LevelSettings levelSettings;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private WinConditionManager winConditionManager;

    private readonly List<Character> characters = new List<Character>();

    public GameState State { get; private set; } = GameState.Intro;
    public bool IsPaused { get; private set; }
    public bool IsMatchInitialized { get; private set; }
    public bool IsMatchEnded { get; private set; }
    public bool HasWinner { get; private set; }
    public Team Winner { get; private set; }
    public List<Character> Characters => characters;
    public Character HumanPlayer { get; private set; }
    public int CompletedTasks { get; private set; }
    public int RequiredTasks { get; private set; }

    public LevelSettings CurrentLevelSettings => levelSettings;
    public ScoreManager ScoreManager => scoreManager;

    public void InitializeMatch(List<Character> roster)
    {
        IsMatchInitialized = false;
        IsMatchEnded = false;
        HasWinner = false;
        IsPaused = false;
        HumanPlayer = null;
        CompletedTasks = 0;
        RequiredTasks = 0;
        characters.Clear();
        Time.timeScale = 1f;

        if (levelSettings == null || !levelSettings.ValidateSettings())
        {
            Debug.LogError("GameManager: Cannot initialize match because LevelSettings is missing or invalid.", this);
            return;
        }

        if (scoreManager == null)
        {
            Debug.LogError("GameManager: ScoreManager reference is missing.", this);
            return;
        }

        if (winConditionManager == null)
        {
            Debug.LogError("GameManager: WinConditionManager reference is missing.", this);
            return;
        }

        if (!GameConfiguration.IsValidConfiguration(GameConfiguration.TotalPlayers, GameConfiguration.ImpostorCount))
        {
            Debug.LogError("GameManager: GameConfiguration has an invalid player/impostor count.", this);
            return;
        }

        if (roster == null || roster.Count == 0)
        {
            Debug.LogError("GameManager: Cannot initialize match with an empty character roster.", this);
            return;
        }

        scoreManager.ResetScore();

        for (int i = 0; i < roster.Count; i++)
        {
            Character character = roster[i];
            if (character == null)
            {
                continue;
            }

            characters.Add(character);
            if (character.IsHuman && HumanPlayer == null)
            {
                HumanPlayer = character;
            }
        }

        if (characters.Count == 0)
        {
            Debug.LogError("GameManager: Roster contained no valid Character components.", this);
            return;
        }

        State = GameState.Intro;
        IsMatchInitialized = true;
    }

    public void BeginGameplay()
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Intro)
        {
            return;
        }

        State = GameState.Playing;

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.Role == Role.Impostor)
            {
                character.SetKillCooldown(levelSettings.KillCooldown);
            }
        }
    }

    public void SetPaused(bool paused)
    {
        if (!IsMatchInitialized || IsMatchEnded)
        {
            return;
        }

        bool canPause = State == GameState.Playing || State == GameState.Voting || State == GameState.MeetingResult;
        if (!canPause)
        {
            return;
        }

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    public void EnterVotingState()
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Playing)
        {
            return;
        }

        State = GameState.Voting;
    }

    public void EnterMeetingResultState()
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Voting)
        {
            return;
        }

        State = GameState.MeetingResult;
    }

    public void ResumePlayingAfterMeeting()
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.MeetingResult)
        {
            return;
        }

        State = GameState.Playing;
    }

    public void OnCharacterKilled(Character killer, Character victim, int completedTasks, int requiredTasks)
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Playing)
        {
            return;
        }

        if (killer == null || victim == null)
        {
            return;
        }

        CompletedTasks = Mathf.Max(0, completedTasks);
        RequiredTasks = Mathf.Max(0, requiredTasks);

        if (killer.IsHuman)
        {
            scoreManager.AddKillPoints();
        }

        CheckAndHandleWinCondition();
    }

    public void OnCharacterRevived(Character doctor, Character revivedCharacter, int completedTasks, int requiredTasks)
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Playing)
        {
            return;
        }

        if (doctor == null || revivedCharacter == null)
        {
            return;
        }

        CompletedTasks = Mathf.Max(0, completedTasks);
        RequiredTasks = Mathf.Max(0, requiredTasks);

        if (doctor.IsHuman)
        {
            scoreManager.AddRevivePoints();
        }

        CheckAndHandleWinCondition();
    }

    public void OnCharacterEjected(Character ejectedCharacter, int completedTasks, int requiredTasks)
    {
        if (!IsMatchInitialized || IsMatchEnded)
        {
            return;
        }

        if (State != GameState.Voting && State != GameState.MeetingResult)
        {
            return;
        }

        CompletedTasks = Mathf.Max(0, completedTasks);
        RequiredTasks = Mathf.Max(0, requiredTasks);

        CheckAndHandleWinCondition();
    }

    public void OnTaskCompleted(Character actor, int completedTasks, int requiredTasks)
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Playing)
        {
            return;
        }

        if (actor == null)
        {
            return;
        }

        CompletedTasks = Mathf.Max(0, completedTasks);
        RequiredTasks = Mathf.Max(0, requiredTasks);

        if (actor.IsHuman)
        {
            scoreManager.AddTaskCompletedPoints();
        }

        CheckAndHandleWinCondition();
    }

    public void OnTowelPickedUp(Character actor)
    {
        if (!IsMatchInitialized || IsMatchEnded || State != GameState.Playing)
        {
            return;
        }

        if (actor != null && actor.IsHuman)
        {
            scoreManager.AddTowelPickupPoints();
        }
    }

    public void UpdateTaskProgress(int completedTasks, int requiredTasks)
    {
        if (!IsMatchInitialized || IsMatchEnded)
        {
            return;
        }

        CompletedTasks = Mathf.Max(0, completedTasks);
        RequiredTasks = Mathf.Max(0, requiredTasks);
    }

    public void CheckAndHandleWinCondition()
    {
        if (!IsMatchInitialized || IsMatchEnded || State == GameState.Intro)
        {
            return;
        }

        if (winConditionManager.EvaluateWinner(characters, CompletedTasks, RequiredTasks, out Team winner))
        {
            EndMatch(winner);
        }
    }

    public void EndMatch(Team winner)
    {
        if (IsMatchEnded)
        {
            return;
        }

        IsMatchEnded = true;
        HasWinner = true;
        Winner = winner;
        IsPaused = false;
        State = GameState.GameOver;
        Time.timeScale = 1f;

        if (HumanPlayer != null && HumanPlayer.Team == winner)
        {
            scoreManager.AwardVictoryBonusOnce();
        }
    }

    public Character GetCharacterById(int id)
    {
        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i] != null && characters[i].Id == id)
            {
                return characters[i];
            }
        }

        return null;
    }
}
