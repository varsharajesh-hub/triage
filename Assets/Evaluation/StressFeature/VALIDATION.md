# Validation status — prototype 2.1

Checked in the authoring environment:

- All eight C# files parsed successfully with the tree-sitter C# grammar.
- Existing .meta GUIDs match the previously delivered archive; new GUIDs are unique.
- Both UI presentations use the same visibility predicate: forms appear only at
  baseline, post-stress, workload, or failed-save retry. The XR root is deactivated
  while hidden; the session remains active.
- Data model and transition code reviewed: no pre-task TLX; explicit post-stress;
  six ordered workload ratings; no default selections; performance 0 good to 100 poor;
  Raw TLX missing until complete; assessment time frozen before questions.
- Core-check source extended to cover form visibility during/after the task,
  workload validation, scoring, partial data and frozen timing, alongside existing
  tag/CSV/time checks. These C# checks must be executed in Unity; they were not run here.
- Archive path safety, CRC, source-byte matching and .meta GUID preservation checked.
- No original casualty script, existing scene or EoM dependency is replaced.

Not verified here:

- Unity Editor and a C# compiler were not available. No claim is made that Unity
  compilation, the supplied core checks, Play mode, XR input, or headset operation passed.
- The installed team timer/session scripts, EoM version, H10 hardware and a real
  EoM HR CSV were not provided. Automatic finish-event integration, HR capture,
  marker creation and CSV import are not implemented or tested by this patch.
- Existing keyboard/controller assessment-panel issue is outside this patch.

Run Tools > MCI Evaluation > Run Core Checks, then the manual steps in README.

Version 2.1 adds date/TestN folder naming, safe labels and exclusive creation of the
initial session.json to avoid overwriting a concurrently claimed folder. Core-check
source now also covers increasing numbers, date reset, safe labels and preservation
of existing files. Those C# checks still require execution in Unity.
