using UnityEngine;

/// <summary>
/// Defines the emergency meeting button location and interaction range in the Central Hall.
/// </summary>
public class EmergencyButton : MonoBehaviour
{
    [SerializeField] private Transform buttonPoint;
    [SerializeField] private float interactionRange = GameConstants.ActionRange;

    public Vector3 Position => buttonPoint != null ? buttonPoint.position : transform.position;
    public float InteractionRange => interactionRange;

    private void Awake()
    {
        if (buttonPoint == null)
        {
            buttonPoint = transform;
        }
    }

    public bool IsInRange(Vector3 actorPosition)
    {
        return Vector2.Distance(actorPosition, Position) <= interactionRange;
    }
}
