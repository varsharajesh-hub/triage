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
        private Button submit, retry;
        private readonly Button[] ratings = new Button[21];
        private int selected = -1;
        private string previousState = "";
        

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
            bool visible = !session.desktopPreview && session.ShowForm;
            // Hide the entire generated root, including its backdrop and raycast targets.
            // Keep this component and session alive for state transitions and export.
            canvas.gameObject.SetActive(visible);
            canvas.enabled=visible; mouseRaycaster.enabled=visible; xrRaycaster.enabled=visible;
            if (!visible) return;
            var run=session.Run;
            string key=run.status+":"+run.NextWorkloadIndex;
            if (key != previousState)
            {
                bool newPhase=run.status != previousState.Split(':')[0];
                previousState=key; selected=-1;
                if(newPhase) PlaceInFrontOfCamera();
            }
            bool workload=session.IsWorkload;
            bool answering=session.IsRating || workload;
            int index=run.NextWorkloadIndex;
            title.text=workload ? "NASA-TLX " + (index+1) + "/6: " + EvaluationQuestionnaire.Names[index] :
                run.status == "awaiting_baseline" ? "Before the simulation" : "After the simulation";
            question.text=workload ? EvaluationQuestionnaire.Questions[index] :
                answering ? "How stressed do you feel right now?" : "Results could not be saved. Please retry.";
            anchors.gameObject.SetActive(answering);
            anchors.text=workload ? EvaluationQuestionnaire.Anchors(index) :
                "0 = Not at all stressed                           10 = Extremely stressed";
            selection.gameObject.SetActive(answering);
            selection.text=selected<0 ? "Choose a number before continuing." : "Selected: " + selected;
            for (int i=0;i<ratings.Length;i++)
            {
                int value=workload ? i*5 : i;
                bool active=answering && (workload || i<11);
                ratings[i].gameObject.SetActive(active);
                if(!active) continue;
                SetButtonText(ratings[i],value.ToString());
                ratings[i].GetComponent<Image>().color=value==selected ? new Color(0.1f,0.5f,0.65f) : new Color(0.2f,0.25f,0.32f);
            }
            submit.gameObject.SetActive(answering); submit.interactable=selected>=0;
            SetButtonText(submit,workload ? (index==5 ? "Submit and save results" : "Next question") :
                run.status == "awaiting_baseline" ? "Submit and start simulation" : "Continue to workload questions");
            retry.gameObject.SetActive(!answering && !session.ResultsSaved);
            message.text=session.Error;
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
            root.GetComponent<RectTransform>().sizeDelta=new Vector2(900,680);
            root.transform.localScale=Vector3.one*0.0017f;
            mouseRaycaster=root.GetComponent<GraphicRaycaster>(); xrRaycaster=root.GetComponent<TrackedDeviceGraphicRaycaster>();
            var background=new GameObject("Background",typeof(RectTransform),typeof(Image));
            background.transform.SetParent(root.transform,false);
            Rect(background.GetComponent<RectTransform>(),Vector2.zero,new Vector2(900,680));
            background.GetComponent<Image>().color=new Color(0.055f,0.075f,0.11f,0.98f);
            title=Text(root.transform,"Title",new Vector2(0,285),new Vector2(820,65),38);
            question=Text(root.transform,"Question",new Vector2(0,180),new Vector2(820,140),26);
            anchors=Text(root.transform,"ScaleAnchors",new Vector2(0,78),new Vector2(820,45),23);
            anchors.text="0 = Not at all stressed                           10 = Extremely stressed";
            for(int i=0;i<21;i++)
            {
                int value=i;
                int column=i<11 ? i : i-11;
                int row=i<11 ? 0 : 1;
                ratings[i]=CreateButton(root.transform,i.ToString(),new Vector2(-380+column*76,12-row*65),new Vector2(68,56));
                ratings[i].onClick.AddListener(()=>selected=session.IsWorkload ? value*5 : value);
            }
            selection=Text(root.transform,"Selection",new Vector2(0,-110),new Vector2(820,44),24);
            submit=CreateButton(root.transform,"Submit",new Vector2(0,-180),new Vector2(620,66));
            submit.onClick.AddListener(()=> {
                if(selected<0) return;
                if(session.IsWorkload) session.SubmitWorkload(selected); else session.SubmitRating(selected);
                if(!session.ShowForm) canvas.gameObject.SetActive(false);
            });
            retry=CreateButton(root.transform,"Retry saving",new Vector2(0,-180),new Vector2(620,66));
            retry.onClick.AddListener(session.SaveResults);
            message=Text(root.transform,"Message",new Vector2(0,-275),new Vector2(820,95),22);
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
