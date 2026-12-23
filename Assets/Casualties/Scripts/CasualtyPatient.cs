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
    // Start runs after the spawner has given us our data.
    void Start()
    {
        PlayLoopSound();
    }

    // Plays this case's sound on repeat, coming from the patient.
    void PlayLoopSound()
    {
        // No sound chosen for this case: stay silent.
        if (data == null || data.loopSound == null)
            return;

        // Add a speaker to the patient from code, so no prefab needs changing.
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = data.loopSound;
        source.volume = data.soundVolume;
        source.loop = true;

        // 3D sound: louder when close, silent when far away.
        source.spatialBlend = 1f;                       // 0 = flat, 1 = fully 3D
        source.rolloffMode = AudioRolloffMode.Linear;   // fades evenly
        source.minDistance = 1f;                        // full volume within 1 m
        source.maxDistance = 12f;                       // silent beyond 12 m

        // Start at a random point so patients don't sound in sync.
        source.time = Random.Range(0f, data.loopSound.length);
        source.Play();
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

    // The tag currently on this patient (null = not triaged yet).
    TriageTag currentTag;

    // Called by a tag when the trainee lets go of it near this patient.
    public void AttachTag(TriageTag tag)
    {
        // Changing your mind: remove the old tag first.
        if (currentTag != null)
            Destroy(currentTag.gameObject);
        currentTag = tag;

        // Stick the tag to the patient so it moves with them, and stop it being grabbed again.
        tag.transform.SetParent(transform, true);
        tag.GetComponent<XRGrabInteractable>().enabled = false;

        // Compare the trainee's decision with the answer key.
        bool correct = tag.category == data.expectedCategory;
        string result = correct ? "CORRECT" : "WRONG";
        Debug.Log($"Case {data.caseNumber}: tagged {tag.category} (expected {data.expectedCategory}): {result}");
    }

    // ----- START CHECKS (same as before, but using Say) -----

        public void AskToWalk()
    {
        if (data.canWalk)
        {
            // Use this case's own line if it has one, otherwise the default.
            if (string.IsNullOrEmpty(data.walkReply))
                Say("The patient stands up and walks.");
            else
                Say(data.walkReply);

            // If this patient can walk to the safe area, send them there.
            WalkToSafeArea walker = GetComponent<WalkToSafeArea>();
            if (walker != null)
                walker.StartWalking();
        }
        else
        {
            Say("The patient cannot walk.");
        }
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