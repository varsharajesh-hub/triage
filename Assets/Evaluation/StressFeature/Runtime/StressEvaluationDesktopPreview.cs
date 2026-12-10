using UnityEngine;

namespace Mci.Evaluation
{
    // IMGUI is only a desktop test harness. The separate world-space panel is for XR.
    // This uses no legacy Input.GetKey calls and no changes to the existing EventSystem.
    [DisallowMultipleComponent]
    public sealed class StressEvaluationDesktopPreview : MonoBehaviour
    {
        public StressEvaluationSession session;
        private int selected=-1;
        private string previousState="";
        private bool confirmFinish;
        private bool cursorCaptured;
        private CursorLockMode previousLock;
        private bool previousVisible;

        private void Update()
        {
            bool modal=session != null && session.desktopPreview && session.Run != null && !session.IsRunning;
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
            if(run.status!=previousState) { previousState=run.status; selected=-1; confirmFinish=false; }
            Matrix4x4 old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/900f,Screen.height/650f);
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
            var label=new GUIStyle(GUI.skin.label) {fontSize=22,wordWrap=true};
            var title=new GUIStyle(label) {fontSize=30,fontStyle=FontStyle.Bold};
            var button=new GUIStyle(GUI.skin.button) {fontSize=21};
            var box=new GUIStyle(GUI.skin.box) {padding=new RectOffset(24,24,20,20)};
            float height=session.IsRunning ? 220 : 470;
            GUILayout.BeginArea(new Rect(30,25,840,height),box);
            GUILayout.Label("Stress evaluation — desktop test",title);
            GUILayout.Space(10);
            if(session.IsRating)
            {
                GUILayout.Label(run.status=="awaiting_baseline" ? "Before the assessment" : "After the assessment",label);
                GUILayout.Label("How stressed do you feel right now?",label);
                GUILayout.Label("0 = Not at all stressed     10 = Extremely stressed",label);
                GUILayout.Space(12); GUILayout.BeginHorizontal();
                for(int i=0;i<=10;i++)
                {
                    Color oldColor=GUI.backgroundColor;
                    if(i==selected) GUI.backgroundColor=Color.cyan;
                    if(GUILayout.Button(i.ToString(),button,GUILayout.Height(52))) selected=i;
                    GUI.backgroundColor=oldColor;
                }
                GUILayout.EndHorizontal(); GUILayout.Space(12);
                GUILayout.Label(selected<0 ? "Choose a number." : "Selected: "+selected,label);
                bool oldEnabled=GUI.enabled; GUI.enabled=selected>=0;
                if(GUILayout.Button(run.status=="awaiting_baseline" ? "Submit and start assessment" : "Submit and save results",button,GUILayout.Height(54)))
                    session.SubmitRating(selected);
                GUI.enabled=oldEnabled;
            }
            else if(session.IsRunning)
            {
                GUILayout.Label("Decisions recorded: "+run.AnsweredCount+" / "+run.cases.Count,label);
                GUILayout.Label(confirmFinish ? "Finish now? Unanswered cases remain unanswered." : "Assess and tag the patients, then finish.",label);
                if(GUILayout.Button(confirmFinish ? "Confirm finish" : "Finish assessment",button,GUILayout.Height(50)))
                { if(confirmFinish) session.FinishAssessment(); else confirmFinish=true; }
            }
            else
            {
                GUILayout.Label(session.ResultsSaved ? "Session complete. Your ratings have been saved." : "Session complete. Please retry saving.",label);
                GUILayout.Label("Stop Play and start again for a new test session.",label);
                if(!session.ResultsSaved && GUILayout.Button("Retry saving",button,GUILayout.Height(50))) session.SaveResults();
            }
            if(!string.IsNullOrEmpty(session.Error)) GUILayout.Label(session.Error,label);
            GUILayout.EndArea(); GUI.matrix=old;
        }

        private void RestoreCursor()
        {
            if(!cursorCaptured) return;
            Cursor.lockState=previousLock; Cursor.visible=previousVisible; cursorCaptured=false;
        }
        private void OnDisable()=>RestoreCursor();
    }
}
