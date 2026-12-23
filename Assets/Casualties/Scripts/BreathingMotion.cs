using UnityEngine;

// Makes a patient's chest rise and fall at the breathing rate from its CasualtyData.
// Put it on the patient's ROOT (next to Casualty Patient).
public class BreathingMotion : MonoBehaviour
{
    [Tooltip("How much the chest grows on each breath. 0.05 = 5% bigger.")]
    [Range(0f, 0.15f)]
    public float breathDepth = 0.06f;
    [Tooltip("How many degrees the chest lifts on each breath. 0 = no lift.")]
    [Range(0f, 10f)]
    public float chestLift = 4f;
    CasualtyPatient patient;  // to read the data (rate, is breathing?)
    Transform chest;          // the chest bone we will scale
    Vector3 chestStartScale;  // the chest's normal size

    void Start()
    {
        patient = GetComponent<CasualtyPatient>();

        // The Animator is on the model child, so search children too.
        Animator animator = GetComponentInChildren<Animator>();

        // Because the rig is Humanoid, Unity knows which bone is the chest,
        // whatever Mixamo called it. Try UpperChest first, then Chest.
        chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        if (chest == null)
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);

        if (chest != null)
            chestStartScale = chest.localScale;
        else
            Debug.LogWarning($"{name}: no chest bone found, breathing disabled.");
    }

    // LateUpdate runs AFTER the Animator has posed the body this frame,
    // so our breathing is added on top of the writhing animation.
    void LateUpdate()
    {
        if (chest == null || patient == null || patient.data == null)
            return;

        // A patient who isn't breathing doesn't move their chest.
        if (!patient.data.isBreathing || patient.data.respiratoryRate <= 0)
            return;

        // Breaths per minute -> breaths per second.
        // 38 per minute = about 0.63 breaths every second.
        float breathsPerSecond = patient.data.respiratoryRate / 60f;

        // Sin makes a smooth wave from -1 to 1. We turn it into 0 to 1
        // (0 = breathed out, 1 = breathed in).
        float wave = (Mathf.Sin(Time.time * breathsPerSecond * 2f * Mathf.PI) + 1f) / 2f;

        // Grow the chest wider (x) and deeper (z), but not longer (y).
        float grow = 1f + wave * breathDepth;
        chest.localScale = new Vector3(
            chestStartScale.x * grow,
            chestStartScale.y,
            chestStartScale.z * grow);

        // Arch the chest up a little on each breath in. The shoulders, arms and
        // head follow it. The Animator resets the pose every frame, so this
        // never builds up.
        chest.Rotate(-wave * chestLift, 0f, 0f, Space.Self);
    }
}