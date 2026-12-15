/// <summary>
/// Core enums and gameplay constants shared across all game systems.
/// </summary>
public enum Role
{
    Crewmate,
    Impostor,
    Doctor
}

public enum CharacterStatus
{
    Alive,
    Killed,
    Ejected
}

public enum GameState
{
    Intro,
    Playing,
    Voting,
    MeetingResult,
    GameOver
}

public enum BotState
{
    Idle,
    Moving,
    PerformingTask,
    Reviving,
    Voting,
    Dead
}

public enum TaskType
{
    Wiring,
    SwipeCard,
    Download,
    Towels
}

public enum Team
{
    Crewmates,
    Impostors
}

public static class GameConstants
{
    public const int SkipVoteId = -1;

    public const float ActionRange = 1.5f;
    public const float ReviveDuration = 3f;
    public const float VotingDuration = 30f;
    public const float MeetingResultDuration = 3f;
    public const float CutsceneDuration = 3f;
    public const float RoleRevealDuration = 2f;
    public const float DefaultPlayerSpeed = 4f;

    public const int ScoreTowel = 10;
    public const int ScoreTaskComplete = 50;
    public const int ScoreKill = 100;
    public const int ScoreRevive = 150;
    public const int ScoreWin = 500;

    public const int MaxPlayerNameLength = 15;
}
