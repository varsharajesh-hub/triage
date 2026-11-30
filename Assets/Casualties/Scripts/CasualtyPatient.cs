using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;               // VR interaction events
using UnityEngine.XR.Interaction.Toolkit.Interactables; // XRSimpleInteractable

// Goes on the root of every patient prefab. Answers the START checks using its data file.
public class CasualtyPatient : MonoBehaviour
{
    public CasualtyData data;

    void Awake()
    {
        // Make the patient selectable in VR. We add the component from code so that
        // EVERY case works automatically, without editing each prefab.
        // It uses the patient's collider(s) to know what you're pointing at.
        XRSimpleInteractable interactable = GetComponent<XRSimpleInteractable>();
        if (interactable == null)
            interactable = gameObject.AddComponent<XRSimpleInteractable>();

        // When the trainee selects this patient (points + trigger), run OnSelected.
        interactable.selectEntered.AddListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (AssessPanel.Instance != null)
            AssessPanel.Instance.Open(this);
    }

    // One place that both logs the answer AND shows it on the panel.
    void Say(string text)
    {
        Debug.Log($"Case {data.caseNumber}: {text}");
        if (AssessPanel.Instance != null)
            AssessPanel.Instance.ShowAnswer(text);
    }

    // ----- START CHECKS (same as before, but using Say) -----

    [ContextMenu("1. Ask to walk")]
    public void AskToWalk()
    {
        if (data.canWalk)
            Say("The patient stands up and walks.");
        else
            Say("The patient cannot walk.");
    }

    [ContextMenu("2. Check breathing")]
    public void CheckBreathing()
    {
        if (data.isBreathing)
            Say("The patient is breathing.");
        else
            Say("The patient is NOT breathing.");
    }

    [ContextMenu("3. Count respiratory rate")]
    public void CountRespiratoryRate()
    {
        Say($"Respiratory rate: {data.respiratoryRate}/min.");
    }

    [ContextMenu("4. Check perfusion")]
    public void CheckPerfusion()
    {
        string pulse = data.radialPulsePresent ? "present" : "absent";
        Say($"Radial pulse {pulse}, capillary refill {data.capillaryRefillSeconds} s.");
    }

    [ContextMenu("5. Give command")]
    public void GiveCommand()
    {
        if (data.followsCommands)
            Say("The patient squeezes your hand.");
        else
            Say("The patient does not respond.");
    }
}