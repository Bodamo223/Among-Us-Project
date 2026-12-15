using TMPro;
using UnityEngine;

/// <summary>
/// Pick Up Towels mini-game: collect 4 towels, persisting per-towel state across reopens within a match.
/// </summary>
public class CollectTowelsTask : MonoBehaviour
{
    private const int TowelCount = 4;

    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;

    [Header("UI References")]
    [SerializeField] private GameObject[] towelObjects;
    [SerializeField] private TMP_Text countText;

    private Character currentActor;
    private bool isCompleted;

    private void OnEnable()
    {
        if (currentActor == null && gameManager != null)
        {
            currentActor = gameManager.HumanPlayer;
        }

        RefreshTowelsUI();
    }

    public void OpenTask(Character actor)
    {
        if (!CanPlayWithActor(actor))
        {
            currentActor = null;
            CloseTask();
            return;
        }

        currentActor = actor;
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }
        else
        {
            RefreshTowelsUI();
        }
    }

    public void CloseTask()
    {
        if (taskManager != null)
        {
            taskManager.CloseActiveTaskPanel();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public void CollectTowel(int index)
    {
        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            return;
        }

        if (index < 0 || index >= TowelCount)
        {
            return;
        }

        bool newlyCollected = taskManager.TryCollectTowel(currentActor, index);
        if (newlyCollected && towelObjects != null && index < towelObjects.Length && towelObjects[index] != null)
        {
            towelObjects[index].SetActive(false);
        }

        TaskAssignment assignment = GetTowelsAssignment();
        UpdateCountText(assignment);

        if (assignment != null && assignment.AreAllTowelsCollected() && !isCompleted)
        {
            isCompleted = true;
            taskManager.CompleteTask(currentActor, TaskType.Towels);
        }
    }

    private void RefreshTowelsUI()
    {
        TaskAssignment assignment = GetTowelsAssignment();
        isCompleted = assignment != null && assignment.isCompleted;

        for (int i = 0; i < TowelCount; i++)
        {
            bool collected = assignment != null && assignment.IsTowelCollected(i);
            if (towelObjects != null && i < towelObjects.Length && towelObjects[i] != null)
            {
                towelObjects[i].SetActive(!collected);
            }
        }

        UpdateCountText(assignment);
    }

    private TaskAssignment GetTowelsAssignment()
    {
        if (taskManager == null || currentActor == null)
        {
            return null;
        }

        return taskManager.GetAssignment(currentActor.Id, TaskType.Towels);
    }

    private void UpdateCountText(TaskAssignment assignment)
    {
        if (countText != null)
        {
            int collectedCount = assignment != null ? assignment.GetCollectedTowelCount() : 0;
            countText.text = collectedCount + "/" + TowelCount;
        }
    }

    private bool CanPlayWithActor(Character actor)
    {
        if (gameManager == null || taskManager == null)
        {
            return false;
        }

        if (gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return false;
        }

        return actor != null && actor.IsAlive;
    }
}
