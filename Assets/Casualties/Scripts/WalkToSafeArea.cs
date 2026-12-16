using UnityEngine;
using UnityEngine.AI;   // NavMesh: lets characters find a path around obstacles

// Makes a walking patient go to the safe area (the green zone) when asked.
// Uses the NavMesh to walk AROUND cars. If the scene has no NavMesh,
// she walks in a straight line instead.
// Put it on the patient's ROOT, next to Casualty Patient.
public class WalkToSafeArea : MonoBehaviour
{
    [Tooltip("Name of the object in the scene she walks to.")]
    public string safeAreaName = "Zone_Green";

    [Tooltip("Metres per second. A normal walk is about 1.2; injured is slower.")]
    public float walkSpeed = 0.8f;

    [Tooltip("How fast she turns (degrees per second).")]
    public float turnSpeed = 180f;

    [Tooltip("She stops when she is this close (in metres) to the centre of the zone.")]
    public float stopDistance = 1.5f;

    Transform target;     // the green zone
    Animator animator;    // on the model child; switches Idle <-> Walk
    NavMeshAgent agent;   // the path-finder (stays null if there is no NavMesh)
    bool walking;         // true while she is on her way

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        GameObject zone = GameObject.Find(safeAreaName);
        if (zone != null)
            target = zone.transform;
        else
            Debug.LogWarning($"{name}: could not find '{safeAreaName}', she can't walk there.");
    }

    // Called by CasualtyPatient when the trainee presses "Ask to walk".
    public void StartWalking()
    {
        if (target == null || walking)
            return;

        // Is there a NavMesh within 2 metres of her feet?
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            // Yes: give her a NavMesh Agent and let it plan the route.
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.Warp(hit.position);              // stand exactly on the NavMesh
            agent.speed = walkSpeed;
            agent.angularSpeed = turnSpeed;
            agent.radius = 0.3f;                   // how wide she is, to keep away from cars
            agent.height = 1.7f;
            agent.stoppingDistance = stopDistance;
            agent.SetDestination(target.position); // Unity finds the path around the cars
        }
        else
        {
            Debug.LogWarning($"{name}: no NavMesh here, walking in a straight line.");
        }

        walking = true;
        animator.SetBool("Walking", true);   // Idle -> Walk animation
    }

    void Update()
    {
        if (!walking)
            return;

        if (agent != null)
            FollowPath();
        else
            WalkStraight();
    }

    // NavMesh version: the agent moves her; we only check if she has arrived.
    void FollowPath()
    {
        // pathPending = Unity is still working out the route.
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            Arrive();
    }

    // Fallback version (no NavMesh): turn and walk straight at the zone.
    void WalkStraight()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude <= stopDistance)
        {
            Arrive();
            return;
        }

        Quaternion faceTarget = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, faceTarget, turnSpeed * Time.deltaTime);
        transform.position += transform.forward * walkSpeed * Time.deltaTime;
    }

    // She's there: stop moving and go back to the idle pose.
    void Arrive()
    {
        walking = false;
        if (agent != null)
            agent.isStopped = true;
        animator.SetBool("Walking", false);   // Walk -> Idle animation
        Debug.Log($"{name} reached {safeAreaName}.");
    }
}