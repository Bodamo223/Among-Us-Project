using UnityEngine;

/// <summary>
/// Defines a task station's type, interaction point, and interaction range in a level scene.
/// </summary>
public class TaskLocation : MonoBehaviour
{
    [SerializeField] private TaskType taskType;
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private float interactionRange = GameConstants.ActionRange;

    public TaskType TaskType => taskType;
    public Vector3 Position => interactionPoint != null ? interactionPoint.position : transform.position;

    private void Awake()
    {
        if (interactionPoint == null)
        {
            interactionPoint = transform;
        }
    }

    public bool IsInRange(Vector3 actorPosition)
    {
        return Vector2.Distance(actorPosition, Position) <= interactionRange;
    }
}
