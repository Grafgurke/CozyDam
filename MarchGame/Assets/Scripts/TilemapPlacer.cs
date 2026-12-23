using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.EventSystems;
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
        if (isBuilding && previewObject!=null)
        {
            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            worldPosition.z = 0;
            Vector3Int cellPosition = groundTilemap.WorldToCell(worldPosition);
            Vector3 snappedWorldPosition = groundTilemap.CellToWorld(cellPosition);

            previewObject.transform.position = snappedWorldPosition;
            if (Input.GetMouseButtonDown(0) && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return; // The click was meant for a button
            }
            switch (tileType)
            {
                case TileType.Road:
                    HandleTileType(cellPosition, TileType.Road, roadTilemap);
                    break;
                case TileType.Building:
                    HandleTileType(cellPosition, TileType.Building, buildingTilemap);
                    break;
                case TileType.Dam:
                    HandleDamPlacement(cellPosition);
                    break;
                case TileType.Unit:
                    HandleUnitPlacement(cellPosition);
                    break;
                case TileType.Farm:
                    HandleFarmPlacement(cellPosition);
                    break;
                case TileType.Ground:
                    HandleGroundPlacement(cellPosition);
                    break;
                case TileType.Tree:
                    HandleTreePlacement(cellPosition);
                    break;
            }
        }
    }
    void HandleUnitPlacement(Vector3Int cellPosition)
    {
        if (Input.GetMouseButtonDown(0) && isOnLand(cellPosition) && marchGameVariables.currentUnits < marchGameVariables.possibleUnits && marchGameVariables.food >= 20) 
        {
            if (isOnLand(cellPosition))
            {
                // Place the unit
                marchGameVariables.food -= 20;
                Vector3 snappedWorldPosition = groundTilemap.CellToWorld(cellPosition);
                Instantiate(Unit, snappedWorldPosition, Quaternion.identity);
            }
        }
        else if (Input.GetMouseButtonDown(1)) 
        {
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
        }
    }

    void HandleTreePlacement(Vector3Int cellPosition)
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (marchGameVariables.food >= treeFoodCost && IsTreeSpotFree(cellPosition))
            {
                marchGameVariables.food -= treeFoodCost;
                PlantTree(cellPosition, 1f); // Paid trees always grow the next day
                audioSource.PlayOneShot(treePlacementSound);
            }
        }
        else if (Input.GetMouseButtonDown(1)) 
        {
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
        }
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

    void HandleGroundPlacement(Vector3Int cellPosition)
    {
        if (Input.GetMouseButtonDown(0) && isOnLand(cellPosition)) 
        {
            if (isOnLand(cellPosition))
            {
                roadTilemap.SetTile(cellPosition, null); 
                groundTilemap.SetTile(cellPosition, groundTile);
            }
        }
        else if (Input.GetMouseButtonDown(1)) 
        {
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
        }
    }
    void HandleFarmPlacement(Vector3Int position)
    {
        if (Input.GetMouseButtonDown(0) && isOnLand(position) && !isCollidingWithOtherBuilding(position) && marchGameVariables.wood >= 20) 
        {
            if (isOnLand(position))
            {
                // Place the farm
                
                Vector3 snappedWorldPosition = groundTilemap.CellToWorld(position);
                Vector3Int tilePos = groundTilemap.WorldToCell(snappedWorldPosition);
                Vector3Int tilePosXNeighbor = new Vector3Int(tilePos.x + 1, tilePos.y, 0);
                Vector3Int tilePosYNeighbor = new Vector3Int(tilePos.x, tilePos.y + 1, 0);
                Vector3Int tilePosXNegNeighbor = new Vector3Int(tilePos.x - 1, tilePos.y, 0);
                Vector3Int tilePosYNegNeighbor = new Vector3Int(tilePos.x, tilePos.y - 1, 0);

                if(waterTilemap.HasTile(tilePosXNeighbor) || waterTilemap.HasTile(tilePosYNeighbor) || waterTilemap.HasTile(tilePosXNegNeighbor) || waterTilemap.HasTile(tilePosYNegNeighbor))
                {
                    return;
                }
                if(roadTilemap.HasTile(tilePos) || roadTilemap.HasTile(tilePosXNeighbor) || roadTilemap.HasTile(tilePosYNeighbor) || roadTilemap.HasTile(tilePosXNegNeighbor) || roadTilemap.HasTile(tilePosYNegNeighbor))
                {
                    return;
                }
                decoTileMap.SetTile(tilePos, null);
                decoTileMap.SetTile(tilePosXNeighbor, null);
                decoTileMap.SetTile(tilePosYNeighbor, null);
                decoTileMap.SetTile(tilePosXNegNeighbor, null);
                decoTileMap.SetTile(tilePosYNegNeighbor, null);
                Instantiate(farm, snappedWorldPosition, Quaternion.identity);
                marchGameVariables.wood -= 20;
                audioSource.PlayOneShot(farmPlacementSound);
            }
        }
        else if (Input.GetMouseButtonDown(1)) 
        {
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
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
    void HandleDamPlacement(Vector3Int position)
    {
        Vector3Int collidingPosition = new Vector3Int(position.x, position.y, position.z);
        if (Input.GetMouseButtonDown(0) && isOnLand(position) && !isCollidingWithOtherBuilding(collidingPosition) && !waterTilemap.HasTile(position) && marchGameVariables.wood >=50) // Left mouse button
        {
            if (isOnLand(position))
            {

                Vector3 snappedWorldPosition = groundTilemap.CellToWorld(position);
                Debug.Log("Placing dam at " + snappedWorldPosition);
                Vector3Int tilePos = groundTilemap.WorldToCell(snappedWorldPosition);
                decoTileMap.SetTile(tilePos, null);
                roadTilemap.SetTile(tilePos, null);
                Instantiate(dam, snappedWorldPosition, Quaternion.identity);
                marchGameVariables.wood -= 50;
                audioSource.PlayOneShot(damHousePlacementSound);
            }
        }
        else if (Input.GetMouseButtonDown(1)) 
        {
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
        }
    }
    
    void HandleTileType(Vector3Int cellPosition, TileType tileType, Tilemap tilemap)
    {
        if (Input.GetMouseButtonDown(0) && isOnLand(cellPosition)) 
        {
            if(tileType == TileType.Road && marchGameVariables.wood >= 5)
            {
                tilemap.SetTile(cellPosition, null);
                groundTilemap.SetTile(cellPosition, null);
                decoTileMap.SetTile(cellPosition, null);
                PlaceRoadTile(cellPosition, tilemap); 
                marchGameVariables.wood -= 5;
                audioSource.PlayOneShot(roadPlacementSound);
            }
            else if(tileType == TileType.Building && marchGameVariables.wood >= 20 && marchGameVariables.food >= 10)
            {
                // Check if we have enough space to place all 4 building tiles
                if (isOnLand(cellPosition) && 
                    isOnLand(new Vector3Int(cellPosition.x + 1, cellPosition.y, 0)) &&
                    isOnLand(new Vector3Int(cellPosition.x, cellPosition.y + 1, 0)) &&
                    isOnLand(new Vector3Int(cellPosition.x + 1, cellPosition.y + 1, 0))
                    && !isCollidingWithOtherBuilding(cellPosition) && !isCollidingWithOtherBuilding(new Vector3Int(cellPosition.x + 1, cellPosition.y, 0)) && !isCollidingWithOtherBuilding(new Vector3Int(cellPosition.x, cellPosition.y + 1, 0)) && !isCollidingWithOtherBuilding(new Vector3Int(cellPosition.x + 1, cellPosition.y + 1, 0)))
                {
                    for (int xOffset = 0; xOffset <= 1; xOffset++)
                    {
                        for (int yOffset = 0; yOffset <= 1; yOffset++)
                        {
                            Vector3Int tilePos = new Vector3Int(cellPosition.x + xOffset, cellPosition.y + yOffset, 0);
                            roadTilemap.SetTile(tilePos, null);
                            groundTilemap.SetTile(tilePos, null);
                            decoTileMap.SetTile(tilePos, null);
                            buildingTilemap.SetTile(tilePos, null);
                        }
                    }
                    marchGameVariables.wood -= 20;
                    marchGameVariables.food -= 10;
                    audioSource.PlayOneShot(damHousePlacementSound);
                    PlaceBuilding(cellPosition);
                }
            }
        }

        if (Input.GetMouseButtonDown(1) )
        {
            if(previewObject!=null)
            {
                previewObject.SetActive(false);
            }
            isBuilding = false;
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
                Vector3 worldPosition = groundTilemap.CellToWorld(cellPosition);
                Debug.Log("Colliding with other building" + hitCollider.name + " at " + hitCollider.transform.position + " and " + overlapPosistion);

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