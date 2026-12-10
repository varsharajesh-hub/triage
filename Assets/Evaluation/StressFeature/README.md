# Add the stress-evaluation prototype

This adds new files only. It was prepared against the five casualty scripts you uploaded on 7 December 2026. Do not replace those scripts with this ZIP.

## 1. Import

1. Work on `feature/stress-evaluation`, created from updated `main`.
2. Stop Unity Play mode.
3. Extract this ZIP in Windows File Explorer.
4. Open the extracted `Evaluation` folder. Copy **StressFeature** and **StressFeature.meta**.
5. Paste them into your project's existing **Assets/Evaluation** folder. Keep your existing `Evaluation.meta` and `Scenes` folder.
6. Wait for Unity to finish compiling. If it reports a red error, send the first full error before continuing.

No package upgrade, changes to XR settings, or replacement of the team's scripts is required. The project already needs TextMeshPro, Unity UI and XR Interaction Toolkit for its current assessment panel.

## 2. Add it to your workbench

1. Open `Assets/Evaluation/Scenes/StressEvaluation_Workbench.unity`.
2. In Unity's top menu, select **Tools > MCI Evaluation > Add Stress Feature to Workbench**.
3. A root object named **StressEvaluation** is created and selected. It contains four components; their references are assigned automatically.
4. Check **Patient Observer > Spawner** points to your scene's `CasualtySpawner`.
5. Leave **Stress Evaluation Session > Desktop Preview** checked for the first test.
6. Press **Ctrl+S** to save the scene, then Play.

The setup tool refuses to add this to `Env_Crash` and refuses duplicates. It edits only the open workbench scene. The visible panel is built at runtime; it is normal for it to be absent in Edit mode.

## 3. First test without XR controls

1. In Game view, click one number from **0 to 10**. No number is selected automatically.
2. Click **Submit and start assessment**.
3. This starts background elapsed-time recording. There is no countdown.
4. You can try the patient assessment/tagging flow if it works. Otherwise, test the questionnaire flow with no patient tags; the output will correctly record unanswered cases.
5. Click **Finish assessment**, then **Confirm finish**. This explicit action is needed because the uploaded code has no overall assessment-complete event.
6. Choose the after-rating and click **Submit and save results**.
7. Check the Console for `[MCI Evaluation] Results saved:`.
8. Use **Tools > MCI Evaluation > Open Results Folder**. Open the newest session folder. Inspect `session.csv`, `cases.csv` and `session.json`.
9. Stop Play and start again for a new session. Do not use prototype test records as participant-study results.

The desktop form is a development test harness; it uses mouse input independently of your existing XR EventSystem. It does not fix or replace the controller interaction. It does not freeze the rest of the simulation or block all actions before Start. For a controlled assessment, integration with the team's session/interaction gating is still required.

## 4. Check the core logic in Unity

Select **Tools > MCI Evaluation > Run Core Checks**. Expect `All core checks passed` in Console. The checks cover ratings, invalid transitions, duplicate case IDs, unanswered-case scoring, retagging, timestamps, external elapsed time, interruption status and CSV quoting/decimal format.

These are logic checks, not a Unity Play-mode or headset test. This package was syntax-checked outside Unity; it has not been compiled or run in your Unity project here. Do the first Play test on your feature branch.

Manual checks:

- Start is unavailable until a rating is selected; 0 and 10 both work.
- Time excludes before-rating and after-rating entry.
- With zero tags, answered/correct are zero and cases are unanswered.
- With one valid attached tag, the decision count increases once.
- Changing a tag category updates its final answer and revision count.
- Stopping Play before the post-rating exports an interrupted session, never a successful completed session.
- Pausing the application or Unity Editor records a technical issue; elapsed wall time is not silently shortened.
- No changes appear in the existing casualty scripts or `Env_Crash.unity`.

## 5. Try the XR world-space panel on Friday

1. Stop Play. Uncheck **Desktop Preview** on the StressEvaluation object's Session component.
2. Confirm **View Camera** is the headset camera inside XR Origin, not an unrelated preview camera.
3. Save, then Play. A world-space rating panel should appear about two metres in front of the camera.
4. Use the existing controller UI pointer and UI click action. The button/slider interaction uses the project's existing XR UI configuration; grip on a patient and UI clicking are different actions.
5. If the panel is not visible, select StressEvaluation during Play and click **Reposition world panel** in its Inspector.
6. If it is visible but cannot be clicked, resolve the existing XR ray/UI input configuration with the teammate who owns it. This package intentionally does not replace your EventSystem or alter the XR rig.

The panel uses a world-space Canvas with `TrackedDeviceGraphicRaycaster` and a normal `GraphicRaycaster`. The scene still needs the team's working XR UI Input Module and controller UI interactions. Do not add a second EventSystem as a workaround.

## 6. Hand off to Varsha

There is **no timer or session-manager script in the uploaded ZIP**. This prototype's wall-clock interval is an independent measurement between its Start and Finish, not a second countdown UI.

Available integration points on `StressEvaluationSession`:

- **On Assessment Started:** Inspector UnityEvent; connect the existing timer's intended start method here after checking its source.
- **FinishAssessment():** explicit manual finish, using this prototype's elapsed wall time.
- **FinishAssessmentWithElapsedSeconds(float seconds):** have the existing session manager call this once with its own elapsed time instead. This records `elapsed_source=external_timer`.
- **On Assessment Finished:** Inspector event for the existing flow after Finish is requested.
- **On Results Saved:** Inspector event after export succeeds.
- **RecordTechnicalIssue(string reason):** optional hook for tracking interruptions.

Choose one owner for assessment completion. Do not call both Finish methods for one run or start one timer at scene load and another after the baseline question. Do not wire a real timer by guessing method names; provide its current source first. A visible countdown remains a separate optional feature.

The observer reads `TriageTag` components parented directly to a patient, exactly as your uploaded `CasualtyPatient.AttachTag()` does. `TriageTag` already has to exist elsewhere for the uploaded patient script to compile; it was not included in the ZIP and is not replaced here. If its attachment behaviour has changed, review the observer before integration.

The observer snapshots the cases configured in `ScenarioData`, counts actual spawned patients, and preserves missing/unanswered cases in the denominator. It does not infer a total of ten from the spawn points. Duplicate case numbers are rejected. Tags already present at assessment start flag the run as having a technical issue. Category-change timestamps are seconds since assessment Start, **not time spent clinically assessing each patient**.

## 7. Files and results

- `Runtime/EvaluationRun.cs`: data, state rules and CSV formatting.
- `Runtime/StressEvaluationSession.cs`: before/after flow, events and export.
- `Runtime/StressEvaluationPatientObserver.cs`: passive observation of existing tags.
- `Runtime/StressEvaluationWorldPanel.cs`: XR-compatible world-space UI.
- `Runtime/StressEvaluationDesktopPreview.cs`: desktop mouse test form.
- `Editor/StressEvaluationTools.cs`: setup menu and Inspector helpers.
- `Editor/EvaluationCoreChecks.cs`: logic checks with no NUnit dependency.

Each session writes a unique folder beneath `Application.persistentDataPath/MCI_Evaluation/`. On Windows this is normally under `AppData/LocalLow/<CompanyName>/<ProductName>`, not Assets. The menu opens the actual location. Retrying an export overwrites that session's files rather than duplicating rows. No network upload is performed. The record uses a generated session ID and contains no participant-name field.

The 0–10 question is exploratory perceived stress, not a validated diagnostic instrument or NASA-TLX. No heart-rate measurement or NASA-TLX scoring is implemented. Use the separately agreed questionnaire/protocol for those measures. Exported case files include answer keys for the researcher's debrief; do not show those files during assessment.

## 8. Commit when the first test passes

Commit `Assets/Evaluation/StressFeature/`, its `.meta` files, and your workbench scene plus its `.meta`. Review any other changed files separately. Do not commit generated result files or change the shared `Env_Crash` scene yet.

Suggested summary: `Add stress-rating prototype and evaluation export`

Push the feature branch and open a PR for review when ready. Integrating a prefab/root object into Env_Crash remains a coordinated scene edit under your team's one-person-at-a-time rule.

## Reference documentation

- Unity persistent storage: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/application/persistentdatapath
- XR UI setup: https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/manual/ui-setup.html

Removal: outside Play mode, remove the new StressEvaluation root from the workbench, then delete `Assets/Evaluation/StressFeature` and its matching folder `.meta`. No existing casualty script needs reverting.
