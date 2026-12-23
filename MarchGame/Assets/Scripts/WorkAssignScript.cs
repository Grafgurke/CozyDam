using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorkAssignScript : MonoBehaviour
{
    [SerializeField] public enum WorkType
    {
        Wood,
        Farm,
        Build
    }
    // How close a unit has to get, so work that is partly blocked can still be done
    private const float treeReach = 2.5f;
    private const float buildReach = 2f;
    private const float damStopDistance = 1.5f; // Keep off the tile the dam is built on
    private const int maxAttempts = 3;
    public BoxCollider2D boxCollider2DFarm;
    [SerializeField] public WorkType workType;
    public List<GameObject> WalkToPoints = new List<GameObject>();
    [SerializeField] 
    public List<GameObject> activeWalkToPoints = new List<GameObject>();
    // Farming and building coroutines, per unit doing the work
    private readonly Dictionary<UnitStatus, Coroutine> activeWorkers = new Dictionary<UnitStatus, Coroutine>();
    // The forest, every farm and every unfinished building, so units can move on to the next one
    private static readonly List<WorkAssignScript> sites = new List<WorkAssignScript>();

    void OnEnable()
    {
        sites.Add(this);
    }
    void OnDisable()
    {
        sites.Remove(this);
    }

    void Start()
    {
        if(workType == WorkType.Farm )
        {
            GetComponent<Collider2D>().enabled = false;
            GetComponent<Collider2D>().enabled = true;
        }
        if(workType != WorkType.Wood)
        {
            foreach (GameObject walkTo in WalkToPoints)
            {
                activeWalkToPoints.Add(walkTo);
            }
        }
    }

    public void DestroyThis()
    {
        Destroy(this.gameObject);
    }
    public void DestroyScript()
    {
        BoxCollider2D boxCollider2D = GetComponent<BoxCollider2D>();
        boxCollider2D.enabled = false;
        Destroy(this);
    }
    public void DestroyBuilding()
    {
        this.gameObject.tag = "FinishedBuilding";
        Destroy(this);
    }

    public WorkType GetWorkType()
    {
        return workType;
    }

    public void OnAssignWork(GameObject unit, GameObject workslot)
    {
        UnitStatus unitStatus = unit.GetComponent<UnitStatus>();
        Debug.Log("Work assigned to " + unit.name);
        StopWorker(unitStatus);
        switch (workType)
        {
            case WorkType.Wood:
                Durability durability = workslot.GetComponent<Durability>();
                durability.StartWoodCutting(unit, workslot, this, unitStatus);
                break;
            case WorkType.Farm:
                activeWorkers[unitStatus] = StartCoroutine(Working(unitStatus, workslot, Durability.ResourceType.Food));
                break;
            case WorkType.Build:
                activeWorkers[unitStatus] = StartCoroutine(Working(unitStatus, workslot, Durability.ResourceType.Building));
                break;
        }
    }
    private void StopWorker(UnitStatus unitStatus)
    {
        if(activeWorkers.TryGetValue(unitStatus, out Coroutine work))
        {
            if(work != null)
            {
                StopCoroutine(work);
            }
            activeWorkers.Remove(unitStatus);
        }
    }
    // Called when a unit is sent somewhere else
    public void UnAssignWork(UnitStatus unitStatus)
    {
        StopWorker(unitStatus);
        Durability durability = unitStatus.workSlot != null ? unitStatus.workSlot.GetComponent<Durability>() : null;
        if(durability != null)
        {
            durability.UnAssignWork(unitStatus);
        }
        else
        {
            unitStatus.ClearWork();
        }
    }
    // Called when a building is finished: its workers move on to the next one
    public void ReleaseWorkers()
    {
        foreach(UnitStatus worker in new List<UnitStatus>(activeWorkers.Keys))
        {
            StopWorker(worker);
            SendToWork(worker, workType);
        }
    }
    // Sends a unit to the preferred slot. If that is taken or can't be reached it gets another one:
    // a random tree, or the nearest farm or building
    public static void SendToWork(UnitStatus unitStatus, WorkType type, GameObject preferred = null)
    {
        unitStatus.StartCoroutine(FindWork(unitStatus, type, preferred));
    }
    private static List<GameObject> FreeSlots(WorkType type)
    {
        List<GameObject> slots = new List<GameObject>();
        foreach(WorkAssignScript site in sites)
        {
            if(site.workType == type)
            {
                site.activeWalkToPoints.RemoveAll(slot => slot == null);
                slots.AddRange(site.activeWalkToPoints);
            }
        }
        return slots;
    }
    private static UnitStatus.CurrentState StateFor(WorkType type)
    {
        switch (type)
        {
            case WorkType.Farm:
                return UnitStatus.CurrentState.Farming;
            case WorkType.Build:
                return UnitStatus.CurrentState.Building;
            default:
                return UnitStatus.CurrentState.WoodCutting;
        }
    }

    private static IEnumerator FindWork(UnitStatus unitStatus, WorkType type, GameObject preferred)
    {
        GameObject unit = unitStatus.gameObject;
        SimpleGoalNavigationScript navigation = unit.GetComponent<SimpleGoalNavigationScript>();
        int order = ++unitStatus.orderId;
        unitStatus.workSlot = null;
        unitStatus.SetState(UnitStatus.CurrentState.Idle);
        unitStatus.ShowAlert(false);

        // A group spreads out around the clicked spot, a unit that is done looks around itself
        Vector3 searchCenter = preferred != null ? preferred.transform.position : unit.transform.position;
        float reach = type == WorkType.Wood ? treeReach : buildReach;
        HashSet<GameObject> failed = new HashSet<GameObject>();
        // The NavMesh is empty for a moment while it is rebuilt after building, so don't give up right away
        float giveUpTime = Time.unscaledTime + 1.5f;
        while (failed.Count < maxAttempts)
        {
            GameObject workslot = StartWalkToSlot(navigation, type, preferred, searchCenter, failed, reach);
            if(workslot == null)
            {
                if(FreeSlots(type).Count == 0 || Time.unscaledTime > giveUpTime)
                {
                    break;
                }
                yield return new WaitForSecondsRealtime(0.1f);
                if(unitStatus.orderId != order)
                {
                    yield break;
                }
                continue;
            }
            WorkAssignScript site = workslot.GetComponent<Durability>().workAssignScript;
            unitStatus.workSlot = workslot;
            unitStatus.currentWorkAssign = site;
            site.activeWalkToPoints.Remove(workslot);

            while (navigation.IsMoving && workslot != null)
            {
                yield return null;
                if(unitStatus.orderId != order)
                {
                    yield break; // The unit got a new order on the way
                }
            }
            if(workslot == null)
            {
                continue; // Destroyed on the way, look for something else
            }
            if(SimpleGoalNavigationScript.FlatDistance(unit.transform.position, workslot.transform.position) <= reach + 0.3f)
            {
                unitStatus.SetState(StateFor(type));
                navigation.FaceTowards(workslot.GetComponent<Durability>().WorkCenter);
                site.OnAssignWork(unit, workslot);
                yield break;
            }
            // Got blocked on the way
            failed.Add(workslot);
            unitStatus.workSlot = null;
            site.activeWalkToPoints.Add(workslot);
        }
        navigation.Stop();
        unitStatus.ClearWork(true);
    }

    private static GameObject StartWalkToSlot(SimpleGoalNavigationScript navigation, WorkType type, GameObject preferred, Vector3 searchCenter, HashSet<GameObject> failed, float reach)
    {
        List<GameObject> candidates = FreeSlots(type).FindAll(slot => !failed.Contains(slot));
        if(type != WorkType.Wood)
        {
            candidates.Sort((a, b) => SimpleGoalNavigationScript.FlatDistance(a.transform.position, searchCenter)
                .CompareTo(SimpleGoalNavigationScript.FlatDistance(b.transform.position, searchCenter)));
        }
        while (candidates.Count > 0)
        {
            int index = candidates.IndexOf(preferred);
            if(index < 0)
            {
                index = type == WorkType.Wood ? Random.Range(0, candidates.Count) : 0;
            }
            GameObject slot = candidates[index];
            candidates.RemoveAt(index);
            float stopAt = slot.GetComponent<Durability>().isDam ? damStopDistance : 0f;
            if(navigation.TryMoveWithinReach(slot.transform.position, reach, stopAt))
            {
                return slot;
            }
        }
        return null;
    }

    // Farming and building: one hit per second until it is done, then on to the next one
    private IEnumerator Working(UnitStatus unitStatus, GameObject workslot, Durability.ResourceType resourceType)
    {
        Durability durability = workslot.GetComponent<Durability>();
        while (durability.GetCurrentDurability() > 0)
        {
            durability.TakeDamage(1, resourceType);
            yield return new WaitForSeconds(1f);
        }
        activeWorkers.Remove(unitStatus);
        SendToWork(unitStatus, workType);
    }
}
