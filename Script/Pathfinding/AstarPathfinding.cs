using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A-star pathfinding algorithm for enemies. 
/// Specify characterHeight, characterWidth, jumpForce, moveSpeed, and maxJumpTime to fit different enemies.
/// </summary>
public class AstarPathfinding : MonoBehaviour
{
    [SerializeField] private Transform enemyTransform;

    public int maxJumpHeight; // for actions in behavior graph

    public int characterHeight;
    public int characterWidth;
    public float jumpForce;
    public float moveSpeed;
    public float maxJumpTime;
    [SerializeField] private float timeStep; // time step for simulating the jumping arc

    const float WALK_MOVEMENT_COST = 1f;
    const float JUMP_MOVEMENT_COST = 10f;  
    const float FALL_MOVEMENT_COST = 1.4f;

    public int terminateStep;
    private int steps = 0;

    private List<GridNode> openList; // nodes to be explored
    private HashSet<GridNode> closedList; // nodes already explored

    /// <summary>
    /// Finds the full path from the start to the target.
    /// </summary>
    /// <param name="startWorldPos">The starting world position.</param>
    /// <param name="targetWorldPos">The target world position.</param>
    /// <returns>The full path to the target, or null if no full path is available.</returns>
    public List<NeighbourInfo> FindPath(Vector2 startWorldPos, Vector2 targetWorldPos)
    {
        steps = 0;

        GridNode startNode = GridManager.Instance.GetNodeFromWorld(startWorldPos);
        GridNode targetNode = GridManager.Instance.GetNodeFromWorld(targetWorldPos);

        Vector2Int targetNodeGridPos = GridManager.Instance.WorldToGridPos(targetWorldPos);

        // If player is in the air
        while (targetNode != null && !targetNode.isWalkable && GridManager.Instance.IsInsideGrid(targetNodeGridPos))
        {
            targetNodeGridPos.y -= 1;
            targetNode = GridManager.Instance.GetNodeFromGrid(targetNodeGridPos);
        }

        if (startNode == null || targetNode == null || !targetNode.isEmpty)
        {
            return null;
        }

        openList = new List<GridNode>();
        closedList = new HashSet<GridNode>();
        
        // Store the movement type required to reach the node
        Dictionary<GridNode, MovementType> movementFromParent = new();

        openList.Add(startNode);

        startNode.gCost = 0;
        startNode.hCost = CalculateDistance(startNode, targetNode);
        startNode.parentNode = null;

        bool isFacingRight = enemyTransform.rotation.y == 0f;

        while (openList.Count > 0)
        {
            steps++;
            if (steps >= terminateStep)
            {
                return null;
            }

            GridNode currentNode = GetLowestFCostNode(openList);

            if (currentNode == targetNode)
            {
                return ReconstructPath(targetNode, movementFromParent);
            }

            openList.Remove(currentNode);
            closedList.Add(currentNode);

            // Consider all neighbors of the current node
            foreach (NeighbourInfo neighbour 
                in GridManager.Instance.GetNeighbours(currentNode, characterHeight, characterWidth,
                    jumpForce, moveSpeed, timeStep, maxJumpTime, isFacingRight))
            {

                if (closedList.Contains(neighbour.node)) { continue; }

                float movementCost = GetMovementCost(neighbour.movementType);

                // distance from start to neighbour through current
                float tentativeGcost = currentNode.gCost + movementCost; 

                bool inOpenList = openList.Contains(neighbour.node);

                if (tentativeGcost < neighbour.node.gCost || !inOpenList) 
                {
                    neighbour.node.parentNode = currentNode;
                    neighbour.node.gCost = tentativeGcost;
                    neighbour.node.hCost = CalculateDistance(neighbour.node, targetNode);

                    if (!inOpenList)
                    {
                        openList.Add(neighbour.node);
                    }

                    // Override jump with fall and jump with walk (lower costs required to reach)
                    if (!movementFromParent.ContainsKey(neighbour.node) || 
                        (movementFromParent[neighbour.node] == MovementType.JUMP && neighbour.movementType == MovementType.FALL) ||
                        (movementFromParent[neighbour.node] == MovementType.JUMP && neighbour.movementType == MovementType.WALK))
                    {
                        movementFromParent[neighbour.node] = neighbour.movementType;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the full or partial path from the start to the target.
    /// </summary>
    /// <param name="startWorldPos">The starting world position.</param>
    /// <param name="targetWorldPos">The target world position.</param>
    /// <returns>The full path to the target, or the partial path if no full path is available.</returns>
    public List<NeighbourInfo> FindPartialPath(Vector2 startWorldPos, Vector2 targetWorldPos)
    {
        steps = 0;

        GridNode startNode = GridManager.Instance.GetNodeFromWorld(startWorldPos);
        GridNode targetNode = GridManager.Instance.GetNodeFromWorld(targetWorldPos);

        Vector2Int targetNodeGridPos = GridManager.Instance.WorldToGridPos(targetWorldPos);

        // If player is in the air
        while (targetNode != null && !targetNode.isWalkable && GridManager.Instance.IsInsideGrid(targetNodeGridPos))
        {
            targetNodeGridPos.y -= 1;
            targetNode = GridManager.Instance.GetNodeFromGrid(targetNodeGridPos);
        }

        if (startNode == null || targetNode == null || !targetNode.isEmpty)
        {
            return null;
        }

        openList = new List<GridNode>();
        closedList = new HashSet<GridNode>();

        // Store the movement type required to reach the node
        Dictionary<GridNode, MovementType> movementFromParent = new();

        openList.Add(startNode);

        startNode.gCost = 0;
        startNode.hCost = CalculateDistance(startNode, targetNode);
        startNode.parentNode = null;

        // Keep track of the best node for returning the partial path
        GridNode bestNode = startNode;

        bool isFacingRight = enemyTransform.rotation.y == 0f;

        while (openList.Count > 0)
        {
            steps++;
            if (steps >= terminateStep)
            {
                return ReconstructPath(bestNode, movementFromParent);
            }

            GridNode currentNode = GetLowestFCostNode(openList);

            if (IsBetterNode(currentNode, bestNode))
            {
                bestNode = currentNode;
            }

            if (currentNode == targetNode)
            {
                return ReconstructPath(targetNode, movementFromParent);
            }

            openList.Remove(currentNode);
            closedList.Add(currentNode);

            // Consider all neighbors of the current node
            foreach (NeighbourInfo neighbour
                in GridManager.Instance.GetNeighbours(currentNode, characterHeight, characterWidth,
                    jumpForce, moveSpeed, timeStep, maxJumpTime, isFacingRight))
            {

                if (closedList.Contains(neighbour.node)) { continue; }

                float movementCost = GetMovementCost(neighbour.movementType);

                // distance from start to neighbour through current
                float tentativeGcost = currentNode.gCost + movementCost;

                bool inOpenList = openList.Contains(neighbour.node);

                if (tentativeGcost < neighbour.node.gCost || !inOpenList)
                {
                    neighbour.node.parentNode = currentNode;
                    neighbour.node.gCost = tentativeGcost;
                    neighbour.node.hCost = CalculateDistance(neighbour.node, targetNode);

                    if (!inOpenList)
                    {
                        openList.Add(neighbour.node);
                    }

                    // Override jump with fall and jump with walk (lower costs required to reach)
                    if (!movementFromParent.ContainsKey(neighbour.node) ||
                        (movementFromParent[neighbour.node] == MovementType.JUMP && neighbour.movementType == MovementType.FALL) ||
                        (movementFromParent[neighbour.node] == MovementType.JUMP && neighbour.movementType == MovementType.WALK))
                    {
                        movementFromParent[neighbour.node] = neighbour.movementType;
                    }
                }
            }
        }

        return ReconstructPath(bestNode, movementFromParent);
    }

    /// <summary>
    /// Calculates the Manhattan distance from a node to another node.
    /// </summary>
    /// <param name="node1">The start node.</param>
    /// <param name="node2">The target node.</param>
    /// <returns>The Manhattan distance between two nodes.</returns>
    private float CalculateDistance(GridNode node1, GridNode node2)
    {
        int xDistance = Mathf.Abs(node1.gridPos.x - node2.gridPos.x);
        int yDistance = Mathf.Abs(node1.gridPos.y - node2.gridPos.y);

        float minCost = Mathf.Min(WALK_MOVEMENT_COST, JUMP_MOVEMENT_COST, FALL_MOVEMENT_COST);

        return (xDistance + yDistance) * minCost;
    }

    /// <summary>
    /// Gets the movement cost of the movement type.
    /// </summary>
    /// <param name="type">The movement type.</param>
    /// <returns>The movement cost.</returns>
    private float GetMovementCost(MovementType type)
    {
        return type switch
        {
            MovementType.WALK => WALK_MOVEMENT_COST,
            MovementType.JUMP => JUMP_MOVEMENT_COST,
            MovementType.FALL => FALL_MOVEMENT_COST,
            _ => 1f
        };
    }

    /// <summary>
    /// Gets the node with the lowest fCost from the list.
    /// </summary>
    /// <param name="nodes">The list of nodes.</param>
    /// <returns>The node with the lowest fCost.</returns>
    private GridNode GetLowestFCostNode(List<GridNode> nodes) 
    {
        GridNode lowestFCostNode = nodes[0];
        for (int i = 1; i < nodes.Count; i++)
        {
            GridNode currNode = nodes[i];

            if (currNode.fCost < lowestFCostNode.fCost ||
                (currNode.fCost == lowestFCostNode.fCost && currNode.hCost < lowestFCostNode.hCost))
            {
                lowestFCostNode = currNode;
            }
        }
        return lowestFCostNode;
    }

    /// <summary>
    /// Reconstruct the path backwards from the last node.
    /// </summary>
    /// <param name="endNode">The last node of the path.</param>
    /// <param name="movementFromParent">The dictionary storing the movement types required the reach the nodes.</param>
    /// <returns>The path which ends at the endNode.</returns>
    private List<NeighbourInfo> ReconstructPath(GridNode endNode, Dictionary<GridNode, MovementType> movementFromParent)
    {
        List<NeighbourInfo> path = new();
        GridNode currNode = endNode;

        while (currNode != null)
        {
            MovementType movementType = movementFromParent.ContainsKey(currNode) ? movementFromParent[currNode] : MovementType.WALK;

            path.Add(new NeighbourInfo(currNode, movementType));
            currNode = currNode.parentNode;
        }

        path.Reverse();
        return path;
    }

    /// <summary>
    /// Compares the nodes to check if the current node is better than the best node.
    /// </summary>
    /// <param name="currNode">The current node.</param>
    /// <param name="bestNode">The best node found.</param>
    /// <returns>A boolean. True if the current node is a better node than the best node. Otherwise false.</returns>
    private bool IsBetterNode(GridNode currNode, GridNode bestNode)
    {
        if (currNode.hCost != bestNode.hCost) return currNode.hCost < bestNode.hCost;
        if (currNode.fCost != bestNode.fCost) return currNode.fCost < bestNode.fCost;
        return currNode.gCost < bestNode.gCost;
    }
}
