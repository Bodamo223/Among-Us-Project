using UnityEngine;

/// <summary>
/// Represents a killed character's body in the scene for reporting or Doctor revival.
/// </summary>
public class DeadBody : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private SpriteRenderer bodyRenderer;

    public Character Victim { get; private set; }
    public int VictimId => Victim != null ? Victim.Id : -1;
    public bool IsRevivable => Victim != null && Victim.Status == CharacterStatus.Killed;

    public void Initialize(Character victim)
    {
        Victim = victim;

        if (victim != null && bodyRenderer != null)
        {
            bodyRenderer.color = victim.BodyColor;
        }
    }
}
