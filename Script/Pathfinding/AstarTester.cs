using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// For visualizing and debugging the Astar algorithm.
/// </summary>
public class AstarTester : MonoBehaviour
{
    public Transform source;
    public Transform target;
    public AstarPathfinding astar;
    private List<NeighbourInfo> path;

    private int sourceX = -1;
    private int sourceY = -1;

    private int targetX = -1;
    private int targetY = -1;

    void Update()
    {
        path = astar.FindPath(source.position, target.position);
        //path = astar.FindPartialPath(source.position, target.position);

        sourceX = GridManager.Instance.WorldToGridPos(source.position).x;
        sourceY = GridManager.Instance.WorldToGridPos(source.position).y;

        targetX = GridManager.Instance.WorldToGridPos(target.transform.position).x;
        targetY = GridManager.Instance.WorldToGridPos(target.transform.position).y;

        if (path != null)
        {
            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int gridPos1 = path[i].node.gridPos;
                if (i != path.Count - 1)
                {
                    Vector2Int gridPos2 = path[i + 1].node.gridPos;

                    Debug.DrawLine(
                        GridManager.Instance.GridToWorldPosCenter(gridPos1.x, gridPos1.y),
                        GridManager.Instance.GridToWorldPosCenter(gridPos2.x, gridPos2.y),
                        Color.green,
                        0.5f
                    );
                }
                
                MovementType movement = path[i].movementType;
                Color color = Color.white;

                if (movement == MovementType.WALK)
                {
                    color = Color.red;
                }
                else if (movement == MovementType.FALL)
                {
                    color = Color.blue;
                }
                else if (movement == MovementType.JUMP)
                {
                    color = Color.green;
                }

                Debug.DrawRay(GridManager.Instance.GridToWorldPosCenter(gridPos1.x, gridPos1.y), Vector3.up * 0.1f, color);
            }
        }
        else
        {
            Debug.Log("ASTAR: No path found");
        }
    }

    private void OnDrawGizmos()
    {
        if (sourceX != -1 && sourceY != -1)
        {
            Gizmos.color = Color.purple;
            Gizmos.DrawWireCube(GridManager.Instance.GridToWorldPosCenter(sourceX, sourceY), Vector2.one / 2f * 0.9f);
        }

        if (targetX != -1 && targetY != -1)
        {
            Gizmos.color = Color.pink;
            Gizmos.DrawWireCube(GridManager.Instance.GridToWorldPosCenter(targetX, targetY), Vector2.one / 2f * 0.9f);
        }

        //Debug.DrawRay(source.transform.position, Vector3.down * 1.2f, Color.white);
    }
}
