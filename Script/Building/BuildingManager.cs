using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

/// <summary>
/// The manager for the building mechanics of the player.
/// </summary>
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }

    [SerializeField] private List<Building_ScriptableObject> buildings;
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private LayerMask buildingLayerMask;

    public float buildingColliderOffset;
    public float previewColorTransparency;

    private Building_ScriptableObject currBuilding;
    private GameObject buildingPreview;
    private Vector3 buildingPos;
    private int currBuildingIndex = 0;
    private bool isBuildingOverlapping;
    private bool isTerrain;
    private Vector3 size;

    private PlayerController playerControllerInstance;
    private GridManager gridManagerInstance;

    [SerializeField] private Transform BuildingContainer;


    void Awake()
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
    }

    private void Start()
    {
        playerControllerInstance = PlayerController.Instance;
        gridManagerInstance = GridManager.Instance;
    }

    void Update()
    {
        if (playerControllerInstance.isBuilding)
        {
            ShowBuildingInterface();
        }
    }

    private void ShowBuildingInterface()
    {
        currBuilding = buildings[currBuildingIndex];

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, Camera.main.nearClipPlane));

        float gridSize = 0.5f;

        float alignedX = Mathf.Floor(mouseWorldPos.x / gridSize) * gridSize;
        float alignedY = Mathf.Floor(mouseWorldPos.y / gridSize) * gridSize;

        float centerX = alignedX + (currBuilding.width * gridSize) / 2f;
        float centerY = alignedY + (currBuilding.height * gridSize) / 2f;

        buildingPos = new(centerX, centerY, 0);

        if (buildingPreview == null)
        {
            buildingPreview = Instantiate(currBuilding.buildingPrefab);
        }
        buildingPreview.transform.position = buildingPos;

        SpriteRenderer sr = buildingPreview.GetComponent<SpriteRenderer>();
        sr.sortingLayerName = "BuildingPreview";

        // Check if buildingPreview is colliding with the terrain tilemap
        Vector3Int gridPosition = tilemap.WorldToCell(mouseWorldPos);
        TileBase tile = tilemap.GetTile(gridPosition);
        isTerrain = tile != null;

        // Check if buildingPreview is colliding with other gameobjects
        Collider2D buildingCollider = buildingPreview.GetComponent<Collider2D>();
        size = new(currBuilding.width / 2.0f - buildingColliderOffset, currBuilding.height / 2.0f - buildingColliderOffset, 0);
        isBuildingOverlapping = Physics2D.OverlapBox(buildingCollider.bounds.center, size, 0f, buildingLayerMask);

        // Adjust building preview color based on whether the building can be placed
        SpriteRenderer buildingRenderer = buildingPreview.GetComponent<SpriteRenderer>();

        if (isTerrain || isBuildingOverlapping)
        {
            buildingRenderer.color = new Color(1f, 0f, 0f, previewColorTransparency);
        }
        else
        {
            buildingRenderer.color = new Color(0f, 1f, 0f, previewColorTransparency);
        }
    }

    /// <summary>
    /// Instantiate the building and update the grid.
    /// </summary>
    public void PerformBuild()
    {
        if (isTerrain || isBuildingOverlapping)
        {
            return;
        }

        GameObject builtInstance = Instantiate(currBuilding.buildingPrefab, buildingPos, Quaternion.identity);
        builtInstance.transform.SetParent(BuildingContainer);
        builtInstance.GetComponent<Collider2D>().enabled = true;
        builtInstance.GetComponent<BuildingHealth>().enabled = true;

        gridManagerInstance.requireGridUpdate = true;

        Vector3 bottomLeftBuildingPos = new(buildingPos.x - 0.1f, buildingPos.y - 0.1f, buildingPos.z);
        gridManagerInstance.RebuildGrid(gridManagerInstance.WorldToGridPos(bottomLeftBuildingPos), currBuilding.width, currBuilding.height);
    }

    /// <summary>
    /// Exit the build mode.
    /// </summary>
    public void ExitBuildMode()
    {
        if (buildingPreview != null)
        {
            Destroy(buildingPreview);
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        playerControllerInstance.isBuilding = false;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    /// <summary>
    /// Cycle around the available buildings.
    /// </summary>
    /// <param name="direction">The direction of cycling.</param>
    public void CycleBuildings(int direction)
    {
        if (!playerControllerInstance.isBuilding)
        {
            return;
        }

        currBuildingIndex += direction;
        if (currBuildingIndex < 0)
        {
            currBuildingIndex = buildings.Count - 1;
        }
        else if (currBuildingIndex > buildings.Count - 1)
        {
            currBuildingIndex = 0;
        }

        if (buildingPreview != null)
        {
            Destroy(buildingPreview);
        }
        buildingPreview = Instantiate(buildings[currBuildingIndex].buildingPrefab);
    }

    /// <summary>
    /// Perform build for ML-Agent decision.
    /// </summary>
    /// <param name="x">The chosen x position.</param>
    /// <param name="y">The chosen y position.</param>
    /// <returns>A boolean indicating whether the build is successful.</returns>
    public bool MLPerformBuild(int x, int y)
    {
        if (!GridManager.Instance.IsInsideGrid(new Vector2Int(x, y)))
        {
            return false;
        }
        currBuilding = buildings[currBuildingIndex];
        float gridSize = 0.5f;

        float centerX = (x * gridSize) + (currBuilding.width * gridSize) / 2f;
        float centerY = (y * gridSize) + (currBuilding.height * gridSize) / 2f;
        Vector3 targetPos = new(centerX, centerY, 0);

        Vector3Int gridPosition = tilemap.WorldToCell(targetPos);
        TileBase tile = tilemap.GetTile(gridPosition);
        isTerrain = tile != null;
        if (isTerrain)
        {
            return false;
        }

        size = new(currBuilding.width / 2.0f - buildingColliderOffset, currBuilding.height / 2.0f - buildingColliderOffset, 0);
        isBuildingOverlapping = Physics2D.OverlapBox(targetPos, size, 0f);
        if (isBuildingOverlapping)
        {
            return false;
        }

        GameObject builtInstance = Instantiate(currBuilding.buildingPrefab, targetPos, Quaternion.identity);
        builtInstance.transform.SetParent(BuildingContainer);
        builtInstance.GetComponent<Collider2D>().enabled = true;
        builtInstance.GetComponent<BuildingHealth>().enabled = true;

        gridManagerInstance.requireGridUpdate = true;

        Vector3 bottomLeftBuildingPos = new(targetPos.x - 0.1f, targetPos.y - 0.1f, targetPos.z);
        gridManagerInstance.RebuildGrid(gridManagerInstance.WorldToGridPos(bottomLeftBuildingPos), currBuilding.width, currBuilding.height);

        return true;
    }
}
