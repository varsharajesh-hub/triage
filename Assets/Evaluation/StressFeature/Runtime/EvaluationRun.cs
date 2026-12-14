using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mci.Evaluation
{
    [Serializable]
    public sealed class EvaluationCase
    {
        public int caseNumber;
        public string expectedCategory;
        public bool spawned;
        public string selectedCategory = "";
        public int revisions;
        public double firstTagSeconds = -1;
        public double lastTagSeconds = -1;
        public bool IsAnswered => !string.IsNullOrEmpty(selectedCategory);
        public bool IsCorrect => IsAnswered && selectedCategory == expectedCategory;
    }

    // Plain C# data and state: no changes to the team's casualty scripts.
    [Serializable]
    public sealed class EvaluationRun
    {
        public string schemaVersion = "2";
        public string sessionId = Guid.NewGuid().ToString("N");
        public string scenario = "";
        public string softwareVersion = "";
        public string scene = "";
        public string createdUtc = "";
        public string baselineUtc = "";
        public string assessmentStartedUtc = "";
        public string assessmentFinishedUtc = "";
        public string postRatingUtc = "";
        public string workloadCompletedUtc = "";
        public string workloadMethod = "raw_tlx_unweighted_0_100_step_5";
        public int[] workloadRatings = { -1, -1, -1, -1, -1, -1 };
        public string[] workloadRatingUtc = { "", "", "", "", "", "" };
        public int NextWorkloadIndex
        {
            get { for (int i=0;i<workloadRatings.Length;i++) if (workloadRatings[i]<0) return i; return -1; }
        }
        public double RawTlx
        {
            get { if (NextWorkloadIndex>=0) return -1; double sum=0; foreach (int v in workloadRatings) sum+=v; return sum/6.0; }
        }
        public string status = "awaiting_baseline";
        public string timerMode = "background_no_countdown";
        public string elapsedSource = "local_wall_clock";
        public int stressBefore = -1;
        public int stressAfter = -1;
        public double elapsedSeconds = -1;
        public List<EvaluationCase> cases = new List<EvaluationCase>();
        public List<string> technicalIssues = new List<string>();
        [NonSerialized] private double startedTick;

        public int AnsweredCount
        {
            get { int n = 0; foreach (var c in cases) if (c.IsAnswered) n++; return n; }
        }
        public int CorrectCount
        {
            get { int n = 0; foreach (var c in cases) if (c.IsCorrect) n++; return n; }
        }
        public int SpawnedCount
        {
            get { int n = 0; foreach (var c in cases) if (c.spawned) n++; return n; }
        }

        public void StartAssessment(int rating, List<EvaluationCase> caseList, string utc, double tick)
        {
            RequireRating(rating);
            if (status != "awaiting_baseline") throw new InvalidOperationException("Assessment has already started.");
            if (caseList == null || caseList.Count == 0) throw new InvalidOperationException("No configured cases found.");
            var ids = new HashSet<int>();
            foreach (var c in caseList)
            {
                if (c == null || !ids.Add(c.caseNumber)) throw new InvalidOperationException("Case numbers must be unique.");
                if (!ValidCategory(c.expectedCategory)) throw new InvalidOperationException("Invalid answer key category.");
            }
            cases = caseList;
            stressBefore = rating;
            baselineUtc = assessmentStartedUtc = utc;
            startedTick = tick;
            status = "running";
        }

        public void RecordTag(int caseNumber, string category, double tick)
        {
            if (status != "running") return;
            if (!ValidCategory(category)) throw new ArgumentException("Unknown triage category.");
            var c = cases.Find(x => x.caseNumber == caseNumber);
            if (c == null) return;
            if (c.selectedCategory == category) return;
            double elapsed = Math.Max(0, tick - startedTick);
            if (c.IsAnswered) c.revisions++;
            else c.firstTagSeconds = elapsed;
            c.selectedCategory = category;
            c.lastTagSeconds = elapsed;
        }

        public void FinishAssessment(string utc, double tick, double externalElapsed = -1)
        {
            if (status != "running") throw new InvalidOperationException("No assessment is running.");
            if (double.IsNaN(externalElapsed) || double.IsInfinity(externalElapsed) || (externalElapsed < 0 && externalElapsed != -1))
                throw new ArgumentOutOfRangeException(nameof(externalElapsed));
            elapsedSeconds = externalElapsed >= 0 ? externalElapsed : Math.Max(0, tick - startedTick);
            elapsedSource = externalElapsed >= 0 ? "external_timer" : "local_wall_clock";
            assessmentFinishedUtc = utc;
            status = "awaiting_post_rating";
        }

        public void Complete(int rating, string utc)
        {
            RequireRating(rating);
            if (status != "awaiting_post_rating") throw new InvalidOperationException("Finish the assessment first.");
            stressAfter = rating;
            postRatingUtc = utc;
            status = "awaiting_workload";
        }

        public void SubmitWorkload(int index, int value, string utc)
        {
            if (status != "awaiting_workload") throw new InvalidOperationException("Finish the task and post-stress rating first.");
            if (index != NextWorkloadIndex) throw new InvalidOperationException("Answer each workload question once, in order.");
            EvaluationQuestionnaire.Validate(value);
            workloadRatings[index] = value;
            workloadRatingUtc[index] = utc;
            if (NextWorkloadIndex < 0)
            {
                workloadCompletedUtc = utc;
                status = technicalIssues.Count == 0 ? "completed" : "completed_with_issues";
            }
        }

        public string WorkloadCsv()
        {
            var b = new StringBuilder("session_id,method,dimension,rating_0_100,recorded_utc,raw_tlx_0_100\n");
            for (int i=0;i<6;i++)
            {
                var row = new [] {sessionId,workloadMethod,EvaluationQuestionnaire.Keys[i],
                    workloadRatings[i]<0 ? "" : workloadRatings[i].ToString(CultureInfo.InvariantCulture),
                    workloadRatingUtc[i],Number(RawTlx)};
                b.AppendLine(string.Join(",",Array.ConvertAll(row,Cell)));
            }
            return b.ToString();
        }

        public void Interrupt(string reason, string utc, double tick)
        {
            if (status == "completed" || status == "completed_with_issues" || status == "interrupted") return;
            AddIssue(reason);
            if (status == "running")
            {
                elapsedSeconds = Math.Max(0, tick - startedTick);
                assessmentFinishedUtc = utc;
            }
            status = "interrupted";
        }

        public void AddIssue(string issue)
        {
            if (!string.IsNullOrWhiteSpace(issue) && !technicalIssues.Contains(issue)) technicalIssues.Add(issue);
        }
        public double RunningSeconds(double tick) => status == "running" ? Math.Max(0, tick - startedTick) : elapsedSeconds;
        private static bool ValidCategory(string c) => c == "Green" || c == "Yellow" || c == "Red" || c == "Black";
        private static void RequireRating(int v)
        {
            if (v < 0 || v > 10) throw new ArgumentOutOfRangeException(nameof(v), "Choose an integer from 0 to 10.");
        }
        public static string Cell(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        private static string Number(double n) => n < 0 ? "" : n.ToString("0.000", CultureInfo.InvariantCulture);

        public string SummaryCsv()
        {
            string header = "schema_version,session_id,scenario,software_version,scene,status,created_utc,baseline_utc,assessment_started_utc,assessment_finished_utc,post_rating_utc,stress_before_0_10,stress_after_0_10,elapsed_seconds,elapsed_source,timer_mode,configured_cases,spawned_cases,answered_cases,correct_cases,unanswered_cases,accuracy_pct_configured,technical_issues,workload_method,raw_tlx_0_100,workload_completed_utc";
            var values = new [] {schemaVersion,sessionId,scenario,softwareVersion,scene,status,createdUtc,baselineUtc,
                assessmentStartedUtc,assessmentFinishedUtc,postRatingUtc,
                stressBefore < 0 ? "" : stressBefore.ToString(CultureInfo.InvariantCulture),
                stressAfter < 0 ? "" : stressAfter.ToString(CultureInfo.InvariantCulture),Number(elapsedSeconds),elapsedSource,timerMode,
                cases.Count.ToString(CultureInfo.InvariantCulture), SpawnedCount.ToString(CultureInfo.InvariantCulture),
                AnsweredCount.ToString(CultureInfo.InvariantCulture),CorrectCount.ToString(CultureInfo.InvariantCulture),
                (cases.Count-AnsweredCount).ToString(CultureInfo.InvariantCulture),
                cases.Count == 0 ? "" : (100.0*CorrectCount/cases.Count).ToString("0.00",CultureInfo.InvariantCulture),
                string.Join("; ",technicalIssues),workloadMethod,Number(RawTlx),workloadCompletedUtc};
            return header + "\n" + string.Join(",", Array.ConvertAll(values, Cell)) + "\n";
        }

        public string PhaseEventsCsv()
        {
            var b=new StringBuilder("session_id,event,utc\n");
            string[] names={"evaluation_created","baseline_stress_submitted","assessment_started","assessment_finished","post_stress_submitted","workload_completed"};
            string[] times={createdUtc,baselineUtc,assessmentStartedUtc,assessmentFinishedUtc,postRatingUtc,workloadCompletedUtc};
            for(int i=0;i<names.Length;i++)
                if(!string.IsNullOrEmpty(times[i])) b.AppendLine(Cell(sessionId)+","+Cell(names[i])+","+Cell(times[i]));
            return b.ToString();
        }

        public string CasesCsv()
        {
            var b = new StringBuilder("session_id,case_number,spawned,expected_category,selected_category,correct,first_tag_seconds_since_start,last_tag_seconds_since_start,category_revisions\n");
            foreach (var c in cases)
            {
                var row = new [] {sessionId,c.caseNumber.ToString(CultureInfo.InvariantCulture),c.spawned ? "true" : "false",
                    c.expectedCategory,c.selectedCategory,c.IsAnswered ? (c.IsCorrect ? "true" : "false") : "",
                    Number(c.firstTagSeconds),Number(c.lastTagSeconds),c.revisions.ToString(CultureInfo.InvariantCulture)};
                b.AppendLine(string.Join(",",Array.ConvertAll(row,Cell)));
            }
            return b.ToString();
        }
    }
}
