using UnityEngine;

/// <summary>
/// Handles 8-directional human player movement, action keys (E, K, R, F), pause toggle, and movement lock states.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Character character;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Action Systems (Wired in T13)")]
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private ReviveSystem reviveSystem;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private EmergencyButton emergencyButton;
    [SerializeField] private TaskLocation[] taskLocations;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = GameConstants.DefaultPlayerSpeed;

    private Vector2 moveInput;
    private bool isBusy;
    private bool hasMoveOverride;
    private Vector2 moveOverride;

    public bool IsBusy => isBusy;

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
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && gameManager != null)
        {
            gameManager.SetPaused(!gameManager.IsPaused);
        }

        HandleActionInput();

        if (!CanMove())
        {
            moveInput = Vector2.zero;
            UpdateAnimator(false);
            return;
        }

        float horizontal = hasMoveOverride ? moveOverride.x : Input.GetAxisRaw("Horizontal");
        float vertical = hasMoveOverride ? moveOverride.y : Input.GetAxisRaw("Vertical");

        moveInput = new Vector2(horizontal, vertical);
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (bodyRenderer != null && moveInput.x != 0f)
        {
            bodyRenderer.flipX = moveInput.x < 0f;
        }

        UpdateAnimator(moveInput.sqrMagnitude > 0.001f);
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        if (!CanMove())
        {
            rb.velocity = Vector2.zero;
            return;
        }

        rb.velocity = moveInput * moveSpeed;
    }

    public bool CanMove()
    {
        bool hasOpenTask = taskManager != null && taskManager.HasOpenTaskPanel;
        bool isDoctorReviving = reviveSystem != null && reviveSystem.IsReviving
            && character != null && character.Role == Role.Doctor;

        return gameManager != null
            && gameManager.State == GameState.Playing
            && !gameManager.IsPaused
            && character != null
            && character.IsAlive
            && !isBusy
            && !hasOpenTask
            && !isDoctorReviving;
    }

    public void InitializeSystems(
        GameManager gm,
        TaskManager tasks,
        KillSystem kill,
        ReviveSystem revive,
        MeetingManager meeting,
        EmergencyButton emergency,
        TaskLocation[] locations)
    {
        gameManager = gm;
        taskManager = tasks;
        killSystem = kill;
        reviveSystem = revive;
        meetingManager = meeting;
        emergencyButton = emergency;
        taskLocations = locations;
    }

    private void HandleActionInput()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused || character == null || !character.IsAlive)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryClosestUseInteraction();
        }
        else if (Input.GetKeyDown(KeyCode.K) && killSystem != null)
        {
            killSystem.TryKill(character);
        }
        else if (Input.GetKeyDown(KeyCode.R) && meetingManager != null)
        {
            meetingManager.TryReport(character, killSystem != null ? killSystem.GetActiveBodyObjects() : null);
        }
        else if (Input.GetKeyDown(KeyCode.F) && reviveSystem != null)
        {
            reviveSystem.TryStartRevive(character);
        }
    }

    private void TryClosestUseInteraction()
    {
        if (taskManager != null && taskManager.HasOpenTaskPanel)
        {
            return;
        }

        Vector3 pos = transform.position;
        float bestDistance = float.MaxValue;
        bool useEmergency = false;
        TaskLocation bestTask = null;

        if (emergencyButton != null && !character.EmergencyUsed && emergencyButton.IsInRange(pos))
        {
            float d = Vector2.Distance(pos, emergencyButton.Position);
            if (d < bestDistance)
            {
                bestDistance = d;
                useEmergency = true;
            }
        }

        if (taskManager != null && taskLocations != null)
        {
            for (int i = 0; i < taskLocations.Length; i++)
            {
                TaskLocation loc = taskLocations[i];
                if (loc != null && taskManager.CanOpenTask(character, loc))
                {
                    float d = Vector2.Distance(pos, loc.Position);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        useEmergency = false;
                        bestTask = loc;
                    }
                }
            }
        }

        if (useEmergency && meetingManager != null)
        {
            meetingManager.TryEmergencyMeeting(character);
        }
        else if (bestTask != null && taskManager != null)
        {
            taskManager.TryOpenTask(character, bestTask);
        }
    }

    public void SetBusy(bool busy)
    {
        isBusy = busy;
        if (isBusy)
        {
            moveInput = Vector2.zero;
        }
    }

    public void SetMoveInputOverride(Vector2 input)
    {
        hasMoveOverride = true;
        moveOverride = input;
    }

    public void ClearMoveInputOverride()
    {
        hasMoveOverride = false;
        moveOverride = Vector2.zero;
    }

    private void UpdateAnimator(bool isMoving)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsMoving", isMoving);
        }
    }
}
