using UnityEngine;

/// <summary>
/// Represents a node within the grid.
/// </summary>
public class GridNode
{
    public Vector2Int gridPos;

    public bool isBuilding;
    public bool isObstacle;
    public bool isWalkable;
    public bool isTerrain;
    public bool isEmpty;

    public float gCost; // cost from start node to this
    public float hCost; // estimated cost to reach goal from this
    public float fCost => gCost + hCost;

    public GridNode parentNode;

    public GridNode(Vector2Int gridPos, bool isBuilding, bool isObstacle, bool isWalkable, bool isTerrain, bool isEmpty)
    {
        this.gridPos = gridPos;
        this.isBuilding = isBuilding;
        this.isObstacle = isObstacle;
        this.isWalkable = isWalkable;
        this.isTerrain = isTerrain;
        this.isEmpty = isEmpty;
    }
}
