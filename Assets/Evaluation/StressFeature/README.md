# MCI stress and workload evaluation — prototype 2.1

## Behavior

- Before simulation: one explicit stress rating, 0–10.
- After submission: no participant questionnaire, status HUD, completion message,
  or invisible question-canvas raycast surface during the simulation.
- Explicit FinishAssessment: stop assessment timing, then show the post-stress rating.
- After post-stress: six NASA-TLX dimensions, one question at a time, 0–100 in steps
  of 5. No default answers; every answer requires selection and submission.
- After the sixth answer: export results and hide the form. A failed save retains
  a retry form rather than hiding unsaved results.

NASA-TLX measures perceived workload. The before/after 0–10 question is a separate,
exploratory stress rating. Scores are not interchangeable. This implementation uses
**Raw TLX (unweighted)**: mean of the six scores. It does not implement the original
15 pairwise weighting comparisons. Performance uses **0 = Good, 100 = Poor**;
therefore all six higher scores contribute in the same workload direction.
This is a custom digital button presentation, not a claim of validation of this UI.
Review the instrument and scoring choice with your lecturer before study use.

## Upgrade and scene setup

See the ZIP's START_HERE.md. Replace the existing StressFeature folder using its
existing GUID-bearing .meta files. Keep the existing workbench object and references.
Set the serialized Software Version value to prototype-2.1 on the existing session.

For a fresh workbench only: Tools > MCI Evaluation > Add Stress Feature to Workbench.
The installer refuses Env_Crash and duplicate session objects. The workbench scene
name must begin with StressEvaluation_Workbench. Keep the session outside the
Crash_Environment prefab. No shared scene is included in this package.

## How to finish

**Operator test:** while playing, select StressEvaluation and click
Finish assessment (operator) in its session Inspector. Return to Game to answer.
The Desktop Preview component offers an optional small Finish button, off by default.

**Team integration:** connect the actual simulation/timer completion event to the
public parameterless `StressEvaluationSession.FinishAssessment()` method. If an
existing timer must supply the duration, use `FinishAssessmentWithElapsedSeconds(float)`
instead. Choose one completion owner. Stopping Play is an interruption, not completion.
No unknown team timer method or automatic finish-on-all-tags behavior is invented.

The public onAssessmentStarted/onAssessmentFinished/onResultsSaved UnityEvents
remain available. Existing clinical interactions are not gated by this prototype:
participants should only begin assessment after submitting the baseline rating.

## Desktop and XR

Desktop Preview uses mouse IMGUI and temporarily unlocks the cursor only while a
form is visible. The form scale is capped at 1x. Set Unity's Game view zoom to 1x too.

For XR testing, stop Play, uncheck Desktop Preview, assign the XR headset camera to
View Camera, save, then Play. The world canvas uses TrackedDeviceGraphicRaycaster
and the project's existing XR UI input. Do not create a second EventSystem.
The entire generated StressRatingCanvas is deactivated while hidden; the parent
session stays active to record tags and detect the post-assessment phase.
The operator can reposition the panel using the session Inspector button.

## Files and methods

Results: `Application.persistentDataPath/MCI_Evaluation/yyyy-MM-dd_TestN/`.
Tools > MCI Evaluation > Open Results Folder opens the parent results folder.
The date uses the computer's local calendar date at session creation. Test Label
(default Test) is configurable before Play; numbers continue above the highest
existing number for that date/label. An interrupted run also consumes a number.
Existing folders and their contents are retained. The random session ID remains
inside every export for linking data; UTC event timestamps are unchanged.
Rename older folders with Explorer/F2 only after stopping Play.

- session.json: checkpoint with explicit state, partial answers and technical issues.
- session.csv: summary, stress before/after, frozen elapsed seconds, accuracy, Raw TLX.
- workload.csv: six separate dimension scores, direction, method and timestamps.
- phase_events.csv: UTC events for aligning with external recordings.
- cases.csv: final triage choices, correctness, revision count and tag times since start.

Each session has a random ID; do not enter participant names. Link a separate
participant code to this ID in the study log. Do not commit real participant recordings
or exported evaluation results into the code repository.

Configured cases come from the assigned scenario. Missing spawned cases are flagged
and stay in the accuracy denominator. A repeated same-category tag is not another
answer; changing category updates the final decision. Tag times are measured from
the session start, not from a per-patient clinical-assessment-start event.

The observer depends on the direct-child tag parenting shown in the uploaded
CasualtyPatient.AttachTag implementation. Original scripts and TriageTag source are
not replaced. Application/editor pauses are flagged without silently subtracting time.
Elapsed assessment time excludes post-task questions. Stopping Play mid-questionnaire
retains partial answers with interrupted status and an empty overall Raw TLX score.

CSV exports quote fields and use invariant decimals. Saving retries overwrite files
for the same session ID. This is not a validated research data-management system.

## Required verification

1. Tools > MCI Evaluation > Run Core Checks; no red errors.
2. Baseline with no selection: submission disabled; 0 and 10 accepted when selected.
3. Valid baseline: questionnaire/backdrop gone, no blocked XR raycasts, normal controls.
4. Finish operator action: post form appears; elapsed time stops increasing.
5. Post stress: six sequential workload questions, no preselection, correct anchors.
6. Performance: explicitly 0 good to 100 poor; both endpoint selections work.
7. Last question saves all files and hides both desktop and world presentations.
8. Failed writes show a retry option; stopping early exports interrupted/partial data.
9. Separate XR/headset test with the team's working input system.
10. Match a genuine Excite-O-Meter recording to the phase times before collecting data.

Commit only reviewed feature scripts/meta and your workbench scene/meta on the feature
branch. Coordinate shared scene editing and open a PR for review.
