# Experiment 1 Curvature Double Staircase 3D Preview And Response Fix

Date: 2026-06-10

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureReferenceView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`

## Reasons For Changes

- Replaced the previous IMGUI schematic Practice 1 preview with the existing 3D scene preview path used by the WMatchedArc scene.
- Added `Experiment1SceneLayoutController` control from the new double-staircase manager so `CameraVirtual`, the green plane, the pink curve, and the existing virtual finger object are shown only during Practice 1 ready.
- Kept the old staircase runtime components disabled; only the shared layout/camera and existing curve/finger/plane visual controllers are reused.
- Stopped drawing the full-screen IMGUI background during the Practice 1 3D preview so the camera render is visible.
- Drew the response arc and tempo guide directly from the UI controller using `DrawNow()` to avoid relying on separate `OnGUI` ordering.
- Enabled the tempo guide for Practice 1 response as well.
- Kept the break prompt hidden until `Remaining: 00:00`, but restored Space so it can advance the break at any time.

## Why The Previous Preview Was Different

The earlier change used a separate IMGUI schematic to avoid re-enabling the old staircase flow. That was safe, but it could not match WMatchedArc because WMatchedArc uses actual scene objects: `CameraVirtual`, `Experiment1PlaneController1C2D`, `Experiment1CurveController1C2D`, and `FingerController1C2D_Experiment1`. The virtual finger is driven by `AUTDController1C2D_Experiment1.CurrentFingerX`; on the plane the real and virtual finger share x/y on the plane, and over the convex curve the virtual finger keeps the same x while y is lifted by the curve geometry.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode and register a participant.
3. On Practice 1 ready, confirm the visible preview is the 3D `CameraVirtual` scene: green plane, pink convex curve, and the existing virtual finger object.
4. Move the tracked finger or mouse/simulated input used by the AUTD controller and confirm the virtual finger follows x; over the bump it rises in y.
5. Press Space to enter Practice 1 response and confirm the visual reference arc appears.
6. Confirm the tempo guide appears on response screens, including Practice 1 response.
7. Enter a break and confirm `Press [Space]...` appears only at `Remaining: 00:00`, while pressing Space before 00:00 still continues.

## Send-Call-Rate Estimate

No AUTD send-loop or TwinCAT link type code was changed. Reusing the existing 3D preview only affects camera/layout and visual objects. Expected send-call behavior remains the same as before, with the runtime debug loop/enqueue values still the source of truth; nominal display remains approximately 500 Hz when active.

## Remaining Uncertainty

- Unity Editor was not launched from Codex to avoid touching `Library`, `Logs`, `obj`, or `UserSettings`.
- The 3D preview depends on the existing `Experiment1SceneLayoutController`, `CameraVirtual`, curve/plane controllers, and `FingerController1C2D_Experiment1` references in the copied scene. The scene YAML indicates these objects/components exist and are enabled, but Play Mode visual confirmation is still required.
- If `AUTDController1C2D_Experiment1.CurrentFingerX` is not updated in the local test setup, the virtual finger may not visibly move even though the scene preview path is active.
