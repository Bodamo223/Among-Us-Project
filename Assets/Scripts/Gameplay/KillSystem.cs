using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Validates and executes Impostor kills, ticks kill cooldowns, and tracks active dead bodies.
/// </summary>
public class KillSystem : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TaskManager taskManager;
    [SerializeField] private MeetingManager meetingManager;
    [SerializeField] private AudioManager audioManager;

    [Header("Dead Body Spawning")]
    [SerializeField] private GameObject deadBodyPrefab;
    [SerializeField] private Transform deadBodiesParent;

    [Header("Kill Validation")]
    [SerializeField] private LayerMask wallsLayer;
    [SerializeField] private float killRange = GameConstants.ActionRange;

    private readonly List<DeadBody> activeBodies = new List<DeadBody>();

    public IReadOnlyList<DeadBody> ActiveBodies => activeBodies;

    private void Update()
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return;
        }

        List<Character> characters = gameManager.Characters;
        if (characters == null)
        {
            return;
        }

        for (int i = 0; i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character != null && character.IsAlive && character.Role == Role.Impostor)
            {
                character.TickKillCooldown(Time.deltaTime);
            }
        }
    }

    public Character FindNearestEligibleTarget(Character attacker)
    {
        if (gameManager == null || gameManager.State != GameState.Playing || gameManager.IsPaused)
        {
            return null;
        }

        if (attacker == null || !attacker.IsAlive || attacker.Role != Role.Impostor || attacker.KillCooldownRemaining > 0f)
        {
            return null;
        }

        List<Character> characters = gameManager.Characters;
        if (characters == null)
        {
            return null;
        }

        Character nearestTarget = null;
        float nearestDistance = float.MaxValue;
        Vector2 attackerPosition = attacker.transform.position;

        for (int i = 0; i < characters.Count; i++)
        {
            Character candidate = characters[i];
            if (candidate == null || !candidate.IsAlive || candidate.Team != Team.Crewmates)
            {
                continue;
            }

            Vector2 candidatePosition = candidate.transform.position;
            float distance = Vector2.Distance(attackerPosition, candidatePosition);
            if (distance > killRange || distance >= nearestDistance)
            {
                continue;
            }

            RaycastHit2D wallHit = Physics2D.Linecast(attackerPosition, candidatePosition, wallsLayer);
            if (wallHit.collider != null)
            {
                continue;
            }

            nearestDistance = distance;
            nearestTarget = candidate;
        }

        return nearestTarget;
    }

    public bool TryKill(Character attacker)
    {
        Character target = FindNearestEligibleTarget(attacker);
        if (target == null)
        {
            return false;
        }

        target.MarkKilled();

        if (target.IsHuman && taskManager != null)
        {
            taskManager.CloseActiveTaskPanel();
        }

        if (audioManager != null)
        {
            audioManager.PlayKillSFX();
        }

        if (deadBodyPrefab != null)
        {
            GameObject bodyObject = Instantiate(deadBodyPrefab, target.transform.position, Quaternion.identity, deadBodiesParent);
            DeadBody deadBody = bodyObject.GetComponent<DeadBody>();
            if (deadBody != null)
            {
                deadBody.Initialize(target);
                activeBodies.Add(deadBody);
            }

            if (meetingManager != null)
            {
                meetingManager.RegisterDeadBody(bodyObject);
            }
        }

        float cooldown = gameManager.CurrentLevelSettings != null
            ? gameManager.CurrentLevelSettings.KillCooldown
            : 30f;
        attacker.SetKillCooldown(cooldown);

        int completed = gameManager.CompletedTasks;
        int required = gameManager.RequiredTasks;
        if (taskManager != null)
        {
            taskManager.CalculateProgress(gameManager.Characters, out completed, out required);
        }

        gameManager.OnCharacterKilled(attacker, target, completed, required);
        return true;
    }

    public void RemoveBody(DeadBody body)
    {
        if (body == null)
        {
            return;
        }

        activeBodies.Remove(body);
        Destroy(body.gameObject);
    }

    public List<GameObject> GetActiveBodyObjects()
    {
        List<GameObject> list = new List<GameObject>();
        for (int i = 0; i < activeBodies.Count; i++)
        {
            if (activeBodies[i] != null)
            {
                list.Add(activeBodies[i].gameObject);
            }
        }

        return list;
    }

    public void ClearAllBodies()
    {
        for (int i = 0; i < activeBodies.Count; i++)
        {
            if (activeBodies[i] != null)
            {
                Destroy(activeBodies[i].gameObject);
            }
        }

        activeBodies.Clear();
    }
}
