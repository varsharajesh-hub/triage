using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Mci.Evaluation.Editor
{
    public static class StressEvaluationTools
    {
        [MenuItem("Tools/MCI Evaluation/Add Stress Feature to Workbench")]
        private static void AddFeature()
        {
            if(Application.isPlaying) { EditorUtility.DisplayDialog("Stop Play first","Add the feature outside Play mode so it can be saved.","OK"); return; }
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(!scene.name.StartsWith("StressEvaluation_Workbench",StringComparison.Ordinal))
            { EditorUtility.DisplayDialog("Open the workbench scene","Open your saved StressEvaluation_Workbench scene first. This tool does not edit Env_Crash.","OK"); return; }
            CasualtySpawner spawner=null;
            foreach(var root in scene.GetRootGameObjects())
            {
                if(root.GetComponentInChildren<StressEvaluationSession>(true)!=null)
                { EditorUtility.DisplayDialog("Already added","The scene already contains a StressEvaluationSession. Select that object instead.","OK"); return; }
                var found=root.GetComponentInChildren<CasualtySpawner>(true);
                if(found!=null)
                {
                    if(spawner!=null) { EditorUtility.DisplayDialog("Multiple spawners","Keep one intended CasualtySpawner in the workbench scene before setup.","OK"); return; }
                    spawner=found;
                }
            }
            if(spawner==null) { EditorUtility.DisplayDialog("No spawner found","Open a copy of Env_Crash that contains CasualtySpawner.","OK"); return; }
            var obj=new GameObject("StressEvaluation"); Undo.RegisterCreatedObjectUndo(obj,"Add stress evaluation");
            var session=obj.AddComponent<StressEvaluationSession>();
            var observer=obj.AddComponent<StressEvaluationPatientObserver>();
            var world=obj.AddComponent<StressEvaluationWorldPanel>();
            var desktop=obj.AddComponent<StressEvaluationDesktopPreview>();
            session.patientObserver=observer; observer.session=session; observer.spawner=spawner;
            world.session=session; desktop.session=session;
            session.viewCamera=Camera.main;
            Selection.activeGameObject=obj; EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[MCI Evaluation] Added to workbench. Save the scene, then Play. Desktop Preview is enabled for the first test.",obj);
        }

        [MenuItem("Tools/MCI Evaluation/Open Results Folder")]
        private static void OpenResults()
        {
            string path=System.IO.Path.Combine(Application.persistentDataPath,"MCI_Evaluation");
            System.IO.Directory.CreateDirectory(path); EditorUtility.RevealInFinder(path);
        }

        [MenuItem("Tools/MCI Evaluation/Run Core Checks")]
        private static void RunChecks()
        {
            try { EvaluationCoreChecks.Run(); Debug.Log("[MCI Evaluation] All core checks passed. These checks do not test XR input or scene wiring."); }
            catch(Exception e) { Debug.LogException(e); }
        }
    }

    [CustomEditor(typeof(StressEvaluationSession))]
    public sealed class StressEvaluationSessionInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var session=(StressEvaluationSession)target;
            if(Application.isPlaying && session.Run!=null)
            {
                EditorGUILayout.Space(); EditorGUILayout.LabelField("Session status",session.Run.status);
                EditorGUILayout.HelpBox("Results folder: "+session.OutputDirectory,MessageType.Info);
                if(GUILayout.Button("Log output location")) Debug.Log(session.OutputDirectory,session);
                if(session.IsRunning && GUILayout.Button("Finish assessment (operator)")) session.FinishAssessment();
                if(GUILayout.Button("Reposition world panel")) session.GetComponent<StressEvaluationWorldPanel>()?.PlaceInFrontOfCamera();
            }
        }
    }
}
