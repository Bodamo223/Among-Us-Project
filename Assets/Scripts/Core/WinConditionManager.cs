using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Evaluates win conditions in the exact priority required by the GDD.
/// </summary>
public class WinConditionManager : MonoBehaviour
{
    public bool EvaluateWinner(List<Character> characters, int completedTasks, int requiredTasks, out Team winner)
    {
        winner = Team.Crewmates;

        // Prevent premature victory before the roster is initialized.
        if (characters == null || characters.Count == 0)
        {
            return false;
        }

        int livingCrewmates = 0;
        int livingImpostors = 0;

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character == null || !character.IsAlive)
            {
                continue;
            }

            if (character.Team == Team.Crewmates)
            {
                livingCrewmates++;
            }
            else if (character.Team == Team.Impostors)
            {
                livingImpostors++;
            }
        }

        // Priority 1: If no Crewmates (including Doctor) are alive, Impostors win even if tasks are full.
        if (livingCrewmates <= 0)
        {
            winner = Team.Impostors;
            return true;
        }

        // Priority 2: If all Impostors are eliminated, Crewmates win.
        if (livingImpostors <= 0)
        {
            winner = Team.Crewmates;
            return true;
        }

        // Priority 3: If all required tasks are completed, Crewmates win.
        if (requiredTasks > 0 && completedTasks >= requiredTasks)
        {
            winner = Team.Crewmates;
            return true;
        }

        return false;
    }

    public float CalculateTaskProgressPercent(int completedTasks, int requiredTasks)
    {
        if (requiredTasks <= 0)
        {
            return 0f;
        }

        float percent = ((float)completedTasks / requiredTasks) * 100f;
        return Mathf.Clamp(percent, 0f, 100f);
    }
}
