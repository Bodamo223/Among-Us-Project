using UnityEngine;

/// <summary>
/// Tracks match score and gameplay statistics for the human player only.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public int Score { get; private set; }
    public int TasksCompleted { get; private set; }
    public int KillsCount { get; private set; }
    public int RevivalsCount { get; private set; }
    public bool VictoryBonusAwarded { get; private set; }

    public void ResetScore()
    {
        Score = 0;
        TasksCompleted = 0;
        KillsCount = 0;
        RevivalsCount = 0;
        VictoryBonusAwarded = false;
    }

    public void AddTowelPickupPoints()
    {
        Score += GameConstants.ScoreTowel;
    }

    public void AddTaskCompletedPoints()
    {
        Score += GameConstants.ScoreTaskComplete;
        TasksCompleted++;
    }

    public void AddKillPoints()
    {
        Score += GameConstants.ScoreKill;
        KillsCount++;
    }

    public void AddRevivePoints()
    {
        Score += GameConstants.ScoreRevive;
        RevivalsCount++;
    }

    public void AwardVictoryBonusOnce()
    {
        if (VictoryBonusAwarded)
        {
            return;
        }

        Score += GameConstants.ScoreWin;
        VictoryBonusAwarded = true;
    }
}
