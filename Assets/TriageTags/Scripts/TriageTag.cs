using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A triage tag the trainee can grab from the bag and put on a patient.
[RequireComponent(typeof(XRGrabInteractable))]
public class TriageTag : MonoBehaviour
{
    // Which colour this tag is (uses the same enum as CasualtyData: Green, Yellow, Red, Black).
    public TriageCategory category;

    // How close (in metres) to a patient you must let go for the tag to stick.
    public float attachDistance = 0.6f;

    // The bag slot this tag came from. Set by the slot; hidden from the Inspector.
    [HideInInspector] public TagDispenser dispenser;

    XRGrabInteractable grab;
    bool takenFromBag;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectEntered.AddListener(OnGrabbed);   // picked up
        grab.selectExited.AddListener(OnReleased);   // let go
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        // Only the FIRST grab counts as "taken from the bag".
        if (takenFromBag) return;
        takenFromBag = true;

        transform.SetParent(null);                    // stop moving with the bag
        if (dispenser != null) dispenser.Refill();   // put a new tag in the slot
    }

    void OnReleased(SelectExitEventArgs args)
    {
        CasualtyPatient patient = FindNearestPatient();
        if (patient != null)
            patient.AttachTag(this);   // stick it on the patient
        else
            Destroy(gameObject);       // dropped in the air: remove it
    }

    // Looks at every patient in the scene and returns the closest one within attachDistance.
    CasualtyPatient FindNearestPatient()
    {
        CasualtyPatient nearest = null;
        float bestDistance = attachDistance;

        foreach (CasualtyPatient p in FindObjectsByType<CasualtyPatient>(FindObjectsSortMode.None))
        {
            // Measure to the patient's collider (their body), not to their feet.
            Collider col = p.GetComponent<Collider>();
            Vector3 point = col != null ? col.ClosestPoint(transform.position) : p.transform.position;

            float distance = Vector3.Distance(transform.position, point);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = p;
            }
        }
        return nearest;
    }
}