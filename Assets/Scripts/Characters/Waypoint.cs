using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple navigation waypoint for room, corridor, and Central Hall traversal.
/// Stores an ordered path from the Central Hall so bots can walk safely without clipping walls.
/// </summary>
public class Waypoint : MonoBehaviour
{
    [Header("Waypoint Identity")]
    [SerializeField] private string roomName;
    [SerializeField] private bool isHallPoint;

    [Header("Ordered Path From Central Hall")]
    [SerializeField] private Waypoint[] orderedPathFromHall;

    public string RoomName => roomName;
    public bool IsHallPoint => isHallPoint;
    public Vector3 Position => transform.position;
    public Waypoint[] OrderedPathFromHall => orderedPathFromHall;

    /// <summary>
    /// Builds an ordered list of world positions from the Central Hall to this waypoint.
    /// </summary>
    public List<Vector3> BuildPathToThisFromHall()
    {
        List<Vector3> path = new List<Vector3>();
        Waypoint lastAdded = null;

        if (orderedPathFromHall != null)
        {
            for (int i = 0; i < orderedPathFromHall.Length; i++)
            {
                Waypoint step = orderedPathFromHall[i];
                if (step == null)
                {
                    continue;
                }

                path.Add(step.Position);
                lastAdded = step;
            }
        }

        if (lastAdded != this)
        {
            path.Add(Position);
        }

        return path;
    }

    /// <summary>
    /// Builds an ordered list of world positions from this waypoint back to the Central Hall.
    /// </summary>
    public List<Vector3> BuildReversePathToHall()
    {
        List<Vector3> forwardPath = BuildPathToThisFromHall();
        forwardPath.Reverse();
        return forwardPath;
    }
}
