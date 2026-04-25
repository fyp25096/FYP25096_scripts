using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// The manager for the grid system.
/// </summary>
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [SerializeField] private int width;
    [SerializeField] private int height;
    public float cellSize;

    [SerializeField] private LayerMask combinedLayerMask; // combining the below layermasks
    [SerializeField] private LayerMask buildingLayerMask;
    [SerializeField] private LayerMask obstacleLayerMask;

    private bool isBuilding;
    private bool isObstacle;
    private bool isWalkable; // not occupied && has building or terrain below

    [SerializeField] private Tilemap tilemap; // the tilemap for the terrain

    private GridNode[,] grid;

    private List<Vector2> jumpPoints = new();
    private const float gravity = 9.81f;

    public bool requireGridUpdate = false;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        InitGrid();
    }

    /// <summary>
    /// Initalize the grid.
    /// </summary>
    private void InitGrid()
    {
        grid = new GridNode[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                isBuilding = false;
                isObstacle = false;
                isWalkable = false;

                Vector2 worldPos = GridToWorldPosCenter(x, y);

                // Check if node is terrain
                Vector3Int gridPosition = tilemap.WorldToCell(worldPos);
                TileBase tile = tilemap.GetTile(gridPosition);
                bool isTerrain = tile != null;

                // Check if node is building or obstacle
                Collider2D hit = Physics2D.OverlapBox(worldPos, Vector2.one / 2f * 0.9f, 0f, combinedLayerMask);

                if (hit != null)
                {
                    if (((1 << hit.gameObject.layer) & buildingLayerMask) != 0)
                    {
                        isBuilding = true;
                    }
                    else if (((1 << hit.gameObject.layer) & obstacleLayerMask) != 0)
                    {
                        isObstacle = true;
                    }
                }
                // The node is not occupied
                else if (hit == null && !isTerrain)
                {
                    // Check if the node below this is ground (terrain or building)
                    if (y > 0 && (grid[x, y-1].isTerrain || grid[x, y - 1].isBuilding))
                    {
                        isWalkable = true;         
                    }
                }

                bool isEmpty = !(isObstacle || isTerrain || isBuilding);

                grid[x, y] = new GridNode(new Vector2Int(x, y), isBuilding, isObstacle, isWalkable, isTerrain, isEmpty);

                // Visualizing the grid lines
                //Debug.DrawLine(GridToWorldPos(x, y), GridToWorldPos(x, y + 1), Color.white, 1f);
                //Debug.DrawLine(GridToWorldPos(x, y), GridToWorldPos(x + 1, y), Color.white, 1f);
            }
        }
        //Debug.DrawLine(GridToWorldPos(0, height), GridToWorldPos(width, height), Color.white, 1f);
        //Debug.DrawLine(GridToWorldPos(width, 0), GridToWorldPos(width, height), Color.white, 1f);
    }

    /// <summary>
    /// Get the world position of the bottom left of the cell.
    /// </summary>
    /// <param name="x">The x coordinate of the cell.</param>
    /// <param name="y">The y coordinate of the cell.</param>
    /// <returns>The world position of the bottom left of the cell.</returns>
    public Vector2 GridToWorldPos(int x, int y)
    {
        return new Vector2(x, y) * cellSize;
    }

    /// <summary>
    /// Get the world position of the center of the cell.
    /// </summary>
    /// <param name="x">The x coordinate of the cell.</param>
    /// <param name="y">The y coordinate of the cell.</param>
    /// <returns>The world position of the center of the cell.</returns>
    public Vector2 GridToWorldPosCenter(int x, int y)
    {
        float xPos = x * cellSize + cellSize / 2f;
        float yPos = y * cellSize + cellSize / 2f;

        return new Vector2(xPos, yPos);
    }

    /// <summary>
    /// Convert grid position to world position.
    /// </summary>
    /// <param name="worldPos">The world position.</param>
    /// <returns>The grid position (x, y).</returns>
    public Vector2Int WorldToGridPos(Vector2 worldPos)
    {
        return new Vector2Int(Mathf.FloorToInt(worldPos.x / cellSize), Mathf.FloorToInt(worldPos.y / cellSize));
    }

    /// <summary>
    /// Get the corresponding node of the world position.
    /// </summary>
    /// <param name="worldPos">The world position.</param>
    /// <returns>The GridNode of the world position, null if the world position is not within the grid.</returns>
    public GridNode GetNodeFromWorld(Vector2 worldPos)
    {
        Vector2Int gridPos = WorldToGridPos(worldPos);
        if (IsInsideGrid(gridPos))
        {
            return grid[gridPos.x, gridPos.y];
        }

        return null;
    }

    /// <summary>
    /// Get the corresponding node of the grid position.
    /// </summary>
    /// <param name="gridPos">The grid position.</param>
    /// <returns>The GridNode of the grid position, null if the grid position is not within the grid.</returns>
    public GridNode GetNodeFromGrid(Vector2Int gridPos)
    {
        if (IsInsideGrid(gridPos))
        {
            return grid[gridPos.x, gridPos.y];
        }

        return null;
    }

    /// <summary>
    /// Check if the grid position is inside the grid.
    /// </summary>
    /// <param name="gridPos">The grid position.</param>
    /// <returns>A boolean. True if the grid position is inside the grid. Otherwise false.</returns>
    public bool IsInsideGrid(Vector2Int gridPos)
    {
        return gridPos.x >= 0 && gridPos.x < width && gridPos.y >= 0 && gridPos.y < height;
    }

    /// <summary>
    /// Get the neighbors of the node, reachable by walking, jumping, or falling.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <param name="characterHeight">The height of the character.</param>
    /// <param name="characterWidth">The width of the character.</param>
    /// <param name="jumpForce">The jump force of the character.</param>
    /// <param name="moveSpeed">The move speed of the character.</param>
    /// <param name="timeStep">The time step when simulating the jumping arc.</param>
    /// <param name="maxJumpTime">The maximum jump time of the character.</param>
    /// <param name="isFacingRight">Boolean indicating if the character is facing right.</param>
    /// <returns></returns>
    public List<NeighbourInfo> GetNeighbours(GridNode node, int characterHeight, int characterWidth, 
        float jumpForce, float moveSpeed, float timeStep, float maxJumpTime, bool isFacingRight)
    {
        List<NeighbourInfo> neighbours = new();

        int x = node.gridPos.x;
        int y = node.gridPos.y;

        /* Walking */

        int[] directions = { -1, 1 };

        foreach (int direction in directions)
        {
            if (IsInsideGrid(new Vector2Int(x + direction, y)))
            {
                GridNode n = grid[x + direction, y];
                if (n.isWalkable && CanFitVertically(characterHeight, GridToWorldPos(x + direction, y))) 
                {
                    neighbours.Add(new NeighbourInfo(n, MovementType.WALK));
                }
            }
        }

        /* Jumping */

        foreach (int direction in directions)
        {
            List<GridNode> visited = new();
            jumpPoints.Clear();

            float velocityX = moveSpeed * direction;
            float velocityY = jumpForce;

            Vector2 startPos = GridToWorldPosCenter(node.gridPos.x, node.gridPos.y);
            Vector2 pos = startPos;

            visited.Add(GetNodeFromWorld(startPos));

            for (float t = 0; t <= maxJumpTime; t += timeStep)
            {
                pos.x = startPos.x + t * velocityX;
                pos.y = startPos.y + t * velocityY - 0.5f * gravity * t * t;

                jumpPoints.Add(pos);

                GridNode testNode = GetNodeFromWorld(pos);

                if (testNode == null || !CanFit(characterWidth, characterHeight, pos, isFacingRight)) { break; } 

                if (!visited.Contains(testNode) && testNode.isWalkable)   
                {
                    neighbours.Add(new NeighbourInfo(testNode, MovementType.JUMP));
                    visited.Add(testNode);

                    break;
                }
            }
        }

        /* Falling */

        // consider both directions
        int[] fallXs = { -characterWidth, characterWidth };

        foreach (int fallX in fallXs)
        {
            int sign = (int) Mathf.Sign(fallX);
            int[] Xoffsets = new int[characterWidth];

            // consider all blocks on each side (to account for character width)
            for (int i = sign; Mathf.Abs(i) <= Mathf.Abs(fallX); i += sign)
            {
                Xoffsets[Mathf.Abs(i) - 1] = i;
            }

            bool canFall = true;

            // on the same y level
            foreach (int Xoffset in Xoffsets)
            {
                int newX = x + Xoffset;

                if (IsInsideGrid(new Vector2Int(newX, y)))
                {
                    GridNode fallNode = grid[newX, y];

                    if (fallNode.isWalkable || !CanFitVertically(characterHeight, GridToWorldPos(newX, y)))
                    {
                        canFall = false;
                    }
                }
                else
                {
                    canFall = false;
                }
            }

            if (!canFall) { continue; }

            bool groundFound = false;

            // check which y level can be landed on
            int newY = y - 1;

            while (newY > 0 && !groundFound) {

                for (int i = Xoffsets.Length - 1; i >= 0; i--) 
                {
                    int newX = x + Xoffsets[i];

                    if (IsInsideGrid(new Vector2Int(newX, newY)) && grid[newX, newY].isWalkable) {
                        groundFound = true;
                        neighbours.Add(new NeighbourInfo(grid[x + Xoffsets[i], newY], MovementType.FALL));
                        break;
                    }
                }

                newY--;
            }
        }

        return neighbours;
    }

    /// <summary>
    /// Check if the character can fit vertically in the world position.
    /// </summary>
    /// <param name="characterHeight">The height of the character.</param>
    /// <param name="worldPos">The world position.</param>
    /// <returns>A boolean. True if the character can fit. Otherwise false.</returns>
    public bool CanFitVertically(int characterHeight, Vector2 worldPos) 
    {
        Vector2Int nodePos = WorldToGridPos(worldPos);
        for (int y = 0; y < characterHeight; y++)
        {
            if (nodePos.y + y < height && !grid[nodePos.x, nodePos.y + y].isEmpty) 
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Check if the character can fit both vertically and horizontally in the world position.
    /// </summary>
    /// <param name="characterWidth">The width of the character.</param>
    /// <param name="characterHeight">The height of the character.</param>
    /// <param name="worldPos">The world position.</param>
    /// <param name="isFacingRight">A boolean indicating whether the character is facing right.</param>
    /// <returns>A boolean. True if the character can fit. Otherwise false.</returns>
    public bool CanFit(int characterWidth, int characterHeight, Vector2 worldPos, bool isFacingRight)
    {
        Vector2Int nodePos = WorldToGridPos(worldPos);

        int expandDirection = isFacingRight ? -1 : 1;

        int maxX = isFacingRight ? nodePos.x : nodePos.x + characterWidth - 1;
        int minX = maxX - characterWidth + 1;

        int maxY = nodePos.y + characterHeight - 1;
        int minY = nodePos.y;

        for (int y = maxY; y >= minY; y--)
        {
            for (int x = maxX; x >= minX; x--)
            {
                if (!IsInsideGrid(new Vector2Int(x, y))) { return false; }

                GridNode node = grid[x, y];
                if (!node.isEmpty)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Pass in the gridPos of the bottom left of the building. Rebuild the grid occupied by the building.
    /// </summary>
    /// <param name="gridPos">The gridPos of the bottom left of the building.</param>
    /// <param name="buildingWidth">The width of the building.</param>
    /// <param name="buildingHeight">The height of the building.</param>
    public void RebuildGrid(Vector2Int gridPos, float buildingWidth, float buildingHeight) 
    {
        for (int x = 0; x < buildingWidth; x++)
        {
            for (int y = 0; y < buildingHeight + 1; y++)
            {
                int nodeX = x + gridPos.x;
                int nodeY = y + gridPos.y;

                if (!IsInsideGrid(new Vector2Int(nodeX, nodeY))) { continue; }

                isBuilding = false;
                isObstacle = false;
                isWalkable = false;

                Vector2 worldPos = GridToWorldPosCenter(nodeX, nodeY);

                // Check if node is terrain
                Vector3Int gridPosition = tilemap.WorldToCell(worldPos);
                TileBase tile = tilemap.GetTile(gridPosition);
                bool isTerrain = tile != null;

                // Check if node is building or obstacle
                Collider2D hit = Physics2D.OverlapBox(worldPos, Vector2.one / 2f * 0.9f, 0f, combinedLayerMask);

                if (hit != null)
                {
                    if (((1 << hit.gameObject.layer) & buildingLayerMask) != 0)
                    {
                        isBuilding = true;
                    }
                    else if (((1 << hit.gameObject.layer) & obstacleLayerMask) != 0)
                    {
                        isObstacle = true;
                    }
                }
                // The node is not occupied
                else if (hit == null && !isTerrain)
                {
                    // Check if the node below this is ground (terrain or building)
                    if (nodeY > 0 && (grid[nodeX, nodeY - 1].isTerrain || grid[nodeX, nodeY - 1].isBuilding))
                    {
                        isWalkable = true;
                    }
                }

                bool isEmpty = !(isObstacle || isTerrain || isBuilding);

                GridNode currNode = grid[nodeX, nodeY];
                currNode.isBuilding = isBuilding;
                currNode.isObstacle = isObstacle;
                currNode.isWalkable = isWalkable;
                currNode.isTerrain = isTerrain;
                currNode.isEmpty = isEmpty;
            }
        }

        StartCoroutine(ResetRequireGridUpdate());
    }

    // Tell the behavior graph classes that the grid has been updated.
    private IEnumerator ResetRequireGridUpdate()
    {
        yield return new WaitForSeconds(0.001f);
        requireGridUpdate = false;
    }

    // For debugging
    /*private void OnDrawGizmos()
    {
        
        if (grid == null) return;

        //List<NeighbourInfo> neighbours = GetNeighbours(grid[40, 6], 3, 2, 5.8f, 2.8f, 0.05f, 2, false);  
        List<NeighbourInfo> neighbours = GetNeighbours(grid[40, 6], 3, 2, 5f, 1.6f, 0.075f, 2, false);

        Gizmos.color = Color.yellow;
        Gizmos.DrawCube(GridToWorldPosCenter(40, 6), Vector2.one / 2f * 0.9f);

        // Show the neighbors
        foreach (NeighbourInfo info in neighbours)
        {
            Vector2 worldPosCenter = GridToWorldPosCenter(info.node.gridPos.x, info.node.gridPos.y);

            float sizeMultiplier = 1f;

            if (info.movementType == MovementType.WALK)
            {
                Gizmos.color = Color.red;
                sizeMultiplier = 0.7f;
            }
            else if (info.movementType == MovementType.JUMP)
            {
                Gizmos.color = Color.green;
                sizeMultiplier = 0.8f;
            }
            else if (info.movementType == MovementType.FALL)
            {
                Gizmos.color = Color.dodgerBlue;
                sizeMultiplier = 0.9f;
            }

            Gizmos.DrawWireCube(worldPosCenter, Vector2.one / 2f * sizeMultiplier);   
        }

        // Show the jumping arc
        Debug.Log("Jumping: " + jumpPoints.Count);
        for (int i = 0; i < jumpPoints.Count - 1; i++)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(jumpPoints[i], jumpPoints[i + 1]);
        }

        for (int i = 0; i < jumpPoints.Count; i++)
        {
            Debug.DrawRay(jumpPoints[i], Vector3.up * 0.1f, Color.white);
        }

        // Show the whole grid
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GridNode node = grid[x, y];
                if (node == null) continue;

                bool isEmpty = !(node.isObstacle || node.isTerrain || node.isBuilding);

                Gizmos.color = node.isWalkable ? new Color(0, 1, 0, 0.5f) : new Color(1, 0, 0, 0.5f);    //node.isBuilding
                Gizmos.DrawCube(GridToWorldPosCenter(x, y), Vector2.one / 2f * 0.9f);
            }
        }
    }*/

    /// <summary>
    /// Reset the grid for ML-Agent training.
    /// </summary>
    public void ResetGridForML()
    {
        grid = new GridNode[width, height];
        for (int x = 0; x < 50; x++)
        {
            for (int y = 0; y < height; y++)
            {
                isBuilding = false;
                isObstacle = false;
                isWalkable = false;

                Vector2 worldPos = GridToWorldPosCenter(x, y);

                // Check if node is terrain
                Vector3Int gridPosition = tilemap.WorldToCell(worldPos);
                TileBase tile = tilemap.GetTile(gridPosition);
                bool isTerrain = tile != null;

                if (!isTerrain)
                {
                    // Check if the node below this is ground (terrain or building)
                    if (y > 0 && (grid[x, y - 1].isTerrain))
                    {
                        isWalkable = true;
                    }
                }

                bool isEmpty = !(isObstacle || isTerrain || isBuilding);

                grid[x, y] = new GridNode(new Vector2Int(x, y), isBuilding, isObstacle, isWalkable, isTerrain, isEmpty);
            }
        }
    }
}
