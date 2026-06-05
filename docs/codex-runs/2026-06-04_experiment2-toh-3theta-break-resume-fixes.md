# Experiment2_ToH_3Theta Break / Resume Fixes

## Summary

Fixed three Experiment2_ToH_3Theta issues found during Unity checks:

- Removed the duplicate small `Short break` participant status text during BreakInstruction.
- Allowed BreakInstruction resume with `S`, `Space`, or `Keypad0`.
- Hardened resume snapshot path handling so quoted paths, `file://` paths, trailing newlines, tabs, and hidden marks do not throw `ArgumentException`.

The changes are limited to Break / Resume / UI input handling. AUTD focus calculation, LatestOnlySingleSender, staircase update logic, Practice conditions, Progress calculation, Break insertion timing, and randomization CSV content were not changed. Send-call-rate estimate is not relevant because AUTD send code was not touched.

## Changed files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Removed BreakInstruction from participant status/progress visibility so only the main Break text displays `Short break`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Broadened Break resume keys.
  - Added EventSystem selection clearing around Registration completion, Break entry, and Resume confirmation.
  - Added safe resume path sanitization and safe file existence checks.
  - Added randomization CSV fallback to the current profile default path when the snapshot path no longer exists.

## Break UI duplicate fix

`BreakInstruction` is no longer treated as a participant status/progress state. This hides the small top status label during Break while keeping the large main Break body:

```text
Short break

You may relax your hand for a moment.
You may take off the headphones during the break.

Ask the experimenter if you need a longer break.

Before resuming, please put the headphones back on.
Press [S] when you are ready to continue.
```

TrialReady / StimulusActive progress display is unchanged.

## Break resume key handling

BreakInstruction now accepts:

```text
S
Space
Keypad0
```

Enter remains disabled for Break. `ResumeAfterBreak()` still turns AUTD stimulus off, clears selected response, clears `_lastCompletedStageBeforeBreak`, selects the next track only if needed, and transitions to `TrialReady`.

The status text now records:

```text
Break resume key detected.
Break finished. State -> TrialReady.
```

## UI focus clearing

Added `ClearEventSystemSelection()` using `EventSystem.current.SetSelectedGameObject(null)`.

Called at:

- Registration completion, before Practice or ResumeConfirmation flow.
- EnterBreakInstruction.
- ConfirmResumeAndContinue.

This reduces the chance that the registration InputField remains selected and consumes resume keys.

## Resume path sanitization

Replaced direct `Path.IsPathRooted()` usage with safe path resolution:

- trims whitespace
- removes wrapping `"..."`, `'...'`, and `` `...` ``
- accepts `file://` and `file:///` prefixes
- removes carriage returns, newlines, tabs, BOM, and common bidi/invisible marks
- catches exceptions from `Path.IsPathRooted`, `Path.Combine`, and `File.Exists`

Resume path errors are returned as user-facing errors instead of Unity exceptions, for example:

```text
Resume failed: invalid snapshot path. ...
Resume failed: snapshot file not found. path=...
```

On failure, no trial starts and stimulus remains off.

## Randomization CSV fallback

Resume restore now tries:

1. `snapshot.RandomizationCsvPath`, after safe resolution, if it exists.
2. `Experiment2ToHRandomizationLoader.DefaultCsvPath(staircaseProfile)` if the snapshot CSV path no longer exists.

The randomization identifier is still checked after fallback. If the selected CSV identifier does not match the snapshot identifier, Resume fails.

## What was not changed

- AUTD focus calculation
- LatestOnlySingleSender implementation
- W / theta_max parameterization
- Position / Strength method focus calculation
- left / right convex geometry
- staircase update rule
- condition generation
- randomization CSV meaning and ordering
- Practice conditions
- One / Two response keys
- Enter confirmation behavior outside Break/Resume
- HeadphoneInstruction behavior
- MainExperimentInstruction behavior
- Stage 0 and Stage 2 Break timing
- Progress calculation formula
- Position HighStart = 28 mm
- Strength HighStart = 56 mm

## Manual verification steps

1. Unity compile succeeds.
2. Complete Stage 0 in `Experiment2_ToH_3Theta` and confirm Break appears.
3. Confirm the small top `Short break` status label is not shown.
4. Confirm the main large `Short break` title and body remain shown.
5. During Break, confirm AUTD is off and Enter does not continue.
6. During Break, confirm `S`, `Space`, and `Keypad0` each transition to `TrialReady`.
7. Confirm the next trial can be started from `TrialReady`.
8. Confirm Break row is saved and `.resume.json` updates after Break.
9. Set `enableResumeFromSnapshot=true` and test these `resumeSnapshotPath` forms:
   - `C:/path/to/file.resume.json`
   - `"C:/path/to/file.resume.json"`
   - `'C:/path/to/file.resume.json'`
   - `file:///C:/path/to/file.resume.json`
   - a path with accidental trailing newline
10. Confirm invalid paths show `Resume failed: ...` in Registration instead of throwing `ArgumentException`.
11. Confirm valid resume shows ResumeConfirmation and `S` moves to `TrialReady`.
12. Confirm completedBreakStages survives Resume and Stage 0 Break does not show again.

## Remaining uncertainty

Unity Editor was not launched in this pass, so runtime input focus behavior and actual resume path variants still need Unity verification. Static checks confirmed:

- `BreakInstruction` is no longer part of participant main progress/status visibility.
- `BuildParticipantStatusText` no longer returns `Short break`.
- Break resume key check uses `IsBeginKeyDown() || IsResumeKeyDown()`.
- Modified C# files have balanced braces and parentheses.
