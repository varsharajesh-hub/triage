using UnityEngine;

// Makes a walking patient go to the safe area (the green zone) when asked.
// Put it on the patient's ROOT, next to Casualty Patient.
public class WalkToSafeArea : MonoBehaviour
{
    [Tooltip("Name of the object in the scene she walks to.")]
    public string safeAreaName = "Zone_Green";

    [Tooltip("Metres per second. A normal walk is about 1.2; injured is slower.")]
    public float walkSpeed = 0.8f;

    [Tooltip("How fast she turns to face the safe area (degrees per second).")]
    public float turnSpeed = 180f;

    [Tooltip("She stops when she is this close (in metres) to the centre of the zone.")]
    public float stopDistance = 1.5f;

    Transform target;   // the green zone
    Animator animator;  // on the model child; switches Idle <-> Walk
    bool walking;       // true while she is on her way

    void Start()
    {
        animator = GetComponentInChildren<Animator>();

        // Find the zone by its name in the scene (it's inside Crash_Environment).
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

        walking = true;
        animator.SetBool("Walking", true);   // Idle -> Walk animation
    }

    void Update()
    {
        if (!walking)
            return;

        // Direction from her to the zone, flat on the ground (ignore height).
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        // Close enough? Stop and go back to the idle pose.
        if (toTarget.magnitude <= stopDistance)
        {
            walking = false;
            animator.SetBool("Walking", false);   // Walk -> Idle animation
            Debug.Log($"{name} reached {safeAreaName}.");
            return;
        }

        // Turn smoothly to face the zone...
        Quaternion faceTarget = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, faceTarget, turnSpeed * Time.deltaTime);

        // ...and step forward. Time.deltaTime makes the speed the same on fast and slow computers.
        transform.position += transform.forward * walkSpeed * Time.deltaTime;
    }
}