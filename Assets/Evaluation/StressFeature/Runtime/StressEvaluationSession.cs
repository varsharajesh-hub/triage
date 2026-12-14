using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace Mci.Evaluation
{
    [DisallowMultipleComponent]
    public sealed class StressEvaluationSession : MonoBehaviour
    {
        [Header("Prototype presentation")]
        [Tooltip("Desktop mouse form for testing while XR input is being fixed. Turn off to use the world-space panel.")]
        public bool desktopPreview = true;
        public string softwareVersion = "prototype-2.1";
        [Tooltip("Result folders use the computer's local date, this label and the next test number, e.g. 2026-12-14_Test1. Set before Play.")]
        public string testLabel = "Test";
        public StressEvaluationPatientObserver patientObserver;
        public Camera viewCamera;

        [Header("Integration events - connect the team's existing timer/session flow here")]
        public UnityEvent onAssessmentStarted = new UnityEvent();
        public UnityEvent onAssessmentFinished = new UnityEvent();
        public UnityEvent onResultsSaved = new UnityEvent();

        [SerializeField] private string status;
        [SerializeField] private string outputDirectory;
        public EvaluationRun Run { get; private set; }
        public string Error { get; private set; } = "";
        public bool ResultsSaved { get; private set; }
        public event Action Changed;
        public bool IsRating => Run != null && (Run.status == "awaiting_baseline" || Run.status == "awaiting_post_rating");
        public bool IsWorkload => Run != null && Run.status == "awaiting_workload";
        public bool ShowForm => EvaluationQuestionnaire.ShowForm(Run,ResultsSaved);
        public bool IsRunning => Run != null && Run.status == "running";
        public string OutputDirectory => outputDirectory;
        private bool closing;

        private static string Utc() => DateTime.UtcNow.ToString("O");
        private static double Tick() => Time.realtimeSinceStartupAsDouble;

        private void Start()
        {
            Run = new EvaluationRun {createdUtc=Utc(), softwareVersion=softwareVersion,
                scene=gameObject.scene.name};
            try
            {
                outputDirectory = CreateTestDirectory(
                    Path.Combine(Application.persistentDataPath,"MCI_Evaluation"),testLabel,DateTime.Now);
            }
            catch (Exception e)
            {
                // Keep a unique fallback so a failed friendly-folder allocation cannot
                // overwrite an existing test; SaveCheckpoint reports any write failure.
                outputDirectory = Path.Combine(Application.persistentDataPath,"MCI_Evaluation",Run.sessionId);
                Run.AddIssue("friendly_folder_creation_failed");
                Debug.LogWarning("[MCI Evaluation] Could not allocate the named test folder: " + e.Message,this);
            }
            status = Run.status;
            SaveCheckpoint();
            Notify();
        }

        public static string CreateTestDirectory(string parent, string label, DateTime localDate)
        {
            // Restricted label characters work on Windows as well as macOS/Linux.
            var safe=new StringBuilder();
            foreach(char c in (label ?? "").Trim())
            {
                if(safe.Length>=40) break;
                if(char.IsLetterOrDigit(c) || c=='_' || c=='-') safe.Append(c);
                else safe.Append('_');
            }
            if(safe.Length==0) safe.Append("Test");
            string prefix=localDate.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)+"_"+safe;
            Directory.CreateDirectory(parent);
            long next=1;
            foreach(string existing in Directory.EnumerateFileSystemEntries(parent))
            {
                string name=Path.GetFileName(existing);
                if(!name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) continue;
                long number;
                if(long.TryParse(name.Substring(prefix.Length),System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture,out number) && number>=next && number<long.MaxValue)
                    next=number+1;
            }
            while(true)
            {
                string folder=Path.Combine(parent,prefix+next.ToString(System.Globalization.CultureInfo.InvariantCulture));
                if(!Directory.Exists(folder) && !File.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                    // Claim the initial checkpoint exclusively. Another recording process
                    // that raced for the same folder must pick a different number.
                    try
                    {
                        using(var claim=new FileStream(Path.Combine(folder,"session.json"),FileMode.CreateNew,FileAccess.Write)) { }
                        return folder;
                    }
                    catch(IOException)
                    {
                        if(!File.Exists(Path.Combine(folder,"session.json"))) throw;
                    }
                }
                next=checked(next+1);
            }
        }

        public bool SubmitRating(int rating)
        {
            if (Run == null) return false;
            Error = "";
            try
            {
                if (Run.status == "awaiting_baseline")
                {
                    if (patientObserver == null) throw new InvalidOperationException("Assign the Patient Observer before starting.");
                    var snapshot = patientObserver.CaptureCases();
                    Run.scenario = patientObserver.ScenarioName;
                    Run.StartAssessment(rating,snapshot,Utc(),Tick());
                    foreach (var c in snapshot) if (!c.spawned) Run.AddIssue("case_" + c.caseNumber + "_not_spawned");
                    patientObserver.CheckInitialTags();
                    SaveCheckpoint();
                    Notify();
                    onAssessmentStarted.Invoke();
                    return true;
                }
                if (Run.status == "awaiting_post_rating")
                {
                    Run.Complete(rating,Utc());
                    SaveCheckpoint();
                    Notify();
                    return true;
                }
                return false;
            }
            catch (Exception e)
            {
                Error = e.Message;
                Debug.LogError("[MCI Evaluation] " + e.Message,this);
                Notify();
                return false;
            }
        }

        public bool SubmitWorkload(int value)
        {
            if (!IsWorkload) return false;
            try
            {
                Error = "";
                Run.SubmitWorkload(Run.NextWorkloadIndex,value,Utc());
                if (IsWorkload) SaveCheckpoint(); else SaveResults();
                Notify(); return true;
            }
            catch (Exception e)
            {
                Error=e.Message; Debug.LogError("[MCI Evaluation] " + Error,this); Notify(); return false;
            }
        }

        public void FinishAssessment() => Finish(-1);

        // Optional later integration: pass the existing timer's elapsed seconds here.
        public void FinishAssessmentWithElapsedSeconds(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
            { Error = "Elapsed seconds must be a finite non-negative value."; Notify(); return; }
            Finish(seconds);
        }

        private void Finish(double externalSeconds)
        {
            if (!IsRunning) return;
            patientObserver.PollTags();
            Run.FinishAssessment(Utc(),Tick(),externalSeconds);
            SaveCheckpoint();
            Notify();
            onAssessmentFinished.Invoke();
        }

        public void RecordTag(int caseNumber, string category)
        {
            if (!IsRunning) return;
            Run.RecordTag(caseNumber,category,Tick());
            SaveCheckpoint();
            Notify();
        }

        public void RecordTechnicalIssue(string reason)
        {
            if (Run == null || ResultsSaved) return;
            Run.AddIssue(reason);
            SaveCheckpoint();
        }

        public void SaveResults()
        {
            if (Run == null) return;
            if (Run.status != "completed" && Run.status != "completed_with_issues" && Run.status != "interrupted") return;
            try
            {
                Directory.CreateDirectory(outputDirectory);
                File.WriteAllText(Path.Combine(outputDirectory,"session.json"),JsonUtility.ToJson(Run,true),new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory,"session.csv"),Run.SummaryCsv(),new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory,"cases.csv"),Run.CasesCsv(),new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory,"workload.csv"),Run.WorkloadCsv(),new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(outputDirectory,"phase_events.csv"),Run.PhaseEventsCsv(),new UTF8Encoding(false));
                bool firstSave = !ResultsSaved;
                ResultsSaved = true;
                Error = "";
                Debug.Log("[MCI Evaluation] Results saved: " + outputDirectory,this);
                if (firstSave) onResultsSaved.Invoke();
            }
            catch (Exception e)
            {
                Error = "Could not save results: " + e.Message;
                Debug.LogError("[MCI Evaluation] " + Error,this);
            }
            Notify();
        }

        private void SaveCheckpoint()
        {
            if (Run == null) return;
            try
            {
                Directory.CreateDirectory(outputDirectory);
                File.WriteAllText(Path.Combine(outputDirectory,"session.json"),JsonUtility.ToJson(Run,true),new UTF8Encoding(false));
            }
            catch (Exception e)
            { Error = "Could not save checkpoint: " + e.Message; Debug.LogWarning("[MCI Evaluation] " + Error,this); }
        }

        private void Notify() { if (Run != null) status=Run.status; Changed?.Invoke(); }
        private void OnApplicationPause(bool paused) { if (paused) RecordTechnicalIssue("application_paused"); }
#if UNITY_EDITOR
        private void OnEnable() { UnityEditor.EditorApplication.pauseStateChanged += OnEditorPauseChanged; }
        private void OnDisable() { UnityEditor.EditorApplication.pauseStateChanged -= OnEditorPauseChanged; }
        private void OnEditorPauseChanged(UnityEditor.PauseState state)
        {
            if (Application.isPlaying && state == UnityEditor.PauseState.Paused) RecordTechnicalIssue("editor_paused");
        }
#endif
        private void OnApplicationQuit() => CloseRun();
        private void OnDestroy() => CloseRun();

        private void CloseRun()
        {
            if (closing || Run == null || ResultsSaved) return;
            closing = true;
            // Stopping Play is an interruption, never a successful completed assessment.
            if (Run.status != "completed" && Run.status != "completed_with_issues")
                Run.Interrupt("session_closed_before_export",Utc(),Tick());
            SaveResults();
        }
    }
}
