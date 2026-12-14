using UnityEngine;

namespace Mci.Evaluation
{
    // Desktop test form. No XR input changes and no participant HUD during the task.
    [DisallowMultipleComponent]
    public sealed class StressEvaluationDesktopPreview : MonoBehaviour
    {
        public StressEvaluationSession session;
        [Tooltip("Optional desktop test button. Leave off for a completely clear simulation view. The operator can finish from the session Inspector.")]
        public bool showFinishButtonDuringTask;
        private int selected=-1;
        private string previousState="";
        private bool confirmFinish;
        private bool cursorCaptured;
        private CursorLockMode previousLock;
        private bool previousVisible;

        private void LateUpdate()
        {
            bool modal=session != null && session.desktopPreview && session.ShowForm;
            if(modal)
            {
                if(!cursorCaptured) { previousLock=Cursor.lockState; previousVisible=Cursor.visible; cursorCaptured=true; }
                Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            }
            else RestoreCursor();
        }

        private void OnGUI()
        {
            if(session == null || !session.desktopPreview || session.Run == null) return;
            var run=session.Run;
            string key=run.status+":"+run.NextWorkloadIndex;
            if(key!=previousState) { previousState=key; selected=-1; confirmFinish=false; }
            if(!session.ShowForm)
            {
                if(session.IsRunning && showFinishButtonDuringTask)
                {
                    if(GUI.Button(new Rect(12,12,230,38),confirmFinish ? "Confirm finish" : "Finish assessment"))
                    { if(confirmFinish) session.FinishAssessment(); else confirmFinish=true; }
                }
                return;
            }
            Matrix4x4 oldMatrix=GUI.matrix;
            // Cap at 1x so high-resolution Game views do not produce a giant form.
            float scale=Mathf.Max(0.1f,Mathf.Min(1f,Mathf.Min(Screen.width/900f,Screen.height/650f)));
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
            var label=new GUIStyle(GUI.skin.label) {fontSize=20,wordWrap=true};
            var title=new GUIStyle(label) {fontSize=27,fontStyle=FontStyle.Bold};
            var button=new GUIStyle(GUI.skin.button) {fontSize=20};
            var box=new GUIStyle(GUI.skin.box) {padding=new RectOffset(24,24,20,20)};
            float x=(Screen.width/scale-840)/2f;
            float y=(Screen.height/scale-580)/2f;
            GUILayout.BeginArea(new Rect(x,y,840,580),box);
            try
            {
                GUILayout.Label("Simulation evaluation",title);
                GUILayout.Space(10);
                if(session.IsRating || session.IsWorkload)
                {
                    bool workload=session.IsWorkload;
                    int index=run.NextWorkloadIndex;
                    string heading=workload ? "After the simulation - NASA-TLX " + (index+1) + "/6: " + EvaluationQuestionnaire.Names[index] :
                        run.status=="awaiting_baseline" ? "Before the simulation" : "After the simulation";
                    GUILayout.Label(heading,label);
                    GUILayout.Label(workload ? EvaluationQuestionnaire.Questions[index] : "How stressed do you feel right now?",label,GUILayout.MinHeight(95));
                    GUILayout.Label(workload ? EvaluationQuestionnaire.Anchors(index) : "0 = Not at all stressed     10 = Extremely stressed",label);
                    GUILayout.Space(10);
                    if(workload)
                    {
                        RatingRow(0,10,5,button);
                        GUILayout.Space(6);
                        RatingRow(11,20,5,button);
                    }
                    else RatingRow(0,10,1,button);
                    GUILayout.Space(12);
                    GUILayout.Label(selected<0 ? "Choose a number before continuing." : "Selected: "+selected,label);
                    bool oldEnabled=GUI.enabled;
                    GUI.enabled=oldEnabled && selected>=0;
                    string submit=workload ? (index==5 ? "Submit and save results" : "Next question") :
                        run.status=="awaiting_baseline" ? "Submit and start simulation" : "Continue to workload questions";
                    if(GUILayout.Button(submit,button,GUILayout.Height(52)))
                    {
                        if(workload) session.SubmitWorkload(selected); else session.SubmitRating(selected);
                    }
                    GUI.enabled=oldEnabled;
                }
                else
                {
                    GUILayout.Label("Results could not be saved. Please retry.",label);
                    if(GUILayout.Button("Retry saving",button,GUILayout.Height(52))) session.SaveResults();
                }
                if(!string.IsNullOrEmpty(session.Error)) GUILayout.Label(session.Error,label);
            }
            finally { GUILayout.EndArea(); GUI.matrix=oldMatrix; }
        }

        private void RatingRow(int first,int last,int multiplier,GUIStyle button)
        {
            GUILayout.BeginHorizontal();
            for(int i=first;i<=last;i++)
            {
                int value=i*multiplier;
                Color oldColor=GUI.backgroundColor;
                if(value==selected) GUI.backgroundColor=Color.cyan;
                if(GUILayout.Button(value.ToString(),button,GUILayout.Height(45))) selected=value;
                GUI.backgroundColor=oldColor;
            }
            GUILayout.EndHorizontal();
        }

        private void RestoreCursor()
        {
            if(!cursorCaptured) return;
            Cursor.lockState=previousLock; Cursor.visible=previousVisible; cursorCaptured=false;
        }
        private void OnDisable()=>RestoreCursor();
    }
}
