# Experiment1 hide P2/P3 TrialReady reference arc

Date: 2026-06-09

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`

## Reasons

- P2 and P3 TrialReady / PracticeInstruction screens were still showing the reference arc.
- Changed practice instruction entry so the reference curve is hidden during the instruction/ready phase.
- Kept the response-phase behavior unchanged: `BeginPracticeResponseState()` still shows the reference arc, and P3 still enables the projected-width marker only during response.

## Verification Performed

- `dotnet build Assembly-CSharp.csproj --no-restore`
  - Result: passed with 0 errors.
  - Existing warnings remained: assembly version conflicts for `System.Net.Http` and `System.Security.Cryptography.Algorithms`, nullable annotation warnings in `TrackingAM.cs`, and an async-without-await warning in `FixedLM.cs`.
- `git diff --check` on the edited file
  - Result: passed.
  - Git reported an existing LF-to-CRLF normalization warning for the script file.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Enter Play Mode in participant view.
3. Advance to P2 TrialReady.
4. Confirm the reference arc is not visible during the P2 TrialReady screen.
5. Start P2 and continue through the guide flow.
6. Confirm the reference arc appears only when P2 reaches the response screen.
7. Advance to P3 TrialReady.
8. Confirm the reference arc and projected-width marker are not visible during the P3 TrialReady screen.
9. Start P3 and continue through the guide flow.
10. Confirm the reference arc and projected-width marker appear during the P3 response screen.

## Send-Call-Rate Estimate

- No AUTD send-loop timing, focus generation, or haptic activation logic was changed.
- Expected send-call-rate impact: none.

## Remaining Uncertainty

- Unity Play Mode and AUTD hardware verification were not run from Codex.
- The visual phase timing should be confirmed manually in Unity because this change affects visibility across phase transitions.
