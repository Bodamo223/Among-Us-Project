using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Moves a bot character along a sequence of world-space waypoints using Rigidbody2D in FixedUpdate.
/// Does not make AI decisions; BotController assigns paths and reads movement state.
/// </summary>
public class BotMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Character character;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Movement Settings")]
    [SerializeField] private float arrivalThreshold = 0.15f;
    [SerializeField] private float fallbackSpeed = 3f;

    private readonly List<Vector3> currentPath = new List<Vector3>();
    private int currentIndex;

    public bool IsMoving { get; private set; }
    public bool HasReachedDestination { get; private set; }
    public string CurrentRoomName { get; private set; }

    private void Awake()
    {
        if (character == null)
        {
            character = GetComponent<Character>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (bodyRenderer == null && character != null)
        {
            bodyRenderer = character.BodyRenderer;
        }
    }

    public void SetGameManager(GameManager gm)
    {
        gameManager = gm;
    }

    public void SetPath(List<Vector3> waypoints, string destinationRoomName = "")
    {
        currentPath.Clear();
        currentIndex = 0;
        HasReachedDestination = false;
        CurrentRoomName = destinationRoomName ?? string.Empty;

        if (waypoints != null)
        {
            for (int i = 0; i < waypoints.Count; i++)
            {
                currentPath.Add(waypoints[i]);
            }
        }

        IsMoving = currentPath.Count > 0;
        if (!IsMoving)
        {
            StopPhysicsAndAnimation();
        }
    }

    public void MoveToRoomFromHall(Waypoint destination)
    {
        if (destination == null)
        {
            StopMovement();
            return;
        }

        SetPath(destination.BuildPathToThisFromHall(), destination.RoomName);
    }

    public void ReturnToHall(Waypoint currentRoom)
    {
        if (currentRoom == null)
        {
            StopMovement();
            return;
        }

        string hallName = "Central Hall";
        Waypoint[] path = currentRoom.OrderedPathFromHall;
        if (path != null && path.Length > 0 && path[0] != null && !string.IsNullOrEmpty(path[0].RoomName))
        {
            hallName = path[0].RoomName;
        }

        SetPath(currentRoom.BuildReversePathToHall(), hallName);
    }

    public void StopMovement()
    {
        currentPath.Clear();
        currentIndex = 0;
        IsMoving = false;
        HasReachedDestination = false;
        StopPhysicsAndAnimation();
    }

    private void FixedUpdate()
    {
        if (gameManager == null
            || gameManager.State != GameState.Playing
            || gameManager.IsPaused
            || character == null
            || !character.IsAlive
            || !IsMoving
            || currentPath.Count == 0)
        {
            StopPhysicsAndAnimation();
            return;
        }

        if (rb == null)
        {
            return;
        }

        Vector2 currentPosition = rb.position;
        float threshold = Mathf.Max(0.01f, arrivalThreshold);

        while (currentIndex < currentPath.Count)
        {
            Vector2 targetPosition = currentPath[currentIndex];
            if (Vector2.Distance(currentPosition, targetPosition) <= threshold)
            {
                currentIndex++;
            }
            else
            {
                break;
            }
        }

        if (currentIndex >= currentPath.Count)
        {
            IsMoving = false;
            HasReachedDestination = true;
            StopPhysicsAndAnimation();
            return;
        }

        Vector2 nextTarget = currentPath[currentIndex];
        Vector2 direction = (nextTarget - currentPosition).normalized;
        float speed = gameManager.CurrentLevelSettings != null
            ? gameManager.CurrentLevelSettings.BotMoveSpeed
            : fallbackSpeed;

        rb.velocity = direction * speed;

        if (Mathf.Abs(direction.x) > 0.01f)
        {
            bool facingLeft = direction.x < 0f;
            if (character != null)
            {
                character.SetFacingLeft(facingLeft);
            }
            else if (bodyRenderer != null)
            {
                bodyRenderer.flipX = facingLeft;
            }
        }

        UpdateAnimator(true);
    }

    private void StopPhysicsAndAnimation()
    {
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }

        UpdateAnimator(false);
    }

    private void UpdateAnimator(bool isMoving)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsMoving", isMoving);
        }
    }
}
