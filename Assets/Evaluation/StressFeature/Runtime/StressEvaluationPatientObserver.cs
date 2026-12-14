using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mci.Evaluation
{
    // Reads the existing AttachTag behaviour: that method parents TriageTag to the patient.
    // Never edits patient data, tag components, spawn points, or the team's scripts.
    [DisallowMultipleComponent]
    public sealed class StressEvaluationPatientObserver : MonoBehaviour
    {
        public CasualtySpawner spawner;
        public StressEvaluationSession session;
        private CasualtyPatient[] patients = Array.Empty<CasualtyPatient>();
        private readonly Dictionary<int,string> lastSeen = new Dictionary<int,string>();
        public string ScenarioName => spawner != null && spawner.scenario != null ? spawner.scenario.scenarioName : "";

        public List<EvaluationCase> CaptureCases()
        {
            if (spawner == null || spawner.scenario == null) throw new InvalidOperationException("Assign CasualtySpawner with a Scenario.");
            if (!spawner.isActiveAndEnabled) throw new InvalidOperationException("CasualtySpawner is disabled.");
            patients = spawner.GetComponentsInChildren<CasualtyPatient>(false);
            if (patients.Length == 0) throw new InvalidOperationException("No active patients have spawned. Check the Console first.");
            lastSeen.Clear();
            var result = new List<EvaluationCase>();
            var ids = new HashSet<int>();
            foreach (var data in spawner.scenario.casualties)
            {
                if (data == null) throw new InvalidOperationException("The scenario contains an empty case entry.");
                if (!ids.Add(data.caseNumber)) throw new InvalidOperationException("Duplicate case number in scenario: " + data.caseNumber);
                int count=0;
                foreach (var patient in patients) if (patient != null && patient.data != null && patient.data.caseNumber == data.caseNumber) count++;
                if (count > 1) throw new InvalidOperationException("Multiple spawned patients share case number " + data.caseNumber);
                result.Add(new EvaluationCase {caseNumber=data.caseNumber,expectedCategory=data.expectedCategory.ToString(),spawned=count==1});
            }
            result.Sort((a,b) => a.caseNumber.CompareTo(b.caseNumber));
            return result;
        }

        public void CheckInitialTags()
        {
            foreach (var patient in patients)
            {
                if (patient == null) continue;
                if (AttachedTag(patient) != null) session.RecordTechnicalIssue("tag_present_before_assessment_start");
            }
        }

        private void Update() { if (session != null && session.IsRunning) PollTags(); }

        public void PollTags()
        {
            if (session == null || !session.IsRunning) return;
            foreach (var patient in patients)
            {
                if (patient == null || patient.data == null) continue;
                var tag = AttachedTag(patient);
                if (tag == null) continue;
                int id = patient.data.caseNumber;
                string category = tag.category.ToString();
                if (lastSeen.TryGetValue(id,out string previous) && previous == category) continue;
                lastSeen[id]=category;
                session.RecordTag(id,category);
            }
        }

        private static TriageTag AttachedTag(CasualtyPatient patient)
        {
            TriageTag result=null;
            foreach (var tag in patient.GetComponentsInChildren<TriageTag>(false))
                if (tag.transform.parent == patient.transform) result=tag;
            return result;
        }
    }
}
