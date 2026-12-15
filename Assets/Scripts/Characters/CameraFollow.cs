using UnityEngine;

/// <summary>
/// Follows the human player while alive, or a living character in spectator mode when dead.
/// Automatically returns to the human player if revived.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Transform target;

    [Header("Follow Settings")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);
    [SerializeField] private float smoothSpeed = 10f;

    private Character spectatorTarget;

    private void LateUpdate()
    {
        Transform resolvedTarget = ResolveTarget();
        if (resolvedTarget == null)
        {
            return;
        }

        Vector3 desiredPosition = resolvedTarget.position + offset;
        desiredPosition.z = offset.z;

        if (smoothSpeed > 0f)
        {
            Vector3 nextPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
            nextPosition.z = offset.z;
            transform.position = nextPosition;
        }
        else
        {
            transform.position = desiredPosition;
        }
    }

    private Transform ResolveTarget()
    {
        if (gameManager != null && gameManager.HumanPlayer != null)
        {
            if (gameManager.HumanPlayer.IsAlive)
            {
                spectatorTarget = null;
                return gameManager.HumanPlayer.transform;
            }

            if (spectatorTarget == null || !spectatorTarget.IsAlive)
            {
                spectatorTarget = FindFirstLivingCharacter();
            }

            return spectatorTarget != null ? spectatorTarget.transform : null;
        }

        return target;
    }

    private Character FindFirstLivingCharacter()
    {
        if (gameManager == null || gameManager.Characters == null)
        {
            return null;
        }

        for (int i = 0; i < gameManager.Characters.Count; i++)
        {
            Character candidate = gameManager.Characters[i];
            if (candidate != null && candidate.IsAlive)
            {
                return candidate;
            }
        }

        return null;
    }
}
