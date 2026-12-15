using UnityEngine;

/// <summary>
/// Handles 8-directional human player movement, pause toggle, and movement lock states.
/// Action keys (E, K, R, F) will be wired during T13 integration.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Character character;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer bodyRenderer;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = GameConstants.DefaultPlayerSpeed;

    private Vector2 moveInput;
    private bool isBusy;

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

        if (!CanMove())
        {
            moveInput = Vector2.zero;
            UpdateAnimator(false);
            return;
        }

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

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
        return gameManager != null
            && gameManager.State == GameState.Playing
            && !gameManager.IsPaused
            && character != null
            && character.IsAlive
            && !isBusy;
    }

    public void SetBusy(bool busy)
    {
        isBusy = busy;
        if (isBusy)
        {
            moveInput = Vector2.zero;
        }
    }

    private void UpdateAnimator(bool isMoving)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsMoving", isMoving);
        }
    }
}
