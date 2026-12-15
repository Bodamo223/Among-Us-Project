using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Randomly assigns Impostor, Doctor, and Crewmate roles to spawned characters
/// and updates name label colors based on the human player's role.
/// </summary>
public class RoleAssigner : MonoBehaviour
{
    public bool AssignRoles(List<Character> characters, int impostorCount)
    {
        if (characters == null)
        {
            Debug.LogError("RoleAssigner: characters list is null.", this);
            return false;
        }

        if (!GameConfiguration.IsValidConfiguration(characters.Count, impostorCount))
        {
            Debug.LogError($"RoleAssigner: Invalid configuration ({characters.Count} characters, {impostorCount} impostors).", this);
            return false;
        }

        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i] == null)
            {
                Debug.LogError($"RoleAssigner: characters[{i}] is null.", this);
                return false;
            }
        }

        List<int> shuffledIndices = BuildShuffledIndices(characters.Count);

        for (int i = 0; i < shuffledIndices.Count; i++)
        {
            Character target = characters[shuffledIndices[i]];
            Role assignedRole;

            if (i < impostorCount)
            {
                assignedRole = Role.Impostor;
            }
            else if (i == impostorCount)
            {
                assignedRole = Role.Doctor;
            }
            else
            {
                assignedRole = Role.Crewmate;
            }

            target.AssignRole(assignedRole);
        }

        UpdateNameColors(characters);
        return true;
    }

    private static List<int> BuildShuffledIndices(int count)
    {
        List<int> indices = new List<int>(count);
        for (int i = 0; i < count; i++)
        {
            indices.Add(i);
        }

        for (int i = indices.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int temp = indices[i];
            indices[i] = indices[swapIndex];
            indices[swapIndex] = temp;
        }

        return indices;
    }

    private static void UpdateNameColors(List<Character> characters)
    {
        bool humanIsImpostor = false;

        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i].IsHuman && characters[i].Role == Role.Impostor)
            {
                humanIsImpostor = true;
                break;
            }
        }

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            Color labelColor = (humanIsImpostor && character.Role == Role.Impostor)
                ? Color.red
                : Color.white;

            character.SetNameColor(labelColor);
        }
    }
}
