using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Durability : MonoBehaviour
{
    [SerializeField] public int maxDurability;
    private int currentDurability;
    private bool destroyed = false;
    private const float harvestMarkerHeight = 1.9f;
    private SpriteRenderer harvestMarker;

    [Header("Building")]
    public bool isBuilding = false;
    public bool isDam = false;
    [SerializeField] private MarchGameVariables marchGameVariables;
    [SerializeField] private GameObject buildingStage1;
    [SerializeField] private GameObject buildingStage2;
    [SerializeField] private List<AudioClip> buildingSounds;

    [Header("Tree")]
    [SerializeField] private GameObject treeStage1;
    [SerializeField] private GameObject treeStage2;
    [SerializeField] private GameObject treeStage3;
    [SerializeField] private GameObject treeStage0;
    [SerializeField] private List<AudioClip> treeSounds;

    [Header("Farm")]
    [SerializeField] private GameObject farmStage1;
    [SerializeField] private GameObject farmStage2;
    [SerializeField] private GameObject farmStage3;
    [SerializeField] private List<AudioClip> farmSounds;
    [Header("Dam")]
    [SerializeField] private GameObject damStage1;
    [SerializeField] private GameObject damStage2;
    public WorkAssignScript workAssignScript;
    private UnitStatus unitStatus_;
    [SerializeField] private bool grown;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] public enum ResourceType
    {
        Wood,
        Food,
        Building
    }
    public ResourceType resourceType;

    // Middle of the trunk for trees
    public Vector3 WorkCenter
    {
        get
        {
            NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
            return obstacle != null ? transform.TransformPoint(obstacle.center) : transform.position;
        }
    }

    // Where icons for this work float: over a field, in the crown of a tree, on the upper part of a building
    public Vector3 MarkerPosition
    {
        get
        {
            Vector3 position;
            if(!isBuilding && !isDam && resourceType == ResourceType.Food)
            {
                BoxCollider2D field = workAssignScript.boxCollider2DFarm;
                position = field.transform.TransformPoint(field.offset) + Vector3.up * 1.7f;
            }
            else
            {
                GameObject visual = isDam ? damStage1 : isBuilding ? buildingStage1 : gameObject;
                SpriteRenderer[] sprites = visual.GetComponentsInChildren<SpriteRenderer>();
                if(sprites.Length == 0)
                {
                    position = transform.position + Vector3.up * 2f;
                }
                else
                {
                    Bounds bounds = sprites[0].bounds;
                    foreach(SpriteRenderer sprite in sprites)
                    {
                        bounds.Encapsulate(sprite.bounds);
                    }
                    position = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.8f, 0f);
                }
            }
            position.z = 0f;
            return position;
        }
    }

    void Start()
    {
        currentDurability = maxDurability;
    }

    public void Grow()
    {
        GetComponent<BoxCollider2D>().enabled = true;
        treeStage0.SetActive(false);
        treeStage1.SetActive(true);
        grown = true;
        workAssignScript.activeWalkToPoints.Add(gameObject);
    }
    
    void Update()
    {
        if(!isBuilding && !isDam)
        {
            if(resourceType == ResourceType.Wood)
            {
                if(currentDurability > maxDurability/3 && grown)
                {
                    treeStage1.SetActive(true);
                    treeStage2.SetActive(false);
                    treeStage3.SetActive(false);
                }
                else if (currentDurability <= maxDurability/3 && currentDurability >0)
                {
                    treeStage1.SetActive(false);
                    treeStage2.SetActive(true);
                    treeStage3.SetActive(false);
                }
                else if(currentDurability <= 0 && !destroyed)
                {
                    treeStage1.SetActive(false);
                    treeStage2.SetActive(false);
                    treeStage3.SetActive(true);

                    destroyed = true;

                    workAssignScript.activeWalkToPoints.Remove(gameObject);
                    workAssignScript.WalkToPoints.Remove(gameObject);
                }
            }
            else if(resourceType == ResourceType.Food)
            {
                UpdateHarvestMarker();
                if(currentDurability > maxDurability/3)
                {
                    farmStage1.SetActive(true);
                    farmStage2.SetActive(false);
                    farmStage3.SetActive(false);
                }
                else if (currentDurability <= maxDurability/3 && currentDurability >0)
                {
                    farmStage1.SetActive(false);
                    farmStage2.SetActive(true);
                    farmStage3.SetActive(false);
                }
                else if(currentDurability <= 0 && !destroyed)
                {
                    farmStage1.SetActive(true);
                    farmStage2.SetActive(false);
                    farmStage3.SetActive(true);
                    marchGameVariables.food += 10;
                    ShowGain(marchGameVariables.foodIcon, 10);
                    destroyed = true;
                    workAssignScript.boxCollider2DFarm.enabled = false;
                    marchGameVariables.refreshables.Add(this,1);
                    workAssignScript.activeWalkToPoints.Remove(gameObject);

                }
            }
        }
        else if(isBuilding && !isDam)
        {
            if(currentDurability <= 0 && !destroyed)
            {
                buildingStage1.SetActive(false);
                buildingStage2.SetActive(true);
                Destroy(buildingStage1);
                destroyed = true;
                workAssignScript.DestroyBuilding();
                workAssignScript.activeWalkToPoints.Remove(gameObject);
                workAssignScript.ReleaseWorkers();
                Destroy(this);
                marchGameVariables.possibleUnits+=2;
            }
        }
        else if(isBuilding && isDam)
        {
            if (currentDurability <= 0 && !destroyed)
            {
                damStage1.SetActive(false);
                damStage2.SetActive(true);
                destroyed = true;
                workAssignScript.activeWalkToPoints.Remove(gameObject);
                TilemapPlacer tilemapPlacer = FindFirstObjectByType<TilemapPlacer>();
                tilemapPlacer.PlaceDam(this.gameObject.transform.position);
                workAssignScript.ReleaseWorkers();
                workAssignScript.DestroyScript();
                Destroy(this);
            }
        }
        
    }
    public void TakeDamage(int damage, ResourceType resourceType)
    {
        if(resourceType == ResourceType.Wood)
        {
            marchGameVariables.wood += damage;
            ShowGain(marchGameVariables.woodIcon, damage);
        }
        else if(resourceType == ResourceType.Food)
        {
            marchGameVariables.food += damage;
            ShowGain(marchGameVariables.foodIcon, damage);
        }
        playRandomSound(resourceType);
        currentDurability -= damage;
    }
    // A fork hovers over the field while it is ripe and no unit is on it
    private void UpdateHarvestMarker()
    {
        bool ready = !WorkMarkers.Choosing && workAssignScript.activeWalkToPoints.Contains(gameObject);
        if(harvestMarker == null)
        {
            if(!ready)
            {
                return;
            }
            harvestMarker = new GameObject("HarvestMarker").AddComponent<SpriteRenderer>();
            harvestMarker.sprite = marchGameVariables.forkIcon;
            harvestMarker.sortingLayerID = SortingLayer.NameToID("Beaver");
            harvestMarker.sortingOrder = 50;
            harvestMarker.transform.localScale = Vector3.one * (harvestMarkerHeight / harvestMarker.sprite.bounds.size.y);
            harvestMarker.transform.SetParent(transform, true);
        }
        harvestMarker.gameObject.SetActive(ready);
        if(ready)
        {
            harvestMarker.transform.position = MarkerPosition + Vector3.up * (0.15f * Mathf.Sin(Time.time * 3f));
        }
    }
    private void ShowGain(Sprite icon, int amount)
    {
        ResourcePopup.Show(marchGameVariables, icon, amount, WorkCenter + Vector3.up * 1.5f);
    }
    public int GetCurrentDurability()
    {
        return currentDurability;
    }
    public void RefreshResource(int durability)
    {
        Debug.Log("Refreshed");
        maxDurability = durability;
        currentDurability = durability;
        destroyed = false;
        float random = Random.Range(0.2f, .35f);
        if(this.gameObject.tag == "Tree")
        {
            this.gameObject.transform.localScale = new Vector3(random, random, random);
        }
        if(workAssignScript.activeWalkToPoints.Contains(gameObject) == false)
        {
            workAssignScript.activeWalkToPoints.Add(gameObject);
        }
        workAssignScript.boxCollider2DFarm.enabled = true;
    }
    public void DestroyResource()
    {
        Debug.Log("Destroyed Resource" + gameObject.name);
        //workAssignScript.StopAllCoroutines();
        if(workAssignScript.activeWalkToPoints.Contains(gameObject) == true)
        {
            workAssignScript.activeWalkToPoints.Remove(gameObject);
        }
        workAssignScript.WalkToPoints.Remove(gameObject);
        // All trees share one WorkAssignScript, so it has to outlive the last tree
        if(workAssignScript.workType != WorkAssignScript.WorkType.Wood && workAssignScript.WalkToPoints.Count == 0)
        {
            workAssignScript.DestroyThis();
        }
        Destroy(gameObject);
    }

    public IEnumerator WaitForDestruction()
    {
        yield return new WaitForSecondsRealtime(2f);
        Destroy(gameObject);
    }
    public void playRandomSound(ResourceType resourceType)
    {
        switch (resourceType)
        {
            case ResourceType.Wood:
                audioSource.PlayOneShot(treeSounds[Random.Range(0, treeSounds.Count)]);
                break;
            case ResourceType.Food:
                audioSource.PlayOneShot(farmSounds[Random.Range(0, farmSounds.Count)]);
                break;
            case ResourceType.Building:
                audioSource.PlayOneShot(buildingSounds[Random.Range(0, buildingSounds.Count)]);
                break;
        }
    }


    public void StartWoodCutting(GameObject unit, GameObject workslot, WorkAssignScript workAssignScript, UnitStatus unitStatus)
    {
        StopAllCoroutines();
        unitStatus_ = unitStatus;
        this.workAssignScript = workAssignScript;
        StartCoroutine(WoodCutting(unit, workslot, workAssignScript));
    }
    public IEnumerator WoodCutting(GameObject unit, GameObject workslot, WorkAssignScript workAssignScript)
    {
        GameObject targetTree = workslot;
        Durability durability = targetTree.GetComponent<Durability>();
        float duration = 50000f;
        float damagePerSecond = 1f;
        
        for (float t = 0; t < duration; t += 1f)
        {
            int _currentDurability = durability.GetCurrentDurability();
           // Debug.Log("Current durabilityyyyy: " + _currentDurability + "activeWalkToPoints: " + activeWalkToPoints.Count + "duration: " + t);
            if( _currentDurability <= 0 && workAssignScript.activeWalkToPoints.Count > 0)
            {
                WorkAssignScript.SendToWork(unit.GetComponent<UnitStatus>(), WorkAssignScript.WorkType.Wood);
                durability.StartCoroutine(durability.WaitForDestruction());
                yield break;
            }
            else if(_currentDurability <= 0 && workAssignScript.activeWalkToPoints.Count <= 0)
            {
                unit.GetComponent<UnitStatus>().ClearWork(true);
                durability.StartCoroutine(durability.WaitForDestruction());
                yield break;
            }
            durability.TakeDamage((int)damagePerSecond, Durability.ResourceType.Wood);
            unit.GetComponentInChildren<Transform>().rotation = Quaternion.Euler(0, 0, 0);

            yield return new WaitForSeconds(1f);
        }
    }
    public void UnAssignWork(UnitStatus unitStatus_)
    {
        Debug.Log("Work unassigned from Durability");
        StopAllCoroutines();
        if(currentDurability > 0)
        {
            if(!workAssignScript.activeWalkToPoints.Contains(gameObject))
            {
                workAssignScript.activeWalkToPoints.Add(gameObject);
            }
        }
        else if(resourceType == ResourceType.Wood)
        {
            // Already felled: the coroutine that would have removed the stump was just stopped
            StartCoroutine(WaitForDestruction());
        }
        unitStatus_.ClearWork();
    }
}
