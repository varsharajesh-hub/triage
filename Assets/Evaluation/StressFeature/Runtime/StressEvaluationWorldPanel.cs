using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Mci.Evaluation
{
    [DisallowMultipleComponent]
    public sealed class StressEvaluationWorldPanel : MonoBehaviour
    {
        public StressEvaluationSession session;
        [Min(0.5f)] public float distance = 2f;
        private Canvas canvas;
        private GraphicRaycaster mouseRaycaster;
        private TrackedDeviceGraphicRaycaster xrRaycaster;
        private TMP_Text title, question, anchors, selection, message;
        private Button submit, finish, retry;
        private readonly Button[] ratings = new Button[11];
        private int selected = -1;
        private string previousState = "";
        private bool confirmFinish;

        private void Start()
        {
            if (session == null) session=GetComponent<StressEvaluationSession>();
            if (TMP_Settings.defaultFontAsset == null)
            {
                Debug.LogError("[MCI Evaluation] Import TMP Essentials before creating the rating panel.",this);
                enabled=false; return;
            }
            Build();
        }

        private void LateUpdate()
        {
            if (canvas == null || session == null || session.Run == null) return;
            bool visible = !session.desktopPreview;
            canvas.enabled=visible; mouseRaycaster.enabled=visible; xrRaycaster.enabled=visible;
            if (!visible) return;
            var run=session.Run;
            if (run.status != previousState)
            {
                previousState=run.status; selected=-1; confirmFinish=false; PlaceInFrontOfCamera();
            }
            bool rating=session.IsRating;
            title.text=run.status == "awaiting_baseline" ? "Before the assessment" :
                run.status == "awaiting_post_rating" ? "After the assessment" :
                session.IsRunning ? "Assessment" : "Session complete";
            question.text=rating ? "How stressed do you feel right now?" :
                session.IsRunning ? "Assess the patients and apply your triage tags." :
                session.ResultsSaved ? "Thank you. Your ratings have been saved." : "Your ratings are ready. Please retry saving.";
            anchors.gameObject.SetActive(rating);
            selection.gameObject.SetActive(rating);
            selection.text=selected<0 ? "Choose a number before submitting." : "Selected: " + selected;
            for (int i=0;i<ratings.Length;i++)
            {
                ratings[i].gameObject.SetActive(rating);
                ratings[i].GetComponent<Image>().color=i==selected ? new Color(0.1f,0.5f,0.65f) : new Color(0.2f,0.25f,0.32f);
            }
            submit.gameObject.SetActive(rating); submit.interactable=selected>=0;
            SetButtonText(submit,run.status == "awaiting_baseline" ? "Submit and start assessment" : "Submit and save results");
            finish.gameObject.SetActive(session.IsRunning);
            SetButtonText(finish,confirmFinish ? "Confirm finish" : "Finish assessment");
            retry.gameObject.SetActive(!rating && !session.IsRunning && !session.ResultsSaved);
            message.text=!string.IsNullOrEmpty(session.Error) ? session.Error :
                session.IsRunning ? (confirmFinish ? "Finish now? Unanswered cases will remain unanswered." :
                    "Decisions recorded: " + run.AnsweredCount + " / " + run.cases.Count) : "";
            Camera camera=session.viewCamera != null ? session.viewCamera : Camera.main;
            if (camera != null) canvas.worldCamera=camera;
        }

        public void PlaceInFrontOfCamera()
        {
            if (canvas == null || session == null) return;
            var camera=session.viewCamera != null ? session.viewCamera : Camera.main;
            if (camera == null) { Debug.LogWarning("[MCI Evaluation] Assign View Camera on the session.",this); return; }
            Vector3 forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward=Vector3.forward;
            forward.Normalize();
            canvas.transform.position=camera.transform.position+forward*distance;
            canvas.transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
            canvas.worldCamera=camera;
        }

        private void Build()
        {
            var root=new GameObject("StressRatingCanvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(TrackedDeviceGraphicRaycaster));
            root.transform.SetParent(transform,false);
            canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace;
            root.GetComponent<RectTransform>().sizeDelta=new Vector2(900,620);
            root.transform.localScale=Vector3.one*0.0017f;
            mouseRaycaster=root.GetComponent<GraphicRaycaster>(); xrRaycaster=root.GetComponent<TrackedDeviceGraphicRaycaster>();
            var background=new GameObject("Background",typeof(RectTransform),typeof(Image));
            background.transform.SetParent(root.transform,false);
            Rect(background.GetComponent<RectTransform>(),Vector2.zero,new Vector2(900,620));
            background.GetComponent<Image>().color=new Color(0.055f,0.075f,0.11f,0.98f);
            title=Text(root.transform,"Title",new Vector2(0,245),new Vector2(820,65),38);
            question=Text(root.transform,"Question",new Vector2(0,150),new Vector2(820,110),30);
            anchors=Text(root.transform,"ScaleAnchors",new Vector2(0,62),new Vector2(820,45),23);
            anchors.text="0 = Not at all stressed                           10 = Extremely stressed";
            for(int i=0;i<11;i++)
            {
                int value=i;
                ratings[i]=CreateButton(root.transform,i.ToString(),new Vector2(-380+i*76,-8),new Vector2(68,62));
                ratings[i].onClick.AddListener(()=>selected=value);
            }
            selection=Text(root.transform,"Selection",new Vector2(0,-75),new Vector2(820,44),24);
            submit=CreateButton(root.transform,"Submit",new Vector2(0,-150),new Vector2(620,66));
            submit.onClick.AddListener(()=> { if(selected>=0) session.SubmitRating(selected); });
            finish=CreateButton(root.transform,"Finish assessment",new Vector2(0,-150),new Vector2(620,66));
            finish.onClick.AddListener(()=> { if(confirmFinish) session.FinishAssessment(); else confirmFinish=true; });
            retry=CreateButton(root.transform,"Retry saving",new Vector2(0,-150),new Vector2(620,66));
            retry.onClick.AddListener(session.SaveResults);
            message=Text(root.transform,"Message",new Vector2(0,-240),new Vector2(820,95),22);
            canvas.enabled=false; mouseRaycaster.enabled=false; xrRaycaster.enabled=false;
        }

        private static void Rect(RectTransform rt,Vector2 position,Vector2 size)
        { rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0.5f,0.5f); rt.anchoredPosition=position; rt.sizeDelta=size; }

        private static TMP_Text Text(Transform parent,string name,Vector2 pos,Vector2 size,float fontSize)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)); obj.transform.SetParent(parent,false);
            Rect(obj.GetComponent<RectTransform>(),pos,size);
            var text=obj.GetComponent<TextMeshProUGUI>(); text.font=TMP_Settings.defaultFontAsset;
            text.fontSize=fontSize; text.color=Color.white; text.alignment=TextAlignmentOptions.Center;
            text.raycastTarget=false; return text;
        }

        private static Button CreateButton(Transform parent,string label,Vector2 pos,Vector2 size)
        {
            var obj=new GameObject(label,typeof(RectTransform),typeof(Image),typeof(UnityEngine.UI.Button)); obj.transform.SetParent(parent,false);
            Rect(obj.GetComponent<RectTransform>(),pos,size);
            var image=obj.GetComponent<Image>(); image.color=new Color(0.12f,0.35f,0.48f);
            var button=obj.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(0.65f,0.85f,1f); colors.disabledColor=new Color(0.4f,0.4f,0.4f,0.5f); button.colors=colors;
            var text=Text(obj.transform,"Label",Vector2.zero,size-Vector2.one*6,25); text.text=label;
            return button;
        }
        private static void SetButtonText(Button button,string text) { button.GetComponentInChildren<TMP_Text>().text=text; }
    }
}
