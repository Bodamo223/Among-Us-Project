using TMPro;
using UnityEngine;

/// <summary>
/// Single source of truth for a character's identity, role, life status, and visual components.
/// Always identify characters by Id, never by DisplayName or BodyColor.
/// </summary>
public class Character : MonoBehaviour
{
    [Header("Visual & Physics References")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private SpriteRenderer visorRenderer;
    [SerializeField] private Collider2D bodyCollider;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private TMP_Text nameLabel;

    public int Id { get; private set; }
    public string DisplayName { get; private set; }
    public Color BodyColor { get; private set; }
    public string BodyColorName { get; private set; }
    public Role Role { get; private set; }
    public bool IsHuman { get; private set; }
    public CharacterStatus Status { get; private set; } = CharacterStatus.Alive;

    // Health is derived directly from Status: 100 when Alive, 0 when Killed or Ejected.
    public int Health => Status == CharacterStatus.Alive ? 100 : 0;
    public bool IsAlive => Status == CharacterStatus.Alive;
    public Team Team => Role == Role.Impostor ? Team.Impostors : Team.Crewmates;

    public float KillCooldownRemaining { get; private set; }
    public bool HasRevived { get; private set; }
    public bool EmergencyUsed { get; private set; }

    public SpriteRenderer BodyRenderer => bodyRenderer;
    public SpriteRenderer VisorRenderer => visorRenderer;
    public Collider2D BodyCollider => bodyCollider;
    public Animator CharacterAnimator => characterAnimator;
    public TMP_Text NameLabel => nameLabel;

    public void Initialize(int id, string displayName, Color bodyColor, string bodyColorName, bool isHuman)
    {
        Id = id;
        DisplayName = displayName;
        BodyColor = bodyColor;
        BodyColorName = bodyColorName;
        IsHuman = isHuman;

        Role = Role.Crewmate;
        Status = CharacterStatus.Alive;
        KillCooldownRemaining = 0f;
        HasRevived = false;
        EmergencyUsed = false;

        if (bodyRenderer != null)
        {
            bodyRenderer.color = bodyColor;
        }

        if (nameLabel != null)
        {
            nameLabel.text = displayName;
            nameLabel.color = Color.white;
        }

        SetVisualActive(true);
    }

    public void AssignRole(Role role)
    {
        Role = role;
    }

    public void SetNameColor(Color color)
    {
        if (nameLabel != null)
        {
            nameLabel.color = color;
        }
    }

    public void SetFacingLeft(bool facingLeft)
    {
        if (bodyRenderer != null)
        {
            bodyRenderer.flipX = facingLeft;
        }

        if (visorRenderer != null)
        {
            visorRenderer.flipX = facingLeft;
        }
    }

    public void MarkKilled()
    {
        Status = CharacterStatus.Killed;
        SetVisualActive(false);
    }

    public void MarkEjected()
    {
        Status = CharacterStatus.Ejected;
        SetVisualActive(false);
    }

    public void Revive(Vector3 revivePosition)
    {
        transform.position = revivePosition;
        Status = CharacterStatus.Alive;
        SetVisualActive(true);
    }

    public void SetKillCooldown(float cooldownSeconds)
    {
        KillCooldownRemaining = Mathf.Max(0f, cooldownSeconds);
    }

    public void TickKillCooldown(float deltaTime)
    {
        if (KillCooldownRemaining <= 0f || deltaTime <= 0f)
        {
            return;
        }

        KillCooldownRemaining = Mathf.Max(0f, KillCooldownRemaining - deltaTime);
    }

    public void MarkReviveUsed()
    {
        HasRevived = true;
    }

    public void MarkEmergencyUsed()
    {
        EmergencyUsed = true;
    }

    public void SetVisualActive(bool isActive)
    {
        if (bodyRenderer != null)
        {
            bodyRenderer.enabled = isActive;
        }

        if (visorRenderer != null)
        {
            visorRenderer.enabled = isActive;
        }

        if (bodyCollider != null)
        {
            bodyCollider.enabled = isActive;
        }

        if (nameLabel != null)
        {
            nameLabel.gameObject.SetActive(isActive);
        }
    }
}
