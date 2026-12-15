using System.Collections;
using UnityEngine;

/// <summary>
/// Represents a killed character's body in the scene for reporting or Doctor revival.
/// </summary>
public class DeadBody : MonoBehaviour
{
    private const float KillAnimationDuration = 0.25f;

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
            StartCoroutine(PlayKillAnimation(victim.BodyColor));
        }
    }

    private IEnumerator PlayKillAnimation(Color bodyColor)
    {
        Vector3 restingScale = bodyRenderer.transform.localScale;
        Vector3 impactScale = Vector3.Scale(restingScale, new Vector3(1.25f, 0.65f, 1f));
        Color impactColor = Color.Lerp(bodyColor, Color.white, 0.7f);

        for (float elapsed = 0f; elapsed < KillAnimationDuration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / KillAnimationDuration;
            bodyRenderer.transform.localScale = Vector3.Lerp(impactScale, restingScale, progress);
            bodyRenderer.color = Color.Lerp(impactColor, bodyColor, progress);
            yield return null;
        }

        bodyRenderer.transform.localScale = restingScale;
        bodyRenderer.color = bodyColor;
    }
}
