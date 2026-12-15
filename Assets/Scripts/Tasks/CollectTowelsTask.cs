using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    [SerializeField] private Button basketButton;

    private Character currentActor;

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
        if (!CanPlayWithActor(currentActor) || index < 0 || index >= TowelCount)
        {
            return;
        }

        if (taskManager.TryCollectTowel(currentActor, index))
        {
            RefreshTowelsUI();
        }
    }

    public void PutTowelsInBasket()
    {
        TaskAssignment assignment = GetTowelsAssignment();
        if (CanPlayWithActor(currentActor) && assignment != null && assignment.AreAllTowelsCollected())
        {
            taskManager.CompleteTask(currentActor, TaskType.Towels);
        }
    }

    private void RefreshTowelsUI()
    {
        TaskAssignment assignment = GetTowelsAssignment();

        for (int i = 0; i < TowelCount; i++)
        {
            bool collected = assignment != null && assignment.IsTowelCollected(i);
            if (towelObjects != null && i < towelObjects.Length && towelObjects[i] != null)
            {
                towelObjects[i].SetActive(!collected);
            }
        }

        if (countText != null)
        {
            int collectedCount = assignment != null ? assignment.GetCollectedTowelCount() : 0;
            countText.text = collectedCount + "/" + TowelCount;
        }

        if (basketButton != null)
        {
            basketButton.interactable = assignment != null && !assignment.isCompleted && assignment.AreAllTowelsCollected();
        }
    }

    private TaskAssignment GetTowelsAssignment()
    {
        if (taskManager == null || currentActor == null)
        {
            return null;
        }

        return taskManager.GetAssignment(currentActor.Id, TaskType.Towels);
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
