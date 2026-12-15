using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Download Data mini-game: press Download and wait for the 5-second progress bar to reach 100%.
/// Resets progress to 0 when reopened if incomplete.
/// </summary>
public class DownloadTask : MonoBehaviour
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;

    [Header("UI & Download Settings")]
    [SerializeField] private Button downloadButton;
    [SerializeField] private Slider progressBar;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private float duration = 5f;

    private Character currentActor;
    private float elapsed;
    private bool isDownloading;
    private bool isCompleted;

    private void OnEnable()
    {
        if (currentActor == null && gameManager != null)
        {
            currentActor = gameManager.HumanPlayer;
        }

        ResetTaskState();
    }

    private void Update()
    {
        if (!isDownloading || isCompleted)
        {
            return;
        }

        if (!CanPlayWithActor(currentActor))
        {
            return;
        }

        float safeDuration = Mathf.Max(0.1f, duration);
        elapsed += Time.deltaTime;

        float normalizedProgress = Mathf.Clamp01(elapsed / safeDuration);
        UpdateProgressUI(normalizedProgress);

        if (normalizedProgress >= 1f)
        {
            isDownloading = false;
            isCompleted = true;
            taskManager.CompleteTask(currentActor, TaskType.Download);
        }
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
            ResetTaskState();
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

    public void StartDownload()
    {
        if (!CanPlayWithActor(currentActor) || isDownloading || isCompleted)
        {
            return;
        }

        isDownloading = true;

        if (downloadButton != null)
        {
            downloadButton.interactable = false;
        }
    }

    private void ResetTaskState()
    {
        elapsed = 0f;
        isDownloading = false;
        isCompleted = false;

        if (downloadButton != null)
        {
            downloadButton.interactable = true;
        }

        UpdateProgressUI(0f);
    }

    private void UpdateProgressUI(float normalizedProgress)
    {
        if (progressBar != null)
        {
            progressBar.value = normalizedProgress;
            if (fillImage != null)
            {
                fillImage.fillAmount = 1f;
            }
        }
        else if (fillImage != null)
        {
            fillImage.fillAmount = normalizedProgress;
        }

        if (progressText != null)
        {
            int percent = Mathf.RoundToInt(normalizedProgress * 100f);
            progressText.text = percent + "%";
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
