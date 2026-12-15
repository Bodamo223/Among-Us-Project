using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Assigns tasks at match start, validates task interactions, tracks completion, and syncs team progress.
/// </summary>
public class TaskManager : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private AudioManager audioManager;

    [Header("Task UI Panels")]
    [SerializeField] private GameObject wiringPanel;
    [SerializeField] private GameObject swipeCardPanel;
    [SerializeField] private GameObject downloadPanel;
    [SerializeField] private GameObject towelsPanel;

    private readonly List<TaskAssignment> realAssignments = new List<TaskAssignment>();
    private readonly List<TaskAssignment> fakeImpostorAssignments = new List<TaskAssignment>();
    private readonly List<Character> cachedRoster = new List<Character>();

    private TaskType? activeOpenTask;

    public TaskType? ActiveOpenTask => activeOpenTask;
    public bool HasOpenTaskPanel => activeOpenTask.HasValue;

    public void AssignTasks(List<Character> characters, int tasksPerCrewmate)
    {
        realAssignments.Clear();
        fakeImpostorAssignments.Clear();
        cachedRoster.Clear();
        CloseActiveTaskPanel();

        if (characters == null)
        {
            SyncProgressAfterRosterChange();
            return;
        }

        int countPerCharacter = Mathf.Clamp(tasksPerCrewmate, 0, 4);

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character == null)
            {
                continue;
            }

            cachedRoster.Add(character);

            if (!character.IsAlive)
            {
                continue;
            }

            List<TaskType> pickedTasks = PickRandomDistinctTasks(countPerCharacter);

            if (character.Team == Team.Crewmates)
            {
                for (int t = 0; t < pickedTasks.Count; t++)
                {
                    realAssignments.Add(new TaskAssignment(character.Id, pickedTasks[t]));
                }
            }
            else if (character.Role == Role.Impostor)
            {
                for (int t = 0; t < pickedTasks.Count; t++)
                {
                    fakeImpostorAssignments.Add(new TaskAssignment(character.Id, pickedTasks[t]));
                }
            }
        }

        RecalculateAndSyncProgress(characters);
    }

    public void CalculateProgress(List<Character> characters, out int completedTasks, out int requiredTasks)
    {
        completedTasks = 0;
        int livingIncompleteTasks = 0;

        for (int i = 0; i < realAssignments.Count; i++)
        {
            TaskAssignment assignment = realAssignments[i];
            if (assignment.isCompleted)
            {
                completedTasks++;
            }
            else
            {
                Character owner = FindCharacterById(characters, assignment.characterId);
                if (owner != null && owner.IsAlive)
                {
                    livingIncompleteTasks++;
                }
            }
        }

        requiredTasks = completedTasks + livingIncompleteTasks;
    }

    public bool CanOpenTask(Character actor, TaskLocation location)
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return false;
        }

        if (actor == null || !actor.IsAlive || actor.Team != Team.Crewmates)
        {
            return false;
        }

        if (location == null || !location.IsInRange(actor.transform.position))
        {
            return false;
        }

        return HasIncompleteTask(actor.Id, location.TaskType);
    }

    public bool TryOpenTask(Character actor, TaskLocation location)
    {
        if (!CanOpenTask(actor, location))
        {
            return false;
        }

        CloseActiveTaskPanel();

        GameObject panelToOpen = GetPanelForTask(location.TaskType);
        if (panelToOpen == null)
        {
            return false;
        }

        panelToOpen.SetActive(true);
        activeOpenTask = location.TaskType;
        return true;
    }

    public void CloseActiveTaskPanel()
    {
        SetPanelActive(wiringPanel, false);
        SetPanelActive(swipeCardPanel, false);
        SetPanelActive(downloadPanel, false);
        SetPanelActive(towelsPanel, false);
        activeOpenTask = null;

        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public bool TryCollectTowel(Character actor, int towelIndex)
    {
        if (actor == null || !actor.IsAlive || actor.Team != Team.Crewmates)
        {
            return false;
        }

        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return false;
        }

        TaskAssignment assignment = GetAssignment(actor.Id, TaskType.Towels);
        if (assignment == null || assignment.isCompleted)
        {
            return false;
        }

        bool newlyCollected = assignment.MarkTowelCollected(towelIndex);
        if (newlyCollected)
        {
            gameManager.OnTowelPickedUp(actor);
        }

        return newlyCollected;
    }

    public bool CompleteTask(Character actor, TaskType taskType)
    {
        if (actor == null || !actor.IsAlive || actor.Team != Team.Crewmates)
        {
            return false;
        }

        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return false;
        }

        TaskAssignment assignment = GetAssignment(actor.Id, taskType);
        if (assignment == null || assignment.isCompleted)
        {
            return false;
        }

        if (actor.IsHuman && taskType == TaskType.Towels && !assignment.AreAllTowelsCollected())
        {
            return false;
        }

        assignment.isCompleted = true;

        if (actor.IsHuman)
        {
            CloseActiveTaskPanel();
            if (audioManager != null)
            {
                audioManager.PlayTaskCompleteSFX();
            }
        }

        CalculateProgress(GetActiveRoster(), out int completed, out int required);
        gameManager.OnTaskCompleted(actor, completed, required);
        return true;
    }

    public void SyncProgressAfterRosterChange()
    {
        RecalculateAndSyncProgress(GetActiveRoster());
    }

    public List<TaskAssignment> GetTasksForCharacter(int characterId)
    {
        List<TaskAssignment> result = new List<TaskAssignment>();

        for (int i = 0; i < realAssignments.Count; i++)
        {
            if (realAssignments[i].characterId == characterId)
            {
                result.Add(realAssignments[i]);
            }
        }

        for (int i = 0; i < fakeImpostorAssignments.Count; i++)
        {
            if (fakeImpostorAssignments[i].characterId == characterId)
            {
                result.Add(fakeImpostorAssignments[i]);
            }
        }

        return result;
    }

    public TaskAssignment GetAssignment(int characterId, TaskType taskType)
    {
        for (int i = 0; i < realAssignments.Count; i++)
        {
            TaskAssignment assignment = realAssignments[i];
            if (assignment.characterId == characterId && assignment.taskType == taskType)
            {
                return assignment;
            }
        }

        return null;
    }

    public bool HasIncompleteTask(int characterId, TaskType taskType)
    {
        TaskAssignment assignment = GetAssignment(characterId, taskType);
        return assignment != null && !assignment.isCompleted;
    }

    private void RecalculateAndSyncProgress(List<Character> characters)
    {
        CalculateProgress(characters, out int completed, out int required);

        if (gameManager != null)
        {
            gameManager.UpdateTaskProgress(completed, required);
        }
    }

    private List<Character> GetActiveRoster()
    {
        if (gameManager != null && gameManager.Characters != null && gameManager.Characters.Count > 0)
        {
            return gameManager.Characters;
        }

        return cachedRoster;
    }

    private static Character FindCharacterById(List<Character> characters, int characterId)
    {
        if (characters == null)
        {
            return null;
        }

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.Id == characterId)
            {
                return character;
            }
        }

        return null;
    }

    private static List<TaskType> PickRandomDistinctTasks(int count)
    {
        List<TaskType> pool = new List<TaskType>
        {
            TaskType.Wiring,
            TaskType.SwipeCard,
            TaskType.Download,
            TaskType.Towels
        };

        List<TaskType> picked = new List<TaskType>(count);
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int randomIndex = Random.Range(0, pool.Count);
            picked.Add(pool[randomIndex]);
            pool.RemoveAt(randomIndex);
        }

        return picked;
    }

    private GameObject GetPanelForTask(TaskType taskType)
    {
        switch (taskType)
        {
            case TaskType.Wiring:
                return wiringPanel;
            case TaskType.SwipeCard:
                return swipeCardPanel;
            case TaskType.Download:
                return downloadPanel;
            case TaskType.Towels:
                return towelsPanel;
            default:
                return null;
        }
    }

    private static void SetPanelActive(GameObject panel, bool isActive)
    {
        if (panel != null)
        {
            panel.SetActive(isActive);
        }
    }
}
