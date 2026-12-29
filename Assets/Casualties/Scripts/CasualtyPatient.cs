using System.Collections;   // needed for coroutines (code that can wait)
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;               // VR interaction events
using UnityEngine.XR.Interaction.Toolkit.Interactables; // XRSimpleInteractable

// Goes on the root of every patient prefab. Answers the START checks using its data file.
public class CasualtyPatient : MonoBehaviour
{
    public CasualtyData data;

    XRSimpleInteractable interactable;   // lets the controllers select this patient

    // While this patient's panel is open, stop the controllers from selecting them.
    // Otherwise the controller "touches" the patient and its ray can't press buttons.
    void LateUpdate()
    {
        AssessPanel panel = AssessPanel.Instance;
        bool usingPanel = panel != null
            && panel.IsOpenFor(this)
            // If the patient walks away (Case 8), let them be selected again.
            && Vector3.Distance(panel.transform.position, transform.position) < 2f;

        // Wait until the trainee lets go of the grip before switching off.
        if (usingPanel && interactable.isSelected)
            return;

        interactable.enabled = !usingPanel;
    }

    void Awake()
    {
        // Make the patient selectable in VR. We add the component from code so that
        // EVERY case works automatically, without editing each prefab.
        // It uses the patient's collider(s) to know what you're pointing at.
                // Controllers ignore "trigger" colliders, so make sure the patient's own
        // box is solid. The timer uses a separate sphere, so it still works.
        foreach (Collider box in GetComponents<Collider>())
            box.isTrigger = false;

        interactable = GetComponent<XRSimpleInteractable>();
        if (interactable == null)
            interactable = gameObject.AddComponent<XRSimpleInteractable>();

        // When the trainee selects this patient (points + trigger), run OnSelected.
        interactable.selectEntered.AddListener(OnSelected);
    }
    // Start runs after the spawner has given us our data.
       AudioSource background;   // repeats: crying, moaning...
    AudioSource voice;        // plays one action clip at a time
    Coroutine voiceRoutine;   // the clip playing now (null = none)
    bool hasGreeted;          // so the approach line only plays once

    // Start runs after the spawner has given us our data.
    void Start()
    {
        if (data == null)
            return;

        background = MakeSpeaker(data.soundVolume, true);
        voice = MakeSpeaker(data.clipVolume, false);

        if (data.loopSound != null)
        {
            background.clip = data.loopSound;
            // Start at a random point so patients don't sound in sync.
            background.time = Random.Range(0f, data.loopSound.length * 0.9f);
            background.Play();
        }
    }

    // Adds a 3D speaker to the patient: louder when close, silent beyond 12 m.
    AudioSource MakeSpeaker(float volume, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = volume;
        source.loop = loop;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = 12f;
        return source;
    }

    // Plays an action clip. A new clip interrupts the old one.
    void PlayClip(AudioClip clip)
    {
        if (clip == null || voice == null)
            return;

        if (voiceRoutine != null)
            StopCoroutine(voiceRoutine);
        voiceRoutine = StartCoroutine(PlayThenResume(clip));
    }

    // Pause the background, play the clip, wait for it to end, then resume.
    IEnumerator PlayThenResume(AudioClip clip)
    {
        background.Pause();
        voice.clip = clip;
        voice.Play();
        yield return new WaitForSeconds(clip.length);
        background.UnPause();
        voiceRoutine = null;
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (AssessPanel.Instance != null)
            AssessPanel.Instance.Open(this);

        if (!hasGreeted)
        {
            hasGreeted = true;
            PlayClip(data.approachClip);
        }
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
                // Tell this patient's timers that the decision is made.
        // Each prefab has two timers, so we stop them all.
        foreach (PatientTriageTimer timer in GetComponentsInChildren<PatientTriageTimer>(true))
            timer.PlaceBand(BandFor(tag.category));
    }

        // Our tags use TriageCategory and the timer uses TriageBand.
    // This translates one into the other.
    TriageBand BandFor(TriageCategory category)
    {
        switch (category)
        {
            case TriageCategory.Green:  return TriageBand.Green;
            case TriageCategory.Yellow: return TriageBand.Yellow;
            case TriageCategory.Red:    return TriageBand.Red;
            case TriageCategory.Black:  return TriageBand.Black;
            default:                    return TriageBand.None;
        }
    }

    // ----- START CHECKS (same as before, but using Say) -----

        public void AskToWalk()
    {
        PlayClip(data.walkClip);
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
        // Has the trainee opened this patient's airway yet?
    bool airwayOpened;

    // True if they were always breathing, or if opening the airway helped.
    public bool IsBreathingNow =>
        data.isBreathing || (airwayOpened && data.breathesAfterAirwayRepositioning);

    // After opening the airway we use that sound instead of the normal one.
    AudioClip BreathingSound => airwayOpened ? data.airwayClip : data.breathingClip;

    [ContextMenu("2. Check breathing")]
    public void CheckBreathing()
    {
        PlayClip(BreathingSound);
        if (IsBreathingNow)
            Say("The patient is breathing.");
        else
            Say("The patient is NOT breathing.");
    }

    [ContextMenu("2b. Open airway")]
    public void OpenAirway()
    {
        // START only opens the airway if the patient isn't breathing.
        if (data.isBreathing)
        {
            Say("The patient is already breathing.");
            return;   // stop here
        }

        airwayOpened = true;
        PlayClip(BreathingSound);
        if (IsBreathingNow)
            Say("You open the airway. The patient starts breathing.");
        else
            Say("You open the airway. The patient is still NOT breathing.");
    }

    [ContextMenu("3. Count respiratory rate")]
    public void CountRespiratoryRate()
    {
        PlayClip(BreathingSound);
        if (IsBreathingNow)
            Say($"Respiratory rate: {data.respiratoryRate}/min.");
        else
            Say("No breaths to count. The patient is not breathing.");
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
        PlayClip(data.commandClip);
        if (data.followsCommands)
            Say("The patient squeezes your hand.");
        else
            Say("The patient does not respond.");
    }
}