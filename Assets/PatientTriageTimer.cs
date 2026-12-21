using System;
using UnityEngine;
using TMPro;

public enum TriageBand { None, Green, Yellow, Red, Black }

public class PatientTriageTimer : MonoBehaviour
{
    [Header("Timing")]
    public float assessmentSeconds = 60f;   // change to 30 for expert mode
    public float warningSeconds = 10f;

    [Header("UI (optional)")]
    public TMP_Text timerText;
    public GameObject timerCanvas;

    public event Action<PatientTriageTimer> TimeExpired;
    public event Action<PatientTriageTimer, TriageBand> BandPlaced;

    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }
    public bool TimedOut { get; private set; }
    public float TimeRemaining { get; private set; }
    public float TimeUsed => assessmentSeconds - TimeRemaining;
    public TriageBand PlacedBand { get; private set; } = TriageBand.None;

    // Every assessment action should check this first
    public bool CanAssess => IsRunning && !IsFinished;

    void Start()
    {
        TimeRemaining = assessmentSeconds;
        if (timerCanvas) timerCanvas.SetActive(false);
        Refresh();
    }

    void Update()
    {
        if (!IsRunning) return;
        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f) { TimeRemaining = 0f; Expire(); }
        Refresh();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) StartTimer();
    }

    [ContextMenu("Test: Start Timer")]
    public void StartTimer()
    {
        Debug.Log("START TIMER CALLED: " + gameObject.name);

        if (IsRunning || IsFinished)
        {
            Debug.LogWarning(gameObject.name +
                " Timer already running or finished!");
            return;
        }

        IsRunning = true;

        if (timerCanvas != null)
        {
            timerCanvas.SetActive(true);

            Debug.Log("CANVAS ACTIVATED: " + timerCanvas.name);
        }
        else
        {
            Debug.LogError(gameObject.name +
                " HAS NO TIMER CANVAS ASSIGNED!");
        }

        if (timerText != null)
        {
            Debug.Log("TEXT FOUND: " + timerText.name);
        }
        else
        {
            Debug.LogError(gameObject.name +
                " HAS NO TIMER TEXT ASSIGNED!");
        }

        Refresh();
    }
    public bool PlaceBand(TriageBand band)
    {
        if (!IsRunning) return false;       // not started, or time already up
        PlacedBand = band;
        IsRunning = false;
        IsFinished = true;
        Refresh();
        BandPlaced?.Invoke(this, band);
        return true;
    }

    [ContextMenu("Test: Place Red Band")]
    void TestPlaceRed() { PlaceBand(TriageBand.Red); }

    void Expire()
    {
        IsRunning = false;
        IsFinished = true;
        TimedOut = true;
        Refresh();
        TimeExpired?.Invoke(this);
    }

    void Refresh()
    {
        if (!timerText) return;
        if (TimedOut)
        {
            timerText.text = "TIME UP";
            timerText.color = Color.red;
        }
        else if (IsFinished)
        {
            timerText.text = PlacedBand.ToString();
            timerText.color = Color.white;
        }
        else
        {
            timerText.text = Mathf.CeilToInt(TimeRemaining) + "s";
            timerText.color = TimeRemaining <= warningSeconds ? Color.red : Color.white;
        }
    }
}