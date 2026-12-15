using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Swipe Card mini-game: drag card from left to right within the valid speed and distance window.
/// Resets swipe state when reopened if incomplete.
/// </summary>
public class SwipeCardTask : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Core References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;

    [Header("UI & Swipe Settings")]
    [SerializeField] private RectTransform cardTransform;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private float minSwipeDuration = 0.35f;
    [SerializeField] private float maxSwipeDuration = 1.2f;
    [SerializeField] private float minSwipeDistance = 200f;

    private Character currentActor;
    private Canvas parentCanvas;
    private Vector2 initialAnchoredPosition;
    private bool hasCapturedInitialPosition;
    private bool isDragging;
    private bool isCompleted;
    private float dragStartTime;
    private Vector2 dragStartPointerPosition;

    private void Awake()
    {
        parentCanvas = GetComponentInParent<Canvas>();
        CaptureInitialPosition();
    }

    private void OnEnable()
    {
        if (currentActor == null && gameManager != null)
        {
            currentActor = gameManager.HumanPlayer;
        }

        CaptureInitialPosition();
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

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            return;
        }

        GameObject pressedObject = eventData.pointerPressRaycast.gameObject;
        if (cardTransform == null || pressedObject == null
            || (pressedObject.transform != cardTransform && !pressedObject.transform.IsChildOf(cardTransform)))
        {
            return;
        }

        isDragging = true;
        dragStartTime = Time.time;
        dragStartPointerPosition = eventData.position;
        SetStatus("Swiping...");
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            isDragging = false;
            ResetCardPosition();
            return;
        }

        if (cardTransform != null)
        {
            float scaleFactor = GetCanvasScaleFactor();
            Vector2 anchoredPos = cardTransform.anchoredPosition;
            anchoredPos.x = Mathf.Clamp(anchoredPos.x + eventData.delta.x / scaleFactor, -220f, 220f);
            cardTransform.anchoredPosition = anchoredPos;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;

        if (!CanPlayWithActor(currentActor) || isCompleted)
        {
            ResetCardPosition();
            return;
        }

        float duration = Time.time - dragStartTime;
        float distance = (eventData.position.x - dragStartPointerPosition.x) / GetCanvasScaleFactor();

        if (distance < minSwipeDistance)
        {
            SetStatus("Bad Read");
            ResetCardPosition();
            return;
        }

        if (duration < minSwipeDuration)
        {
            SetStatus("Too Fast");
            ResetCardPosition();
            return;
        }

        if (duration > maxSwipeDuration)
        {
            SetStatus("Too Slow");
            ResetCardPosition();
            return;
        }

        isCompleted = true;
        SetStatus("Accepted");
        taskManager.CompleteTask(currentActor, TaskType.SwipeCard);
    }

    private void ResetTaskState()
    {
        isDragging = false;
        isCompleted = false;
        ResetCardPosition();
        SetStatus("Swipe Card");
    }

    private void CaptureInitialPosition()
    {
        if (!hasCapturedInitialPosition && cardTransform != null)
        {
            initialAnchoredPosition = cardTransform.anchoredPosition;
            hasCapturedInitialPosition = true;
        }
    }

    private void ResetCardPosition()
    {
        if (cardTransform != null && hasCapturedInitialPosition)
        {
            cardTransform.anchoredPosition = initialAnchoredPosition;
        }
    }

    private float GetCanvasScaleFactor()
    {
        if (parentCanvas != null && parentCanvas.scaleFactor > 0f)
        {
            return parentCanvas.scaleFactor;
        }

        return 1f;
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

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
