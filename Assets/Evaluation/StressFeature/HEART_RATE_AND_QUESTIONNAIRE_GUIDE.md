# Polar H10, Excite-O-Meter and workload presentation

## The easiest presentation

Use one heart-rate timeline, with **Time** on the horizontal axis and **Heart rate
(BPM)** on the vertical axis. Mark baseline, simulation start, simulation finish,
questionnaire and quiet recovery. Add one small summary table:

| Phase | Defined time window | Mean HR (BPM) | Change from baseline (BPM) | Valid sample count / gaps |
|---|---|---|---|---|
| Baseline | Agreed quiet baseline window | From actual data | Reference | From actual data |
| Simulation | Exact assessment start to finish | From actual data | During mean minus baseline mean | From actual data |
| Recovery | Agreed quiet post-task window | From actual data | Recovery mean minus baseline mean | From actual data |

Do not invent demonstration measurements. Use the same posture/rest protocol and
windows for everyone; record unavoidable differences. Heart rate also responds to
movement and posture. Present this as physiological response alongside self-reported
stress and workload, not as a diagnostic stress score.

## What the actual Excite-O-Meter software supports

The developer documents two parts:
1. Excite-O-Meter|Devices connects the H10 and streams data to Unity via LSL.
2. The Excite-O-Meter Unity package records sessions into CSV and supplies an offline
   visualizer with synchronized time series, event markers and screenshots.

Therefore a Devices app alone should not be assumed to have produced the Unity
session files. Confirm that the group's installation contains both the sender and
receiver/recorder, and verify a real saved recording before the study.
The public example documentation lists Unity 2021.3.17; compatibility with your
Unity 6 project and installed package version still requires testing.

For a quick class demonstration, use the built-in offline visualizer and show its
heart-rate trace after the run. For your report, use its actual HR CSV in Excel:
Data > From Text/CSV, identify the time and BPM columns, and insert an XY scatter
chart with time on X and heart rate on Y. Choose separators/decimal settings to match
the file. Do not substitute RR intervals (milliseconds) for BPM. Time may be an LSL
relative clock, not a UTC date. The exact headers and timestamp interpretation must
be checked in your exported sample before writing an automatic importer.

The built-in 'excitement level' is described by the developers as an early estimate,
not an objective medical or psychological measure. Use BPM, clearly labelled, for
this simple presentation rather than calling that estimate a validated stress score.

## Practical recording sequence

1. Finish controller practice. Fit H10 and confirm a plausible live signal.
2. Start one EoM recording BEFORE the quiet baseline; keep it running through the
   assessment, questionnaires and agreed quiet recovery. A pilot option is five
   minutes quiet rest, using the final minute as baseline; agree this with your tutor.
3. Record an EoM marker such as P01_BASELINE and maintain a mapping between the
   participant code, EoM recording folder and evaluation session ID.
4. At Unity's baseline submission, mark P01_SIM_START; at actual FinishAssessment,
   mark P01_SIM_END. Note operator delay if these are manual markers.
5. Complete the post-stress and six workload ratings. Mark the questionnaire interval.
   Then record a defined quiet recovery period with its own start/end markers.
6. Stop EoM AFTER recovery; open its saved session and inspect for missing data.
7. The stress package writes phase_events.csv with UTC assessment events. EoM has
   its own time base; synchronize using marker events or a checked time offset.
   Never subtract an LSL timestamp directly from a UTC date. Keep the raw recording.

If you instead report the first minute immediately after simulation, label it
'post-task including questionnaire' when questions were being answered. Do not call
it quiet recovery or compare it as though nothing else was happening.

No Bluetooth/LSL dependency, EoM package or automatic HR importer is added by this
stress-feature update. It does not automatically create EoM markers or connect to
your installed app. Send one de-identified genuine HR CSV and the app/version screen
for exact column mapping and a tailored graph/importer. Keep recordings out of Git.

## Questionnaire choice

Before: one current-stress question, 0 not at all stressed to 10 extremely stressed.
During: no questionnaire.
After: the same current-stress question, then all six NASA-TLX dimensions:

| Dimension | What the question asks about | Rating direction |
|---|---|---|
| Mental demand | Mental and perceptual activity | 0 low to 100 high |
| Physical demand | Physical activity | 0 low to 100 high |
| Temporal demand | Time pressure and task pace | 0 low to 100 high |
| Performance | Perceived success and satisfaction | 0 good to 100 poor |
| Effort | Mental and physical work needed for the achieved performance | 0 low to 100 high |
| Frustration | Insecurity, discouragement, irritation, stress and annoyance | 0 low to 100 high |

The UI uses 5-point steps. The six responses are stored individually. Their equally
weighted mean is exported as Raw TLX on 0–100. This is **unweighted**, not the original
weighted NASA-TLX procedure, which additionally uses 15 pairwise factor comparisons.
If the lecturer requires that original procedure, use NASA's official form/manual
and its comparison cards or add a separately reviewed weighting stage. Do not label
six equally weighted ratings as weighted NASA-TLX.

NASA-TLX measures perceived workload, not just stress. Do not administer questions
about an as-yet-unperformed task as the pre-simulation baseline. The 0–10 stress
rating is separate and exploratory. Do not combine BPM and Raw TLX into an invented
single stress score. The performance rating is self-reported; triage accuracy is a
separate objectively calculated measure.

## Primary references checked

- Excite-O-Meter developer repository: https://github.com/luisqtr/exciteometer
- User manual (architecture, CSV, limitations, tested versions):
  https://github.com/luisqtr/exciteometer/blob/main/docs/1_UserManual.md
- Device setup (H10, LSL and networking):
  https://github.com/luisqtr/exciteometer/blob/main/docs/2_SetupDevices.md
- NASA TLX official description and manual links:
  https://www.nasa.gov/human-systems-integration-division/nasa-task-load-index-tlx/
- NASA Cognitive Workload Assessment Methods, page 6, scale definitions:
  https://www.nasa.gov/wp-content/uploads/2023/12/ochmo-tb-032-cognitive-workload.pdf

No participant measurements were supplied or analyzed in this update.
