using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using NavMeshPlus.Components;
using Unity.VisualScripting;
public class WaterHandler : MonoBehaviour
{
    public MarchGameVariables marchGameVariables;
    public Tilemap waterTilemap;
    public Tilemap waterAniTilemap;
    public TileBase waterTile;
    public List<TileBase> waterAniTiles;
    public List<Tilemap> environmentTilemaps;
    public Tilemap DamTileMap;
    public NavMeshSurface navMeshSurface;
    
    private List<Vector3Int> waterTiles = new List<Vector3Int>();
    public float floodInterval = 1.6f; 
    private bool floodStarted = false;
    public AudioClip waterSound;

    private int minX;
    private int maxX;
    private int minY;
    private int maxY;
    public GameObject navMeshObstaclePrefab; 
    private Dictionary<Vector3Int, GameObject> waterObstacles = new Dictionary<Vector3Int, GameObject>();
    
    // Audio-related variables
    private GameObject firstWaterAudioSource;
    private GameObject lastWaterAudioSource;
    private Vector3Int lastWaterAudioSourcePosition;
    
    void Start()
    {
        UpdateBounds();
        PlaceBorder();
        //StartFlood();
    }
    
    public void UpdateBounds()
    {
        minX = marchGameVariables.minX;
        maxX = marchGameVariables.maxX;
        minY = marchGameVariables.minY;
        maxY = marchGameVariables.maxY;
    }
    
    void PlaceBorder()
    {
        int thickness = 20; // Border thickness

        for (int x = minX - thickness; x <= maxX + thickness; x++)
        {
            for (int y = minY - thickness; y <= maxY + thickness; y++)
            {
                // Check if the current tile is within the border thickness
                bool isBorderTile = 
                    (x >= minX - thickness && x < minX) || // Left border
                    (x > maxX && x <= maxX + thickness) || // Right border
                    (y >= minY - thickness && y < minY) || // Bottom border
                    (y > maxY && y <= maxY + thickness);   // Top border

                if (isBorderTile)
                {
                    waterTilemap.SetTile(new Vector3Int(x, y, 0), waterTile);
                    int random = Random.Range(0, 2);
                    if(random == 1)
                    {
                        Vector3Int tilePosition = new Vector3Int(x, y, 0);
                        TileBase selectedTile = waterAniTiles[Random.Range(0, waterAniTiles.Count)];
                        waterAniTilemap.SetTile(tilePosition, selectedTile);

                        // 50% chance to flip the tile horizontally
                        if (Random.Range(0, 2) == 0) 
                        {
                            Matrix4x4 flipMatrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(-1, 1, 1));
                            waterAniTilemap.SetTransformMatrix(tilePosition, flipMatrix);
                        }

                        waterAniTilemap.SetTile(new Vector3Int(x, y, 0), waterAniTiles[Random.Range(0, waterAniTiles.Count)]);
                    }
                }
            }
        }

        // Place extra inner corner tiles
        waterTilemap.SetTile(new Vector3Int(minX, minY, 0), waterTile); 
        waterTilemap.SetTile(new Vector3Int(minX , maxY, 0), waterTile);
        waterTilemap.SetTile(new Vector3Int(maxX , minY , 0), waterTile);
        waterTilemap.SetTile(new Vector3Int(maxX , maxY , 0), waterTile); 
    }
    
    public void StartFlood()
    {
        if (floodStarted)
            return;
            
        floodStarted = true;
        
        // Each night the water breaks in at a new spot, unless the whole border is dammed or flooded
        if (TryGetRandomBorderTile(out Vector3Int initialTile))
        {
            StartCoroutine(PlaceWaterTileAsync(initialTile));
            CreateWaterAudioSource(initialTile, true);
        }
        if(lastWaterAudioSource != null)
        {
            Destroy(lastWaterAudioSource);
        }
        
        StartCoroutine(FloodRoutine());
    }
    
    // False once every dry tile is behind dams or there is no dry tile left
    public bool CanStillSpread()
    {
        return TryGetRandomBorderTile(out _) || waterTiles.Exists(position => GetAdjacentTiles(position).Count > 0);
    }

    private bool TryGetRandomBorderTile(out Vector3Int tile)
    {
        List<Vector3Int> borderPositions = new List<Vector3Int>();
        
        for (int x = minX; x <= maxX; x++)
        {
            borderPositions.Add(new Vector3Int(x, minY, 0));
            borderPositions.Add(new Vector3Int(x, maxY, 0));
        }
        
        for (int y = minY + 1; y < maxY; y++)
        {
            borderPositions.Add(new Vector3Int(minX, y, 0));
            borderPositions.Add(new Vector3Int(maxX, y, 0));
        }
        
        borderPositions.RemoveAll(position => !CanFloodToPosition(position));
        tile = borderPositions.Count > 0 ? borderPositions[Random.Range(0, borderPositions.Count)] : default;
        return borderPositions.Count > 0;
    }
    
    private IEnumerator PlaceWaterTileAsync(Vector3Int position)
    {
        CheckForResources(position);
        GameObject sapling = GetComponent<TilemapPlacer>().GetSapling(position);
        if (sapling != null)
        {
            marchGameVariables.plantedTrees.Remove(sapling);
            Destroy(sapling);
        }

        foreach (Tilemap tilemap in environmentTilemaps)
        {
            if (tilemap.HasTile(position))
            {
                tilemap.SetTile(position, null);
            }
        }

        waterTilemap.SetTile(position, waterTile);
        int random = Random.Range(0, 2);
        if(random == 1)
        {
            waterAniTilemap.SetTile(position, waterAniTiles[Random.Range(0, waterAniTiles.Count)]);
        }

        // Add to list of water tiles
        if (!waterTiles.Contains(position))
        {
            waterTiles.Add(position);
            marchGameVariables.waterTilesCount = waterTiles.Count;

            Vector3 worldPos = waterTilemap.CellToWorld(position);
            worldPos.y += 0.5f;

            GameObject obstacle = Instantiate(navMeshObstaclePrefab, worldPos, Quaternion.identity);
            obstacle.transform.parent = transform; 

            waterObstacles[position] = obstacle;

            yield return null;
        }
    }

    public void StartPlaceWaterTile(Vector3Int position)
    {
        StartCoroutine(PlaceWaterTileAsync(position));
    }

    void CheckForResources(Vector3Int position)
    {
        Vector2 worldPosition = waterTilemap.CellToWorld(position);
        worldPosition.y += 1f;
        worldPosition.x += 1f;

        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(worldPosition, 1f, LayerMask.GetMask("UI")); 

        foreach (var hitCollider in hitColliders)
        {
            if(hitCollider.CompareTag("Tree") || hitCollider.CompareTag("FoodResource") || hitCollider.CompareTag("Building"))
            {
                hitCollider.gameObject.GetComponentInChildren<Durability>().DestroyResource();
            }
            if(hitCollider.CompareTag("DamBuilding"))
            {
                hitCollider.gameObject.GetComponentInChildren<Durability>().DestroyResource();
            }
            if(hitCollider.CompareTag("FinishedBuilding"))
            {
                Destroy(hitCollider.gameObject);
            }
        }
    }
    
    private bool CanFloodToPosition(Vector3Int position)
    {
        if (waterTilemap.HasTile(position))
            return false;
            
        if (DamTileMap.HasTile(position))
            return false;
                   
        return position.x >= minX && position.x <= maxX && 
               position.y >= minY && position.y <= maxY;
    }
    
    private List<Vector3Int> GetAdjacentTiles(Vector3Int position)
    {
        Vector3Int[] directions = new Vector3Int[]
        {
            new Vector3Int(1, 0, 0),   // Right
            new Vector3Int(-1, 0, 0),  // Left
            new Vector3Int(0, 1, 0),   // Up
            new Vector3Int(0, -1, 0)   // Down
        };
        
        List<Vector3Int> adjacentTiles = new List<Vector3Int>();
        
        foreach (Vector3Int dir in directions)
        {
            Vector3Int newPos = position + dir;
            if (CanFloodToPosition(newPos))
            {
                adjacentTiles.Add(newPos);
            }
        }
        
        return adjacentTiles;
    }
    
    private IEnumerator FloodRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(floodInterval);
            
            List<Vector3Int> currentWaterTiles = new List<Vector3Int>(waterTiles);
            
            List<Vector3Int> expansionPositions = new List<Vector3Int>();
            
            foreach (Vector3Int waterPos in currentWaterTiles)
            {
                expansionPositions.AddRange(GetAdjacentTiles(waterPos));
            }
            
            if (expansionPositions.Count == 0)
                break;

            Vector3Int nextFloodPos = expansionPositions[Random.Range(0, expansionPositions.Count)];
            StartCoroutine(PlaceWaterTileAsync(nextFloodPos));
            lastWaterAudioSourcePosition = nextFloodPos;
        }
        
        if (firstWaterAudioSource != null)
        {
            // Fade out the first audio source
            StartCoroutine(FadeOutAndDestroy(firstWaterAudioSource.GetComponent<AudioSource>()));
        }
    }
    
    private void CreateWaterAudioSource(Vector3Int tilePosition, bool isFirstTile)
    {
        // Convert tile position to world position
        Vector3 worldPosition = waterTilemap.CellToWorld(tilePosition);
        worldPosition.y += 0.5f;
        
        // Create a new GameObject for the audio source
        GameObject audioSourceObj = new GameObject(isFirstTile ? "FirstWaterAudioSource" : "LastWaterAudioSource");
        audioSourceObj.transform.position = worldPosition;
        audioSourceObj.transform.parent = transform; 
        
        // Add AudioSource component
        AudioSource audioSource = audioSourceObj.AddComponent<AudioSource>();
        audioSource.clip = waterSound;
        audioSource.loop = true;
        audioSource.spatialBlend = 1.0f; 
        audioSource.minDistance = .7f;
        audioSource.maxDistance = 9.0f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.Play();
        
        if (isFirstTile)
        {
            firstWaterAudioSource = audioSourceObj;
        }
        else
        {
            lastWaterAudioSource = audioSourceObj;
        }
    }
    
    private IEnumerator FadeOutAndDestroy(AudioSource audioSource)
    {
        float startVolume = audioSource.volume;
        float fadeTime = 2.0f;
        float elapsedTime = 0;
        
        while (elapsedTime < fadeTime)
        {
            elapsedTime += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0, elapsedTime / fadeTime);
            yield return null;
        }
        
        // Destroy the GameObject after fade out
        Destroy(audioSource.gameObject);
    }
    
    public void StopFlood()
    {
        StopAllCoroutines();
        floodStarted = false;
        CreateWaterAudioSource(lastWaterAudioSourcePosition, false);
        if (firstWaterAudioSource != null)
        {
            Destroy(firstWaterAudioSource);
        }
    }
}