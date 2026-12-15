using System.Collections;
using UnityEngine;

/// <summary>
/// Validates and executes the Doctor's one-time 3-second revival action on a dead body.
/// </summary>
public class ReviveSystem : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private KillSystem killSystem;
    [SerializeField] private AudioManager audioManager;

    [Header("Revive Validation")]
    [SerializeField] private LayerMask wallsLayer;
    [SerializeField] private float reviveRange = GameConstants.ActionRange;
    [SerializeField] private float reviveDuration = GameConstants.ReviveDuration;

    private Coroutine activeReviveCoroutine;

    public bool IsReviving { get; private set; }
    public float ReviveProgress { get; private set; }

    private void OnDisable()
    {
        CancelActiveRevive();
    }

    public DeadBody FindNearestRevivableBody(Character doctor)
    {
        if (doctor == null || !doctor.IsAlive || doctor.Role != Role.Doctor || doctor.HasRevived)
        {
            return null;
        }

        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return null;
        }

        if (killSystem == null || killSystem.ActiveBodies == null)
        {
            return null;
        }

        DeadBody nearestBody = null;
        float nearestDistance = float.MaxValue;
        Vector2 doctorPosition = doctor.transform.position;

        for (int i = 0; i < killSystem.ActiveBodies.Count; i++)
        {
            DeadBody body = killSystem.ActiveBodies[i];
            if (body == null || !body.IsRevivable || body.VictimId == doctor.Id)
            {
                continue;
            }

            Vector2 bodyPosition = body.transform.position;
            float distance = Vector2.Distance(doctorPosition, bodyPosition);
            if (distance > reviveRange || distance >= nearestDistance)
            {
                continue;
            }

            RaycastHit2D wallHit = Physics2D.Linecast(doctorPosition, bodyPosition, wallsLayer);
            if (wallHit.collider != null)
            {
                continue;
            }

            nearestDistance = distance;
            nearestBody = body;
        }

        return nearestBody;
    }

    public bool TryStartRevive(Character doctor)
    {
        if (IsReviving)
        {
            return false;
        }

        DeadBody targetBody = FindNearestRevivableBody(doctor);
        if (targetBody == null)
        {
            return false;
        }

        IsReviving = true;
        ReviveProgress = 0f;
        activeReviveCoroutine = StartCoroutine(ReviveRoutine(doctor, targetBody));
        return true;
    }

    public void CancelActiveRevive()
    {
        if (activeReviveCoroutine != null)
        {
            StopCoroutine(activeReviveCoroutine);
        }

        ResetReviveState();
    }

    private IEnumerator ReviveRoutine(Character doctor, DeadBody targetBody)
    {
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, reviveDuration);

        while (elapsed < duration)
        {
            if (!IsReviveStillValid(doctor, targetBody))
            {
                ResetReviveState();
                yield break;
            }

            // Time.deltaTime is 0 while Time.timeScale == 0, so pause freezes the timer cleanly.
            elapsed += Time.deltaTime;
            ReviveProgress = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        if (!IsReviveStillValid(doctor, targetBody))
        {
            ResetReviveState();
            yield break;
        }

        Character victim = targetBody.Victim;
        Vector3 revivePosition = targetBody.transform.position;

        victim.Revive(revivePosition);
        doctor.MarkReviveUsed();
        killSystem.RemoveBody(targetBody);

        int completed = gameManager.CompletedTasks;
        int required = gameManager.RequiredTasks;
        if (taskManager != null)
        {
            taskManager.CalculateProgress(gameManager.Characters, out completed, out required);
        }

        ResetReviveState();
        if (audioManager != null)
        {
            audioManager.PlayReviveSFX();
        }
        gameManager.OnCharacterRevived(doctor, victim, completed, required);
    }

    private bool IsReviveStillValid(Character doctor, DeadBody targetBody)
    {
        if (doctor == null || !doctor.IsAlive || doctor.Role != Role.Doctor || doctor.HasRevived)
        {
            return false;
        }

        if (gameManager == null || gameManager.State != GameState.Playing)
        {
            return false;
        }

        if (targetBody == null || !targetBody.IsRevivable || targetBody.VictimId == doctor.Id)
        {
            return false;
        }

        Vector2 doctorPosition = doctor.transform.position;
        Vector2 bodyPosition = targetBody.transform.position;
        if (Vector2.Distance(doctorPosition, bodyPosition) > reviveRange)
        {
            return false;
        }

        RaycastHit2D wallHit = Physics2D.Linecast(doctorPosition, bodyPosition, wallsLayer);
        return wallHit.collider == null;
    }

    private void ResetReviveState()
    {
        activeReviveCoroutine = null;
        IsReviving = false;
        ReviveProgress = 0f;
    }
}
