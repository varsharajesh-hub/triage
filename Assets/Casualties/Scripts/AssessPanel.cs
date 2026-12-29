using TMPro;
using UnityEngine;

// The floating panel the trainee uses to assess a patient.
// There is only ONE panel in the scene; it jumps to whichever patient you select.
public class AssessPanel : MonoBehaviour
{
 
    // This lets any script reach the panel with AssessPanel.
    public static AssessPanel Instance;

    // The part of the panel we show/hide. The object this script is on
    // must stay active, otherwise its Awake() would never run.
    public GameObject content;

    public TMP_Text titleText;
    public TMP_Text answerText;

    // Where the panel appears: how far in front of the patient (towards you) and how high.
    public float distanceFromPatient = 0.8f;
    public float height = 1.3f;

    // The patient currently being assessed. "private" by default = not shown in the Inspector.
    CasualtyPatient current;

    // Awake() runs once when the scene starts, before Start().
    void Awake()
    {
        Instance = this;            // register this panel so patients can find it
        content.SetActive(false);   // hidden until a patient is selected
    }

    // Called by a patient when the trainee selects it.
    public void Open(CasualtyPatient patient)
    {
        current = patient;
        titleText.text = $"Case {patient.data.caseNumber}: {patient.data.whatTraineeSees}";
        answerText.text = "Choose a check.";

        // Camera.main = the camera tagged "MainCamera" (the headset camera in the XR rig).
        Transform cam = Camera.main.transform;

        // Direction from the patient towards the trainee, flattened so the panel stays upright.
        Vector3 toPlayer = cam.position - patient.transform.position;
        toPlayer.y = 0;
        toPlayer.Normalize();   // makes the direction exactly 1 metre long

        // Place the panel between patient and trainee, at chest height.
        transform.position = patient.transform.position + toPlayer * distanceFromPatient + Vector3.up * height;

        // Turn the panel so its text faces the trainee.
        Vector3 lookDirection = transform.position - cam.position;
        lookDirection.y = 0;
        transform.rotation = Quaternion.LookRotation(lookDirection);

        content.SetActive(true);
    }

    // Patients call this to show their answer on the panel.
    public void ShowAnswer(string text)
    {
        answerText.text = text;
    }
    
    // Is the panel open for this patient right now?
    public bool IsOpenFor(CasualtyPatient patient)
    {
        return content.activeSelf && current == patient;
    }

    public void Close()
    {
        content.SetActive(false);
        current = null;
    }

    // ----- BUTTONS -----
    // Each button calls one of these, which passes the question on to the current patient.
    // "if (current != null)" stops errors if no patient is selected.
    public void AskToWalk()           { if (current != null) current.AskToWalk(); }
    public void CheckBreathing()      { if (current != null) current.CheckBreathing(); }
    public void OpenAirway()          { if (current != null) current.OpenAirway(); }
    public void CountRespiratoryRate(){ if (current != null) current.CountRespiratoryRate(); }
    public void CheckPerfusion()      { if (current != null) current.CheckPerfusion(); }
    public void GiveCommand()         { if (current != null) current.GiveCommand(); }
}