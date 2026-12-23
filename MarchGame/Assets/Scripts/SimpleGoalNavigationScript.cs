using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class SimpleGoalNavigationScript : MonoBehaviour
{
    private const int roadArea = 1 << 0;
    private const int grassArea = 1 << 4;
    private const float arriveDistance = 0.1f;
    private const float progressCheckInterval = 0.5f;
    private const int maxFailedChecks = 4;

    private NavMeshAgent agent;
    private Animator animator;
    [SerializeField] private GameObject unit;

    public bool isMovingRight = true;
    public float normalSpeed = 5f;
    public float slowSpeed = 3f;
    public bool inMenu = false;

    private Vector3 destination;
    private float stopDistance;
    private float targetSpeed;

    // Progress check, so a blocked unit never keeps walking on the spot
    private float progressTimer;
    private int failedChecks;
    private Vector3 lastCheckedPosition;

    public bool IsMoving { get; private set; }

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        // Units walk through each other: pushing each other aside made groups stutter
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        agent.acceleration = 30f;
        targetSpeed = slowSpeed;
    }

    void Start()
    {
        if(inMenu)
        {
            StartCoroutine(menuRoam());
        }
    }

    void Update()
    {
        if(Time.deltaTime == 0f)
        {
            return;
        }
        if(!agent.isOnNavMesh)
        {
            // Happens while the NavMesh is rebuilt or when the ground below was flooded
            if(NavMesh.SamplePosition(transform.position, out NavMeshHit ground, 3f, NavMesh.AllAreas))
            {
                agent.Warp(ground.position);
            }
            return;
        }
        AdjustSpeedBasedOnNavMeshArea();
        if(!IsMoving || agent.pathPending)
        {
            return;
        }

        if(agent.hasPath && agent.remainingDistance <= Mathf.Max(arriveDistance, stopDistance))
        {
            Stop();
            return;
        }
        if(!agent.hasPath && FlatDistance(transform.position, destination) <= Mathf.Max(0.3f, stopDistance))
        {
            Stop();
            return;
        }
        CheckProgress();
        if(IsMoving && Mathf.Abs(agent.velocity.x) > 0.3f)
        {
            SetFacing(agent.velocity.x > 0);
        }
    }

    void AdjustSpeedBasedOnNavMeshArea()
    {
        if(NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 1f, NavMesh.AllAreas))
        {
            if(hit.mask == roadArea)
            {
                targetSpeed = normalSpeed;
            }
            else if(hit.mask == grassArea)
            {
                targetSpeed = slowSpeed;
            }
        }
        // Blend, so crossing the edge of a road does not jerk
        agent.speed = Mathf.MoveTowards(agent.speed, targetSpeed, 8f * Time.deltaTime);
    }

    void CheckProgress()
    {
        progressTimer += Time.deltaTime;
        if(progressTimer < progressCheckInterval)
        {
            return;
        }
        progressTimer = 0f;
        bool moved = FlatDistance(transform.position, lastCheckedPosition) > 0.1f;
        lastCheckedPosition = transform.position;
        if(moved)
        {
            failedChecks = 0;
            return;
        }
        failedChecks++;
        if(failedChecks >= maxFailedChecks)
        {
            Stop();
            return;
        }
        // The path gets lost when the NavMesh is rebuilt, so ask for a new one
        agent.SetDestination(destination);
    }

    private void StartMoving(Vector3 target, float stopAt)
    {
        destination = target;
        stopDistance = stopAt;
        progressTimer = 0f;
        failedChecks = 0;
        lastCheckedPosition = transform.position;
        IsMoving = true;
        animator.SetBool("walking", true);
    }

    // Walks as close as possible to the target
    public void MoveTo(Vector3 target)
    {
        target.z = 0;
        StartMoving(target, 0f);
        if(agent.isOnNavMesh)
        {
            agent.SetDestination(target);
        }
    }

    // Walks to the target only if the unit can get within reach of it
    public bool TryMoveWithinReach(Vector3 target, float reach, float stopAt = 0f)
    {
        target.z = 0;
        if(!agent.isOnNavMesh || !NavMesh.SamplePosition(target, out NavMeshHit hit, reach, NavMesh.AllAreas))
        {
            return false;
        }
        NavMeshPath path = new NavMeshPath();
        if(!agent.CalculatePath(hit.position, path) || path.corners.Length == 0)
        {
            return false;
        }
        Vector3 end = path.corners[path.corners.Length - 1];
        if(FlatDistance(end, target) > reach)
        {
            return false;
        }
        StartMoving(end, stopAt);
        agent.SetPath(path);
        return true;
    }

    public void Stop()
    {
        IsMoving = false;
        animator.SetBool("walking", false);
        if(agent.isOnNavMesh)
        {
            agent.ResetPath();
        }
    }

    public void SetFacing(bool right)
    {
        isMovingRight = right;
        unit.transform.rotation = Quaternion.Euler(0f, right ? 0f : 180f, 0f);
    }

    public void FaceTowards(Vector3 target)
    {
        float difference = target.x - transform.position.x;
        if(Mathf.Abs(difference) > 0.2f)
        {
            SetFacing(difference > 0);
        }
    }

    public static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(a, b);
    }

    IEnumerator menuRoam()
    {
        float minX = 4f, maxX = 30f;
        float minY = 0f, maxY = 12f;

        while (true)
        {
            MoveTo(new Vector3(Random.Range(minX, maxX), Random.Range(minY, maxY), 0f));

            yield return new WaitForSeconds(10);
        }
    }
}
