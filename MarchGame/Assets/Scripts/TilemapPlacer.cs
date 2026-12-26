using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using NavMeshPlus.Components;

public class TilemapPlacer : MonoBehaviour
{
    [Header("Road Tiles")]
    public Tilemap roadTilemap;  // Assign your Tilemap in the Inspector
    public TileBase roadTile; // Assign the road tile in the Inspector
    public AudioClip roadPlacementSound;
    [Header("Border Tiles")]
    public Tilemap borderTileMap; // Assign the border tilemap in the Inspector
    public TileBase borderTile; // Assign the border tile in the Inspector
    [Header("Ground Tiles")]
    public Tilemap groundTilemap; // Assign the ground tilemap in the Inspector
    public TileBase groundTile; // Assign the ground tile in the Inspector
    [Header("Dam Tiles")]
    public Tilemap damTilemap; // Assign the dam tilemap in the Inspector
    public TileBase damTile; // Assign the dam tile in the Inspector
    public AudioClip damHousePlacementSound;
    public GameObject dam;
    public Tilemap waterTilemap;
    [Header("Building Tiles")]
    public Tilemap buildingTilemap; // Assign the building tilemap in the Inspector
    public TileBase buildingTile1; // Assign the building tile in the Inspector
    public TileBase buildingTile2; // Assign the building tile in the Inspector
    public TileBase buildingTile3; // Assign the building tile in the Inspector
    public TileBase buildingTile4; // Assign the building tile in the Inspector
    public Tilemap decoTileMap;
    public GameObject farm;
    public AudioClip farmPlacementSound;
    public GameObject Unit;
    public List<GameObject> Trees;
    public AudioClip treePlacementSound;
    public bool isBuilding = false;
    public GameObject previewObject;
    public MarchGameVariables marchGameVariables;
    [SerializeField] GameObject buildingObject;
    public NavMeshSurface navMeshSurface;
    public WorkAssignScript treeWorkAssign;
    public const int treeFoodCost = 3;
    private static readonly Vector3 treeOffset = new Vector3(-0.871f, 0, 0); // Centers the tree on its tile
    [Header("Natural Regrowth")]
    [SerializeField] private float treesPerLandTile = 0.07f; // The forest grows back towards this
    [SerializeField] [Range(0, 1)] private float regrowShare = 0.25f; // Share of the missing trees that sprout per day
    private int minX;
    private int maxX;
    private int minY;
    private int maxY;
    public enum TileType
    {
        Road,
        Building,
        Dam,
        Unit,
        Farm,
        Ground,
        Tree
    }
    [SerializeField]
    public TileType tileType;
    private AudioSource audioSource;
    private PlacementPreview preview;
    private Vector3Int previewCell;
    private bool hasPreviewCell; // With touch, nothing is shown after building until the next tap

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        minX = marchGameVariables.minX;
        maxX = marchGameVariables.maxX;
        minY = marchGameVariables.minY;
        maxY = marchGameVariables.maxY;

    }
    private int CountGroundTiles()
    {
        int count = 0;
        BoundsInt bounds = groundTilemap.cellBounds;

        foreach (var position in bounds.allPositionsWithin)
        {
            if (groundTilemap.HasTile(position))
            {
                count++;
            }
        }

        return count;
    }
    
    void Update()
    {
        if (!isBuilding || previewObject == null)
        {
            return;
        }
        if (GameInput.RightPressed)
        {
            StopPlacing();
            return;
        }
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(GameInput.Position);
        worldPosition.z = 0;
        Vector3Int cell = groundTilemap.WorldToCell(worldPosition);
        bool confirmed = GameInput.PlacePressed;
        if (!GameInput.UsingTouch)
        {
            // The preview follows the mouse, so one click is enough
            previewCell = cell;
            hasPreviewCell = true;
        }
        else if (confirmed)
        {
            // The first tap shows the preview, a second one on it builds
            confirmed = hasPreviewCell && (preview.IsOnConfirmIcon(worldPosition) || PreviewCells(previewCell).Contains(cell));
            if (!confirmed)
            {
                previewCell = cell;
                hasPreviewCell = true;
            }
        }

        if (confirmed && FindProblem(previewCell) == null)
        {
            Place(previewCell);
            hasPreviewCell = !GameInput.UsingTouch;
        }
        ShowPreview();
    }

    void ShowPreview()
    {
        string problem = hasPreviewCell ? FindProblem(previewCell) : FindCostProblem();
        if (hasPreviewCell)
        {
            previewObject.transform.position = groundTilemap.CellToWorld(previewCell);
            List<Vector3> centers = new List<Vector3>();
            foreach (Vector3Int cell in PreviewCells(previewCell))
            {
                centers.Add(groundTilemap.CellToWorld(cell) + new Vector3(0, 0.5f, 0));
            }
            preview.Show(previewObject, centers, problem == null, GameInput.UsingTouch);
        }
        else
        {
            preview.Hide(previewObject);
        }
        preview.SetHint(!GameInput.UsingTouch ? null : problem ?? (hasPreviewCell ? "Tap again to build" : "Tap a place for the next one"));
    }

    // The tiles that are taken up, the one that was tapped comes first
    List<Vector3Int> PreviewCells(Vector3Int cell)
    {
        List<Vector3Int> cells = new List<Vector3Int> { cell };
        if (tileType == TileType.Building)
        {
            cells.Add(cell + Vector3Int.right);
            cells.Add(cell + Vector3Int.up);
            cells.Add(cell + new Vector3Int(1, 1, 0));
        }
        else if (tileType == TileType.Farm)
        {
            cells.Add(cell + Vector3Int.right);
            cells.Add(cell + Vector3Int.up);
            cells.Add(cell + Vector3Int.left);
            cells.Add(cell + Vector3Int.down);
        }
        return cells;
    }

    // Null if it can be paid
    string FindCostProblem()
    {
        int wood = 0;
        int food = 0;
        switch (tileType)
        {
            case TileType.Road: wood = 5; break;
            case TileType.Building: wood = 20; food = 10; break;
            case TileType.Dam: wood = 50; break;
            case TileType.Farm: wood = 20; break;
            case TileType.Unit: food = 20; break;
            case TileType.Tree: food = treeFoodCost; break;
        }
        if (tileType == TileType.Unit && marchGameVariables.currentUnits >= marchGameVariables.possibleUnits)
        {
            return "Build a house for more beavers";
        }
        if (marchGameVariables.wood < wood)
        {
            return "Not enough wood";
        }
        return marchGameVariables.food < food ? "Not enough wheat" : null;
    }

    // Null if it can be built here. Decides both the color of the preview and what a tap does.
    string FindProblem(Vector3Int cell)
    {
        return FindCostProblem() ?? (IsSpotFree(cell) ? null : "Can't build here");
    }

    // Dams may stand side by side, so only their own tile counts
    bool HasDam(Vector3Int cell)
    {
        foreach (GameObject existing in GameObject.FindGameObjectsWithTag("DamBuilding"))
        {
            if (groundTilemap.WorldToCell(existing.transform.position + new Vector3(0, 0.5f, 0)) == cell)
            {
                return true;
            }
        }
        return damTilemap.HasTile(cell);
    }

    bool IsSpotFree(Vector3Int cell)
    {
        if (!isOnLand(cell) || (tileType != TileType.Unit && HasDam(cell)))
        {
            return false;
        }
        switch (tileType)
        {
            case TileType.Road:
                return !roadTilemap.HasTile(cell) && !buildingTilemap.HasTile(cell);
            case TileType.Building:
                return PreviewCells(cell).TrueForAll(tile => isOnLand(tile) && !HasDam(tile) && !isCollidingWithOtherBuilding(tile));
            case TileType.Dam:
                return !isCollidingWithOtherBuilding(cell);
            case TileType.Farm:
                return !isCollidingWithOtherBuilding(cell) && PreviewCells(cell).TrueForAll(tile => !waterTilemap.HasTile(tile) && !roadTilemap.HasTile(tile));
            case TileType.Unit:
                return !buildingTilemap.HasTile(cell);
            case TileType.Tree:
                return IsTreeSpotFree(cell);
            default: // Ground replaces a road
                return roadTilemap.HasTile(cell);
        }
    }

    void Place(Vector3Int cell)
    {
        Vector3 position = groundTilemap.CellToWorld(cell);
        switch (tileType)
        {
            case TileType.Road:
                groundTilemap.SetTile(cell, null);
                decoTileMap.SetTile(cell, null);
                PlaceRoadTile(cell, roadTilemap);
                marchGameVariables.wood -= 5;
                audioSource.PlayOneShot(roadPlacementSound);
                break;
            case TileType.Building:
                foreach (Vector3Int tile in PreviewCells(cell))
                {
                    roadTilemap.SetTile(tile, null);
                    decoTileMap.SetTile(tile, null);
                }
                marchGameVariables.wood -= 20;
                marchGameVariables.food -= 10;
                audioSource.PlayOneShot(damHousePlacementSound);
                PlaceBuilding(cell);
                break;
            case TileType.Dam:
                decoTileMap.SetTile(cell, null);
                roadTilemap.SetTile(cell, null);
                Instantiate(dam, position, Quaternion.identity);
                marchGameVariables.wood -= 50;
                audioSource.PlayOneShot(damHousePlacementSound);
                break;
            case TileType.Farm:
                foreach (Vector3Int tile in PreviewCells(cell))
                {
                    decoTileMap.SetTile(tile, null);
                }
                Instantiate(farm, position, Quaternion.identity);
                marchGameVariables.wood -= 20;
                audioSource.PlayOneShot(farmPlacementSound);
                break;
            case TileType.Unit:
                marchGameVariables.food -= 20;
                Instantiate(Unit, position, Quaternion.identity);
                break;
            case TileType.Tree:
                marchGameVariables.food -= treeFoodCost;
                PlantTree(cell, 1f); // Paid trees always grow the next day
                audioSource.PlayOneShot(treePlacementSound);
                break;
            case TileType.Ground:
                roadTilemap.SetTile(cell, null);
                groundTilemap.SetTile(cell, groundTile);
                break;
        }
    }
    public void StartPlacing(GameObject newPreview, TileType type)
    {
        if (preview == null)
        {
            preview = gameObject.AddComponent<PlacementPreview>();
            preview.Initialize(marchGameVariables, FindFirstObjectByType<UIManager>().CreateHint(330f));
        }
        StopPlacing(); // Hides the previous preview
        previewObject = newPreview;
        tileType = type;
        isBuilding = true;
        // No finger is over the map yet, so show it in the middle of the screen
        Vector3 center = Camera.main.transform.position;
        center.z = 0;
        previewCell = groundTilemap.WorldToCell(center);
        hasPreviewCell = true;
        ShowPreview();
    }
    public void StopPlacing()
    {
        if (previewObject != null)
        {
            preview.Hide(previewObject);
            preview.SetHint(null);
        }
        isBuilding = false;
    }



    void PlantTree(Vector3Int cell, float growChance)
    {
        GameObject tree = Instantiate(Trees[Random.Range(0, Trees.Count)], groundTilemap.CellToWorld(cell) + treeOffset, Quaternion.identity);
        tree.GetComponent<Durability>().workAssignScript = treeWorkAssign;
        marchGameVariables.plantedTrees.Add(tree, growChance);
    }

    public GameObject GetSapling(Vector3Int cell)
    {
        foreach (GameObject sapling in marchGameVariables.plantedTrees.Keys)
        {
            if (sapling != null && groundTilemap.WorldToCell(sapling.transform.position - treeOffset + new Vector3(0, 0.5f, 0)) == cell)
            {
                return sapling;
            }
        }
        return null;
    }

    bool IsTreeSpotFree(Vector3Int cell)
    {
        if (!isOnLand(cell) || roadTilemap.HasTile(cell) || buildingTilemap.HasTile(cell) || damTilemap.HasTile(cell) || GetSapling(cell) != null)
        {
            return false;
        }
        Vector3 center = groundTilemap.CellToWorld(cell) + new Vector3(0, 0.5f, 0);
        foreach (GameObject tree in GameObject.FindGameObjectsWithTag("Tree"))
        {
            if (SimpleGoalNavigationScript.FlatDistance(tree.GetComponent<Durability>().WorkCenter, center) < 0.8f)
            {
                return false;
            }
        }
        foreach (Collider2D other in Physics2D.OverlapCircleAll(center, 0.4f))
        {
            if (other.CompareTag("Building") || other.CompareTag("FinishedBuilding") || other.CompareTag("FoodResource") || other.CompareTag("DamBuilding"))
            {
                return false;
            }
        }
        return true;
    }

    // Called every morning: some of the missing trees sprout again on free land
    public void RegrowTrees(int landTiles)
    {
        int missing = Mathf.RoundToInt(landTiles * treesPerLandTile) - GameObject.FindGameObjectsWithTag("Tree").Length;
        int sprouts = Mathf.CeilToInt(missing * regrowShare);
        for (int attempts = sprouts * 20; sprouts > 0 && attempts > 0; attempts--)
        {
            Vector3Int cell = new Vector3Int(Random.Range(minX + 1, maxX), Random.Range(minY + 1, maxY), 0);
            if (IsTreeSpotFree(cell))
            {
                PlantTree(cell, Random.Range(0.3f, 0.7f));
                sprouts--;
            }
        }
    }

    public void PlaceDam(Vector3 position)
    {
        Debug.Log("Placing dam at " + position);
        Vector3Int snappedWorldPosition = groundTilemap.WorldToCell(position);
        if (true)
        {
            Debug.Log("Placingggg dam at " + snappedWorldPosition);
            groundTilemap.SetTile(snappedWorldPosition, null); 

            damTilemap.SetTile(snappedWorldPosition, groundTile); 
            navMeshSurface.BuildNavMesh();
        }
    }
    

    bool isOnLand(Vector3Int cellPosition)
    {
        return !waterTilemap.HasTile(cellPosition) && cellPosition.x >= minX && cellPosition.x <= maxX && cellPosition.y >= minY && cellPosition.y <= maxY;
    }

    void PlaceRoadTile(Vector3Int cellPosition, Tilemap tilemap)
    {
        tilemap.SetTile(cellPosition, roadTile);
    }
    bool isCollidingWithOtherBuilding(Vector3Int cellPosition)
    {
        if (GetSapling(cellPosition) != null)
        {
            return true;
        }
        //cast a box around the building to check for collisions
        Vector3 overlapPosistion = groundTilemap.CellToWorld(cellPosition);
        overlapPosistion.y += 1f;
        Collider2D[] hitColliders = Physics2D.OverlapBoxAll(overlapPosistion, new Vector2(1, 1), 0);
        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.CompareTag("Building")|| hitCollider.CompareTag("FieldFood")|| hitCollider.CompareTag("Tree"))
            {
                return true;
            }
        }
        return false;
    }
    
    void PlaceBuilding(Vector3Int cellPosition)
    {
        Vector3 snappedWorldPosition = groundTilemap.CellToWorld(cellPosition);
        Instantiate(buildingObject, snappedWorldPosition, Quaternion.identity);
        // Place the 4 building tiles in a 2x2 grid formation
        groundTilemap.SetTile(cellPosition, null);
        groundTilemap.SetTile(new Vector3Int(cellPosition.x + 1, cellPosition.y, 0), null);
        groundTilemap.SetTile(new Vector3Int(cellPosition.x, cellPosition.y + 1, 0), null);
        groundTilemap.SetTile(new Vector3Int(cellPosition.x + 1, cellPosition.y + 1, 0), null); 

        buildingTilemap.SetTile(cellPosition, buildingTile1); 
        buildingTilemap.SetTile(new Vector3Int(cellPosition.x + 1, cellPosition.y, 0), buildingTile2); 
        buildingTilemap.SetTile(new Vector3Int(cellPosition.x, cellPosition.y + 1, 0), buildingTile3); 
        buildingTilemap.SetTile(new Vector3Int(cellPosition.x + 1, cellPosition.y + 1, 0), buildingTile4); 
    }
}