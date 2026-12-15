using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fix Wiring mini-game: connect 4 left wires to matching right wires by color index (0..3).
/// Resets all connections when reopened if incomplete.
/// </summary>
public class WiringTask : MonoBehaviour
{
    private const int WireCount = 4;

    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;

    [Header("UI References")]
    [SerializeField] private Button[] leftWireButtons;
    [SerializeField] private Button[] rightWireButtons;
    [SerializeField] private Image[] connectionIndicators;
    [SerializeField] private TMP_Text statusText;

    private readonly bool[] connectedWires = new bool[WireCount];
    private Character currentActor;
    private int selectedLeftColor = -1;
    private bool isCompleted;

    private void OnEnable()
    {
        if (currentActor == null && gameManager != null)
        {
            currentActor = gameManager.HumanPlayer;
        }

        ResetTaskState();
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

    public void SelectLeftWire(int colorIndex)
    {
        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            return;
        }

        if (!IsValidColorIndex(colorIndex) || connectedWires[colorIndex])
        {
            return;
        }

        selectedLeftColor = colorIndex;
        SetStatus("Selected " + GetColorName(colorIndex) + " wire");
    }

    public void ConnectRightWire(int colorIndex)
    {
        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            return;
        }

        if (!IsValidColorIndex(colorIndex))
        {
            return;
        }

        if (selectedLeftColor < 0)
        {
            SetStatus("Select a left wire first");
            return;
        }

        TryConnectWire(selectedLeftColor, colorIndex);
    }

    public bool TryConnectWire(int leftColor, int rightColor)
    {
        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            return false;
        }

        if (!IsValidColorIndex(leftColor) || !IsValidColorIndex(rightColor))
        {
            return false;
        }

        if (connectedWires[leftColor])
        {
            return false;
        }

        if (leftColor != rightColor)
        {
            selectedLeftColor = -1;
            SetStatus("Wrong wire! Try again.");
            return false;
        }

        connectedWires[leftColor] = true;
        selectedLeftColor = -1;
        UpdateWireVisual(leftColor, true);

        int connectedCount = GetConnectedCount();
        SetStatus("Connected: " + connectedCount + "/" + WireCount);

        if (connectedCount >= WireCount)
        {
            isCompleted = true;
            SetStatus("Wiring Complete!");
            taskManager.CompleteTask(currentActor, TaskType.Wiring);
        }

        return true;
    }

    private void ResetTaskState()
    {
        selectedLeftColor = -1;
        isCompleted = false;
        ShuffleRightWirePositions();

        for (int i = 0; i < WireCount; i++)
        {
            connectedWires[i] = false;
            UpdateWireVisual(i, false);
        }

        SetStatus("Connected: 0/" + WireCount);
    }

    private void ShuffleRightWirePositions()
    {
        if (rightWireButtons == null || rightWireButtons.Length < WireCount)
        {
            return;
        }

        float[] yPositions = new float[WireCount];
        for (int i = 0; i < WireCount; i++)
        {
            if (rightWireButtons[i] == null)
            {
                return;
            }
            yPositions[i] = rightWireButtons[i].GetComponent<RectTransform>().anchoredPosition.y;
        }

        for (int i = WireCount - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            float tmp = yPositions[i];
            yPositions[i] = yPositions[swapIndex];
            yPositions[swapIndex] = tmp;
        }

        for (int i = 0; i < WireCount; i++)
        {
            RectTransform rt = rightWireButtons[i].GetComponent<RectTransform>();
            Vector2 pos = rt.anchoredPosition;
            pos.y = yPositions[i];
            rt.anchoredPosition = pos;
        }
    }

    private void UpdateWireVisual(int colorIndex, bool connected)
    {
        if (leftWireButtons != null && colorIndex < leftWireButtons.Length && leftWireButtons[colorIndex] != null)
        {
            leftWireButtons[colorIndex].interactable = !connected;
        }

        if (rightWireButtons != null && colorIndex < rightWireButtons.Length && rightWireButtons[colorIndex] != null)
        {
            rightWireButtons[colorIndex].interactable = !connected;
        }

        if (connectionIndicators != null && colorIndex < connectionIndicators.Length && connectionIndicators[colorIndex] != null)
        {
            Image indicator = connectionIndicators[colorIndex];
            indicator.gameObject.SetActive(connected);

            if (connected && leftWireButtons != null && rightWireButtons != null
                && colorIndex < leftWireButtons.Length && colorIndex < rightWireButtons.Length
                && leftWireButtons[colorIndex] != null && rightWireButtons[colorIndex] != null)
            {
                RectTransform leftRect = leftWireButtons[colorIndex].GetComponent<RectTransform>();
                RectTransform rightRect = rightWireButtons[colorIndex].GetComponent<RectTransform>();
                RectTransform lineRect = indicator.rectTransform;

                Vector2 start = leftRect.anchoredPosition;
                Vector2 end = rightRect.anchoredPosition;
                Vector2 diff = end - start;
                lineRect.anchoredPosition = (start + end) * 0.5f;
                lineRect.sizeDelta = new Vector2(diff.magnitude, lineRect.sizeDelta.y);
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private int GetConnectedCount()
    {
        int count = 0;
        for (int i = 0; i < WireCount; i++)
        {
            if (connectedWires[i])
            {
                count++;
            }
        }

        return count;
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

    private static bool IsValidColorIndex(int colorIndex)
    {
        return colorIndex >= 0 && colorIndex < WireCount;
    }

    private static string GetColorName(int colorIndex)
    {
        switch (colorIndex)
        {
            case 0:
                return "Red";
            case 1:
                return "Blue";
            case 2:
                return "Yellow";
            case 3:
                return "Green";
            default:
                return "Unknown";
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
