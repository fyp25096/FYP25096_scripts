using UnityEngine;

public enum MovementType { WALK, JUMP, FALL, START }

/// <summary>
/// Storing the node together with the required movement type to reach the node.
/// </summary>
public class NeighbourInfo
{
    public GridNode node;
    public MovementType movementType;

    public NeighbourInfo(GridNode node, MovementType movementType)
    {
        this.node = node;
        this.movementType = movementType;
    }
}
