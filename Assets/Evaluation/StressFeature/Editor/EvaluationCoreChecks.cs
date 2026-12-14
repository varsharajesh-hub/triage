using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Mci.Evaluation.Editor
{
    // No NUnit dependency. Run from Tools > MCI Evaluation > Run Core Checks.
    public static class EvaluationCoreChecks
    {
        private static List<EvaluationCase> Cases()=>new List<EvaluationCase>
        {
            new EvaluationCase {caseNumber=1,expectedCategory="Red",spawned=true},
            new EvaluationCase {caseNumber=10,expectedCategory="Yellow",spawned=false}
        };
        private static void Check(bool condition,string message) { if(!condition) throw new Exception("Evaluation check failed: "+message); }
        private static void Throws(Action action,string message)
        {
            bool threw=false;try { action(); } catch(ArgumentException) { threw=true; } catch(InvalidOperationException) { threw=true; }
            Check(threw,message);
        }
        public static void Run()
        {
            string testRoot=Path.Combine(Path.GetTempPath(),"MciEvaluationChecks_"+Guid.NewGuid().ToString("N"));
            try
            {
                var date=new DateTime(2026,12,14);
                string first=StressEvaluationSession.CreateTestDirectory(testRoot,"Test",date);
                Check(Path.GetFileName(first)=="2026-12-14_Test1","first friendly test folder");
                File.WriteAllText(Path.Combine(first,"session.json"),"keep existing result");
                Directory.CreateDirectory(Path.Combine(testRoot,"2026-12-14_Test3"));
                string next=StressEvaluationSession.CreateTestDirectory(testRoot,"Test",date);
                Check(Path.GetFileName(next)=="2026-12-14_Test4","next number follows highest existing test");
                Check(File.ReadAllText(Path.Combine(first,"session.json"))=="keep existing result","existing results never overwritten");
                string tomorrow=StressEvaluationSession.CreateTestDirectory(testRoot,"Test",date.AddDays(1));
                Check(Path.GetFileName(tomorrow)=="2026-12-15_Test1","numbering restarts with a new date");
                string safe=StressEvaluationSession.CreateTestDirectory(testRoot,"../Trial: A",date);
                Check(Path.GetDirectoryName(safe)==testRoot && Path.GetFileName(safe).Contains("___Trial__A1"),"unsafe label characters cannot create subdirectories");
            }
            finally { if(Directory.Exists(testRoot)) Directory.Delete(testRoot,true); }
            var run=new EvaluationRun();
            Throws(()=>run.StartAssessment(-1,Cases(),"utc",10),"unselected rating rejected");
            Throws(()=>run.StartAssessment(11,Cases(),"utc",10),"rating above ten rejected");
            var duplicate=Cases();duplicate[1].caseNumber=1;
            Throws(()=>run.StartAssessment(5,duplicate,"utc",10),"duplicate case numbers rejected");
            run.StartAssessment(0,Cases(),"start",100);
            Check(run.stressBefore==0 && run.status=="running","zero is a valid explicit rating");
            Check(!EvaluationQuestionnaire.ShowForm(run,false),"simulation has no questionnaire overlay");
            Throws(()=>run.SubmitWorkload(0,20,"early"),"workload cannot be collected during simulation");
            Throws(()=>run.StartAssessment(4,Cases(),"utc",101),"double start rejected");
            run.RecordTag(1,"Green",105);run.RecordTag(1,"Green",106);run.RecordTag(1,"Red",108);
            Check(run.AnsweredCount==1 && run.CorrectCount==1,"retag updates final answer without double counting");
            Check(run.cases[0].revisions==1 && run.cases[0].firstTagSeconds==5 && run.cases[0].lastTagSeconds==8,"first tag and revision times retained");
            run.FinishAssessment("end",112);
            Check(run.elapsedSeconds==12 && run.stressAfter==-1,"finish freezes elapsed time before post-rating");
            Check(EvaluationQuestionnaire.ShowForm(run,false),"post stress form opens after finish");
            run.RecordTag(10,"Yellow",120);Check(run.AnsweredCount==1,"post-assessment tagging ignored");
            run.Complete(10,"post");
            Check(run.status=="awaiting_workload" && run.stressAfter==10,"post stress rating opens six workload questions");
            Check(EvaluationQuestionnaire.ShowForm(run,false),"workload form is visible");
            Throws(()=>run.SubmitWorkload(1,50,"utc"),"out-of-order question rejected");
            Throws(()=>run.SubmitWorkload(0,-1,"utc"),"missing workload rating rejected");
            Throws(()=>run.SubmitWorkload(0,51,"utc"),"non-step workload rating rejected");
            Throws(()=>run.SubmitWorkload(0,105,"utc"),"rating above 100 rejected");
            int[] values={0,20,40,60,80,100};
            for(int i=0;i<6;i++) run.SubmitWorkload(i,values[i],"tlx"+i);
            Check(run.status=="completed" && run.RawTlx==50,"all six ratings complete run with unweighted mean");
            Check(run.workloadRatings[3]==60,"performance is stored directly as poor-performance direction");
            Check(!EvaluationQuestionnaire.ShowForm(run,true),"successful completion hides questionnaire");
            Check(EvaluationQuestionnaire.ShowForm(run,false),"failed save keeps retry form accessible");
            Check(run.WorkloadCsv().Contains("performance_poor") && run.WorkloadCsv().Contains("raw_tlx_unweighted"),"export names scale direction and method");
            Throws(()=>run.Complete(10,"again"),"double completion rejected");
            Check(run.SummaryCsv().Contains("\"50.00\""),"unanswered case remains in accuracy denominator");
            Check(EvaluationRun.Cell("a,\"b\"\n") == "\"a,\"\"b\"\"\n\"","CSV quoting and embedded newline");
            var old=CultureInfo.CurrentCulture;
            try {CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");Check(run.SummaryCsv().Contains("\"12.000\""),"CSV decimals are culture-independent");}
            finally {CultureInfo.CurrentCulture=old;}
            var interrupted=new EvaluationRun();interrupted.StartAssessment(3,Cases(),"start",1);
            interrupted.Interrupt("test interruption","stop",7);
            Check(interrupted.status=="interrupted" && interrupted.stressAfter==-1 && interrupted.elapsedSeconds==6,"interrupted run is not completed");
            var external=new EvaluationRun();external.StartAssessment(2,Cases(),"start",1);
            Throws(()=>external.FinishAssessment("end",10,double.NaN),"non-finite external time rejected");
            Throws(()=>external.FinishAssessment("end",10,-0.5),"negative external time rejected");
            external.FinishAssessment("end",10,42);
            Check(external.elapsedSeconds==42 && external.elapsedSource=="external_timer","external timer is explicitly labelled");
            Throws(()=>external.Complete(-1,"utc"),"missing post rating rejected");
            var incompleteRun=new EvaluationRun();
            Check(EvaluationQuestionnaire.ShowForm(incompleteRun,false),"baseline form is visible");
            incompleteRun.StartAssessment(3,Cases(),"start",1);
            incompleteRun.FinishAssessment("end",11); incompleteRun.Complete(4,"post");
            incompleteRun.SubmitWorkload(0,100,"tlx"); incompleteRun.Interrupt("closed_during_questions","closed",50);
            Check(incompleteRun.status=="interrupted" && incompleteRun.RawTlx<0 && incompleteRun.elapsedSeconds==10,"incompleteRun workload remains incomplete and timing stays frozen");
            Check(incompleteRun.WorkloadCsv().Contains("\"100\""),"incompleteRun answers retained without inventing missing ratings");
        }
    }
}
