using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public enum Experiment1ReferenceAdjustmentMode
{
    LogRadius,
    LogCurvature,
    ExponentialControl
}

public enum ArcVerticalAlignment
{
    CenterAligned,
    EdgeAligned
}

public enum ReferenceStartDefinitionMode
{
    RadiusMm,
    ControlU,
    Endpoint
}

public class Experiment1ReferenceCurveController : MonoBehaviour
{
    private const float NormalizedLogRadiusDisplayMinMm = 25.0f;
    private const float NormalizedLogRadiusDisplayMaxMm = 2000.0f;
    private const float FallbackDisplayMmPerVirtualMm = 12.5f;
    private const string ReferenceCanvasName = "Experiment1ReferenceCanvas";
    private const string ReferencePanelName = "Experiment1ReferenceArcPanel";
    private const string ReferenceArcName = "ReferenceArc";
    private const string ProjectedWidthMarkerName = "ProjectedWidthMarker";
    private const string ProjectedWidthMarkerBarName = "ProjectedWidthMarkerBar";
    private const string ProjectedWidthMarkerLeftTickName = "ProjectedWidthMarkerLeftTick";
    private const string ProjectedWidthMarkerRightTickName = "ProjectedWidthMarkerRightTick";

    [Header("Reference Radius (virtual mm)")]
    [SerializeField] private float referenceRadiusMinMm = 2.0f;
    [SerializeField] private float referenceRadiusMaxMm = 100.0f;
    [SerializeField] private float lowStartInitialRadiusMm = 60.0f;
    [SerializeField] private float highStartInitialRadiusMm = 6.0f;
    [SerializeField] private float arcHalfWidthMm = 1.5f;
    [SerializeField] private ReferenceStartDefinitionMode startDefinitionMode = ReferenceStartDefinitionMode.ControlU;
    [SerializeField, Range(0.0f, 1.0f)] private float highStartInitialU = 0.15f;
    [SerializeField, Range(0.0f, 1.0f)] private float lowStartInitialU = 0.85f;

    [Header("Adjustment")]
    [SerializeField] private Experiment1ReferenceAdjustmentMode adjustmentMode = Experiment1ReferenceAdjustmentMode.LogRadius;
    [SerializeField] private float adjustmentStepRatio = 1.03f;
    [SerializeField] private float singlePressStepRatio = 1.02f;
    [SerializeField] private float holdStepRatio = 1.08f;
    [SerializeField] private float singlePressControlStep = 0.01f;
    [SerializeField] private float holdControlStep = 0.015f;
    [SerializeField] private float exponentialControlBeta = 6.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float controlU;

    [Header("Display Calibration")]
    [SerializeField] private float displayScalePxPerVirtualMm = 80.0f;
    [SerializeField] private float targetDisplayWidthMm = 50.0f;
    [SerializeField] private bool autoComputeDisplayScaleFromTargetWidth;
    [SerializeField] private float calibrationBarPx = 300.0f;
    [SerializeField] private float calibrationBarMeasuredMm = 50.0f;

    [Header("Extended Display Radius Mapping")]
    [SerializeField] private bool useExtendedDisplayRadiusMapping;
    [SerializeField] private float normalizedLogRadiusDisplayMinMm = NormalizedLogRadiusDisplayMinMm;
    [SerializeField] private float normalizedLogRadiusDisplaySemicircleMm = NormalizedLogRadiusDisplayMinMm;
    [SerializeField] private float normalizedLogRadiusDisplayMaxMm = NormalizedLogRadiusDisplayMaxMm;

    [Header("UI Mesh Drawing")]
    [SerializeField] private bool visible;
    [SerializeField] private bool showPreviewInExperimenterMode = true;
    [SerializeField] private int sampleCount = 64;
    [SerializeField] private float lineThicknessPx = 14.0f;
    [SerializeField] private Color panelBackgroundColor = Color.white;
    [SerializeField] private Color arcColor = new Color(1.0f, 0.6352941f, 0.6352941f, 1.0f);
    [SerializeField] private Color projectedWidthMarkerColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
    [SerializeField] private float projectedWidthMarkerThicknessPx = 4.0f;
    [SerializeField] private float projectedWidthMarkerTickHeightPx = 16.0f;
    [SerializeField] private float projectedWidthMarkerOffsetPx = 14.0f;
    [SerializeField] private Color calibrationColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
    [SerializeField] private bool showCalibrationBar = true;
    [SerializeField] private Vector2 experimenterCalibrationBarOffsetPx = new Vector2(0.0f, 18.0f);
    [SerializeField] private bool clampArcHalfWidthToRadius = true;
    [SerializeField] private ArcVerticalAlignment arcVerticalAlignment = ArcVerticalAlignment.EdgeAligned;
    [SerializeField] private Vector2 participantAnchorMin = new Vector2(0.08f, 0.28f);
    [SerializeField] private Vector2 participantAnchorMax = new Vector2(0.92f, 0.78f);
    [SerializeField] private Vector2 practiceParticipantAnchorMin = new Vector2(0.52f, 0.34f);
    [SerializeField] private Vector2 practiceParticipantAnchorMax = new Vector2(0.96f, 0.82f);
    [SerializeField] private Vector2 experimenterAnchorMin = new Vector2(0.55f, 0.56f);
    [SerializeField] private Vector2 experimenterAnchorMax = new Vector2(0.98f, 0.96f);
    [SerializeField] private Vector2 arcCenterOffsetPx = Vector2.zero;

    private readonly List<TrajectorySample> _trajectory = new List<TrajectorySample>();
    private readonly List<Vector2> _arcPoints = new List<Vector2>();
    private readonly List<Vector2> _projectedWidthMarkerPoints = new List<Vector2>();
    private float _currentReferenceRadiusMm;
    private float _initialReferenceRadiusMm;
    private float _initialControlU;
    private double _responseStartRealtimeSec;
    private Experiment1ViewMode _viewMode = Experiment1ViewMode.Experimenter;

    private Canvas _canvas;
    private RectTransform _panelRect;
    private Image _panelBackground;
    private Experiment1ReferenceArcGraphic _arcGraphic;
    private Experiment1ReferenceArcGraphic _projectedWidthMarkerGraphic;
    private Image _projectedWidthMarkerBar;
    private Image _projectedWidthMarkerLeftTick;
    private Image _projectedWidthMarkerRightTick;
    private Image _calibrationBar;
    private Image _calibrationLeftTick;
    private Image _calibrationRightTick;
    private bool _arcDirty = true;
    private bool _practiceParticipantLayoutActive;
    private bool _projectedWidthMarkerVisible;
    private float _projectedWidthMarkerDisplayMm = 10.0f;

    private struct TrajectorySample
    {
        public double ElapsedSec;
        public float RadiusMm;
    }

    public float CurrentReferenceRadiusVirtualMm => _currentReferenceRadiusMm;
    public float InitialReferenceRadiusVirtualMm => _initialReferenceRadiusMm;
    public float CurrentReferenceCurvatureVirtual => _currentReferenceRadiusMm > 0.0f ? 1.0f / _currentReferenceRadiusMm : 0.0f;
    public float ReferenceRadiusMinMm => referenceRadiusMinMm;
    public float ReferenceRadiusMaxMm => referenceRadiusMaxMm;
    public float LowStartReferenceRadiusMm => lowStartInitialRadiusMm;
    public float HighStartReferenceRadiusMm => highStartInitialRadiusMm;
    public ReferenceStartDefinitionMode StartDefinitionMode => startDefinitionMode;
    public float HighStartInitialU => Mathf.Clamp01(highStartInitialU);
    public float LowStartInitialU => Mathf.Clamp01(lowStartInitialU);
    public float ComputedHighStartRadius => startDefinitionMode == ReferenceStartDefinitionMode.Endpoint
        ? referenceRadiusMinMm
        : RadiusFromControlU(HighStartInitialU);
    public float ComputedLowStartRadius => startDefinitionMode == ReferenceStartDefinitionMode.Endpoint
        ? referenceRadiusMaxMm
        : RadiusFromControlU(LowStartInitialU);
    public float ArcHalfWidthMm => arcHalfWidthMm;
    public float EffectiveArcHalfWidthMm => clampArcHalfWidthToRadius
        ? Mathf.Min(ResolveArcHalfWidthMm(), Mathf.Max(0.001f, _currentReferenceRadiusMm * 0.999f))
        : ResolveArcHalfWidthMm();
    public float ArcHalfWidthOverCurrentRadius => _currentReferenceRadiusMm > 0.0f ? ResolveArcHalfWidthMm() / _currentReferenceRadiusMm : 0.0f;
    public float EffectiveArcHalfWidthOverCurrentRadius => _currentReferenceRadiusMm > 0.0f ? EffectiveArcHalfWidthMm / _currentReferenceRadiusMm : 0.0f;
    public bool IsArcHalfWidthClamped => clampArcHalfWidthToRadius && EffectiveArcHalfWidthMm < arcHalfWidthMm - 0.0001f;
    public ArcVerticalAlignment ArcVerticalAlignmentMode => arcVerticalAlignment;
    public Experiment1ReferenceAdjustmentMode AdjustmentMode => adjustmentMode;
    public float AdjustmentStepRatio => Mathf.Max(1.0001f, adjustmentStepRatio);
    public float SinglePressStepRatio => Mathf.Max(1.0001f, singlePressStepRatio);
    public float HoldStepRatio => Mathf.Max(1.0001f, holdStepRatio);
    public float SinglePressControlStep => Mathf.Clamp01(singlePressControlStep);
    public float HoldControlStep => Mathf.Clamp01(holdControlStep);
    public float ExponentialControlBeta => Mathf.Max(0.0f, exponentialControlBeta);
    public float ControlU => controlU;
    public float InitialControlU => _initialControlU;
    public bool ClampArcHalfWidthToRadius => clampArcHalfWidthToRadius;
    public float DisplayScalePxPerVirtualMm => displayScalePxPerVirtualMm;
    public float TargetDisplayWidthMm => targetDisplayWidthMm;
    public bool AutoComputeDisplayScaleFromTargetWidth => autoComputeDisplayScaleFromTargetWidth;
    public float ComputedDisplayScalePxPerVirtualMm => ComputeDisplayScalePxPerVirtualMm();
    public float ActualDisplayWidthMm => 2.0f * ResolveArcHalfWidthMm() * displayScalePxPerVirtualMm * ScreenMmPerPx;
    public float CalibrationBarPx => calibrationBarPx;
    public float CalibrationBarMeasuredMm => calibrationBarMeasuredMm;
    public float ScreenMmPerPx => calibrationBarPx > 0.0f ? calibrationBarMeasuredMm / calibrationBarPx : 0.0f;
    public float PhysicalScale => displayScalePxPerVirtualMm * ScreenMmPerPx;
    public float CurrentReferenceRadiusDisplayMm => _currentReferenceRadiusMm * PhysicalScale;
    public float MatchedVisualCurvature => CurrentReferenceRadiusDisplayMm > 0.0f ? 1.0f / CurrentReferenceRadiusDisplayMm : 0.0f;
    public float CurrentNormalizedLogRadiusX => NormalizedLogRadiusXFromDisplayRadiusMm(CurrentReferenceRadiusDisplayMm, ResolveDisplayRadiusMinMm(), ResolveDisplayRadiusMaxMm());
    public bool UseExtendedDisplayRadiusMapping => useExtendedDisplayRadiusMapping;
    public float RDisplayMinExtendedMm => ResolveDisplayRadiusMinMm();
    public float RDisplaySemicircleMm => ResolveDisplayRadiusSemicircleMm();
    public float RDisplayMaxMm => ResolveDisplayRadiusMaxMm();
    public string CurrentReferenceDisplayMode => ResolveReferenceDisplayMode(CurrentReferenceRadiusDisplayMm).ToString();
    public float CurrentReferenceDisplayWidthMm => ResolveReferenceDisplayWidthMm(CurrentReferenceRadiusDisplayMm);
    public int NumIncreaseKeyPresses { get; private set; }
    public int NumDecreaseKeyPresses { get; private set; }

    private void Awake()
    {
        UpdateDisplayScaleFromTargetWidthIfNeeded();
        EnsureUi();
        if (startDefinitionMode == ReferenceStartDefinitionMode.Endpoint)
        {
            SetControlU(1.0f);
        }
        else if (startDefinitionMode == ReferenceStartDefinitionMode.ControlU)
        {
            SetControlU(lowStartInitialU);
        }
        else
        {
            SetReferenceRadius(lowStartInitialRadiusMm);
        }

        _initialReferenceRadiusMm = _currentReferenceRadiusMm;
        _initialControlU = controlU;
        ApplyViewMode(_viewMode);
        UpdateArcMesh();
    }

    private void OnValidate()
    {
        referenceRadiusMinMm = Mathf.Max(0.001f, referenceRadiusMinMm);
        referenceRadiusMaxMm = Mathf.Max(referenceRadiusMinMm, referenceRadiusMaxMm);
        highStartInitialRadiusMm = Mathf.Clamp(highStartInitialRadiusMm, referenceRadiusMinMm, referenceRadiusMaxMm);
        lowStartInitialRadiusMm = Mathf.Clamp(lowStartInitialRadiusMm, referenceRadiusMinMm, referenceRadiusMaxMm);
        highStartInitialU = Mathf.Clamp01(highStartInitialU);
        lowStartInitialU = Mathf.Clamp01(lowStartInitialU);
        arcHalfWidthMm = Mathf.Max(0.001f, arcHalfWidthMm);
        adjustmentStepRatio = Mathf.Max(1.0001f, adjustmentStepRatio);
        singlePressStepRatio = Mathf.Max(1.0001f, singlePressStepRatio);
        holdStepRatio = Mathf.Max(1.0001f, holdStepRatio);
        singlePressControlStep = Mathf.Clamp01(singlePressControlStep);
        holdControlStep = Mathf.Clamp01(holdControlStep);
        exponentialControlBeta = Mathf.Max(0.0f, exponentialControlBeta);
        controlU = Mathf.Clamp01(controlU);
        displayScalePxPerVirtualMm = Mathf.Max(0.001f, displayScalePxPerVirtualMm);
        targetDisplayWidthMm = Mathf.Max(0.001f, targetDisplayWidthMm);
        calibrationBarPx = Mathf.Max(0.001f, calibrationBarPx);
        calibrationBarMeasuredMm = Mathf.Max(0.001f, calibrationBarMeasuredMm);
        normalizedLogRadiusDisplayMinMm = Mathf.Max(0.001f, normalizedLogRadiusDisplayMinMm);
        normalizedLogRadiusDisplayMaxMm = Mathf.Max(normalizedLogRadiusDisplayMinMm, normalizedLogRadiusDisplayMaxMm);
        normalizedLogRadiusDisplaySemicircleMm = Mathf.Clamp(
            normalizedLogRadiusDisplaySemicircleMm,
            normalizedLogRadiusDisplayMinMm,
            normalizedLogRadiusDisplayMaxMm);
        UpdateDisplayScaleFromTargetWidthIfNeeded();
        sampleCount = Mathf.Max(3, sampleCount);
        lineThicknessPx = Mathf.Max(1.0f, lineThicknessPx);
        projectedWidthMarkerThicknessPx = Mathf.Max(1.0f, projectedWidthMarkerThicknessPx);
        projectedWidthMarkerTickHeightPx = Mathf.Max(1.0f, projectedWidthMarkerTickHeightPx);
        projectedWidthMarkerOffsetPx = Mathf.Max(0.0f, projectedWidthMarkerOffsetPx);
        _projectedWidthMarkerDisplayMm = Mathf.Max(0.0f, _projectedWidthMarkerDisplayMm);
        _arcDirty = true;
    }

    private void LateUpdate()
    {
        EnsureUi();
        UpdateDisplayScaleFromTargetWidthIfNeeded();
        ApplyVisibility();

        if (_arcDirty || (_panelRect != null && _panelRect.hasChanged))
        {
            UpdateArcMesh();
        }
    }

    public void ResetForStartType(Experiment1StartType startType)
    {
        NumIncreaseKeyPresses = 0;
        NumDecreaseKeyPresses = 0;
        _trajectory.Clear();

        if (startDefinitionMode == ReferenceStartDefinitionMode.Endpoint)
        {
            SetControlU(startType == Experiment1StartType.LowStart ? 1.0f : 0.0f);
        }
        else if (startDefinitionMode == ReferenceStartDefinitionMode.ControlU)
        {
            var initialU = startType == Experiment1StartType.LowStart
                ? LowStartInitialU
                : HighStartInitialU;
            SetControlU(initialU);
        }
        else
        {
            var initialRadius = startType == Experiment1StartType.LowStart
                ? lowStartInitialRadiusMm
                : highStartInitialRadiusMm;
            SetReferenceRadius(initialRadius);
        }

        _initialReferenceRadiusMm = _currentReferenceRadiusMm;
        _initialControlU = controlU;
        UpdateArcMesh();
    }

    public void BeginResponse()
    {
        NumIncreaseKeyPresses = 0;
        NumDecreaseKeyPresses = 0;
        _trajectory.Clear();
        _responseStartRealtimeSec = Time.realtimeSinceStartup;
        RecordTrajectorySample(0.0);
        UpdateArcMesh();
    }

    public void IncreaseCurvature()
    {
        IncreaseCurvature(false);
    }

    public void IncreaseCurvature(bool isHoldStep)
    {
        AdjustRadius(true, isHoldStep);
        NumIncreaseKeyPresses++;
        RecordTrajectorySample(GetElapsedResponseSec());
        UpdateArcMesh();
    }

    public void DecreaseCurvature()
    {
        DecreaseCurvature(false);
    }

    public void DecreaseCurvature(bool isHoldStep)
    {
        AdjustRadius(false, isHoldStep);
        NumDecreaseKeyPresses++;
        RecordTrajectorySample(GetElapsedResponseSec());
        UpdateArcMesh();
    }

    public void SetVisible(bool isVisible)
    {
        visible = isVisible;
        ApplyVisibility();
    }

    public void SetProjectedWidthMarker(bool isVisible, float projectedWidthMm)
    {
        _projectedWidthMarkerVisible = isVisible && projectedWidthMm > 0.0f;
        _projectedWidthMarkerDisplayMm = Mathf.Max(0.0f, projectedWidthMm);
        _arcDirty = true;
    }

    public void SetViewMode(Experiment1ViewMode viewMode)
    {
        if (_viewMode == viewMode && _panelRect != null)
        {
            ApplyVisibility();
            return;
        }

        _viewMode = viewMode;
        EnsureUi();
        ApplyViewMode(viewMode);
        ApplyVisibility();
        UpdateArcMesh();
    }

    public void SetPracticeParticipantLayoutActive(bool active)
    {
        if (_practiceParticipantLayoutActive == active)
        {
            return;
        }

        _practiceParticipantLayoutActive = active;
        ApplyViewMode(_viewMode);
        ApplyVisibility();
        UpdateArcMesh();
    }

    public void SetReferenceRadiusVirtualMm(float radiusMm)
    {
        SetReferenceRadius(radiusMm);
        UpdateArcMesh();
    }

    public void SetNormalizedLogRadiusX(float x)
    {
        var clampedX = Mathf.Clamp01(x);
        var displayRadiusMm = DisplayRadiusMmFromNormalizedLogRadiusX(
            clampedX,
            ResolveDisplayRadiusMinMm(),
            ResolveDisplayRadiusMaxMm());
        var virtualRadiusMm = displayRadiusMm / ResolveDisplayMmPerVirtualMm();
        SetReferenceRadius(virtualRadiusMm);
        UpdateArcMesh();
    }

    public void SetNormalizedLogRadiusXForDisplayProfile(
        float x,
        float displayMinMm,
        float displaySemicircleMm,
        float displayMaxMm,
        float targetReferenceWidthMm)
    {
        ConfigureNormalizedLogDisplayMapping(
            displayMinMm,
            displaySemicircleMm,
            displayMaxMm,
            true,
            targetReferenceWidthMm);
        SetNormalizedLogRadiusX(x);
    }

    public void ConfigureNormalizedLogDisplayMapping(
        float displayMinMm,
        float displaySemicircleMm,
        float displayMaxMm,
        bool useExtendedMapping)
    {
        ConfigureNormalizedLogDisplayMapping(
            displayMinMm,
            displaySemicircleMm,
            displayMaxMm,
            useExtendedMapping,
            displaySemicircleMm * 2.0f);
    }

    public void ConfigureNormalizedLogDisplayMapping(
        float displayMinMm,
        float displaySemicircleMm,
        float displayMaxMm,
        bool useExtendedMapping,
        float targetReferenceWidthMm)
    {
        useExtendedDisplayRadiusMapping = useExtendedMapping;
        normalizedLogRadiusDisplayMinMm = Mathf.Max(0.001f, displayMinMm);
        normalizedLogRadiusDisplayMaxMm = Mathf.Max(normalizedLogRadiusDisplayMinMm, displayMaxMm);
        normalizedLogRadiusDisplaySemicircleMm = Mathf.Clamp(
            displaySemicircleMm,
            normalizedLogRadiusDisplayMinMm,
            normalizedLogRadiusDisplayMaxMm);
        targetDisplayWidthMm = Mathf.Max(0.001f, targetReferenceWidthMm);
        UpdateDisplayScaleFromTargetWidthIfNeeded();
        var displayMmPerVirtualMm = ResolveDisplayMmPerVirtualMm();
        referenceRadiusMinMm = Mathf.Min(referenceRadiusMinMm, normalizedLogRadiusDisplayMinMm / displayMmPerVirtualMm);
        referenceRadiusMaxMm = Mathf.Max(referenceRadiusMaxMm, normalizedLogRadiusDisplayMaxMm / displayMmPerVirtualMm);
        _arcDirty = true;
    }

    public static float DisplayRadiusMmFromNormalizedLogRadiusX(float x)
    {
        return DisplayRadiusMmFromNormalizedLogRadiusX(
            x,
            NormalizedLogRadiusDisplayMinMm,
            NormalizedLogRadiusDisplayMaxMm);
    }

    public static float MatchedVisualCurvatureFromNormalizedLogRadiusX(float x)
    {
        return 1.0f / Mathf.Max(0.000001f, DisplayRadiusMmFromNormalizedLogRadiusX(x));
    }

    public static float NormalizedLogRadiusXFromDisplayRadiusMm(float displayRadiusMm)
    {
        return NormalizedLogRadiusXFromDisplayRadiusMm(
            displayRadiusMm,
            NormalizedLogRadiusDisplayMinMm,
            NormalizedLogRadiusDisplayMaxMm);
    }

    private static float DisplayRadiusMmFromNormalizedLogRadiusX(float x, float displayMinMm, float displayMaxMm)
    {
        var minRadius = Mathf.Max(0.001f, displayMinMm);
        var maxRadius = Mathf.Max(minRadius, displayMaxMm);
        return minRadius * Mathf.Pow(maxRadius / minRadius, Mathf.Clamp01(x));
    }

    private static float NormalizedLogRadiusXFromDisplayRadiusMm(float displayRadiusMm, float displayMinMm, float displayMaxMm)
    {
        var minRadius = Mathf.Max(0.001f, displayMinMm);
        var maxRadius = Mathf.Max(minRadius, displayMaxMm);
        var safeRadius = Mathf.Clamp(
            displayRadiusMm,
            minRadius,
            maxRadius);
        var denominator = Mathf.Log(maxRadius / minRadius);
        return denominator > 0.000001f
            ? Mathf.Clamp01(Mathf.Log(safeRadius / minRadius) / denominator)
            : 0.0f;
    }

    public void SetCalibrationBarMeasuredMm(float measuredMm)
    {
        calibrationBarMeasuredMm = Mathf.Max(0.001f, measuredMm);
        UpdateDisplayScaleFromTargetWidthIfNeeded();
        _arcDirty = true;
    }

    public void RefreshDisplayScaleFromTargetWidth()
    {
        UpdateDisplayScaleFromTargetWidthIfNeeded();
    }

    public string BuildTrajectoryString()
    {
        var builder = new StringBuilder(_trajectory.Count * 16);

        for (var i = 0; i < _trajectory.Count; i++)
        {
            if (i > 0) builder.Append(';');
            builder.Append(_trajectory[i].ElapsedSec.ToString("F3", CultureInfo.InvariantCulture));
            builder.Append(':');
            builder.Append(_trajectory[i].RadiusMm.ToString("F3", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    private void EnsureUi()
    {
        if (_canvas != null && _panelRect != null && _arcGraphic != null && _projectedWidthMarkerGraphic != null)
        {
            return;
        }

        ReuseExistingRuntimeUi();
        RemoveDuplicateRuntimeCanvases();

        if (_canvas == null)
        {
            var canvasObject = new GameObject(ReferenceCanvasName);
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 90;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (_panelRect == null)
        {
            var panelObject = new GameObject(ReferencePanelName);
            panelObject.transform.SetParent(_canvas.transform, false);
            _panelRect = panelObject.AddComponent<RectTransform>();
            _panelBackground = panelObject.AddComponent<Image>();
            _panelBackground.raycastTarget = false;
        }
        else if (_panelBackground == null)
        {
            _panelBackground = _panelRect.GetComponent<Image>() ?? _panelRect.gameObject.AddComponent<Image>();
            _panelBackground.raycastTarget = false;
        }

        if (_arcGraphic == null)
        {
            _arcGraphic = CreateArcGraphic(ReferenceArcName, _panelRect);
        }

        if (_projectedWidthMarkerGraphic == null)
        {
            _projectedWidthMarkerGraphic = CreateArcGraphic(ProjectedWidthMarkerName, _panelRect);
        }

        _projectedWidthMarkerBar ??= CreateCenteredImage(ProjectedWidthMarkerBarName, _panelRect);
        _projectedWidthMarkerLeftTick ??= CreateCenteredImage(ProjectedWidthMarkerLeftTickName, _panelRect);
        _projectedWidthMarkerRightTick ??= CreateCenteredImage(ProjectedWidthMarkerRightTickName, _panelRect);
        _calibrationBar ??= CreateImage("CalibrationBar", _panelRect);
        _calibrationLeftTick ??= CreateImage("CalibrationLeftTick", _panelRect);
        _calibrationRightTick ??= CreateImage("CalibrationRightTick", _panelRect);

        RemoveDuplicateChildren();
        _arcDirty = true;
    }

    private void ReuseExistingRuntimeUi()
    {
        var canvasTransform = transform.Find(ReferenceCanvasName);
        if (canvasTransform != null)
        {
            _canvas = canvasTransform.GetComponent<Canvas>();
            _panelRect = canvasTransform.Find(ReferencePanelName) as RectTransform;
        }

        if (_panelRect != null)
        {
            _panelBackground = _panelRect.GetComponent<Image>();
            var arcTransform = _panelRect.Find(ReferenceArcName);
            if (arcTransform != null)
            {
                _arcGraphic = arcTransform.GetComponent<Experiment1ReferenceArcGraphic>();
            }

            var markerTransform = _panelRect.Find(ProjectedWidthMarkerName);
            if (markerTransform != null)
            {
                _projectedWidthMarkerGraphic = markerTransform.GetComponent<Experiment1ReferenceArcGraphic>();
            }

            var markerBarTransform = _panelRect.Find(ProjectedWidthMarkerBarName);
            if (markerBarTransform != null)
            {
                _projectedWidthMarkerBar = markerBarTransform.GetComponent<Image>();
            }

            var markerLeftTickTransform = _panelRect.Find(ProjectedWidthMarkerLeftTickName);
            if (markerLeftTickTransform != null)
            {
                _projectedWidthMarkerLeftTick = markerLeftTickTransform.GetComponent<Image>();
            }

            var markerRightTickTransform = _panelRect.Find(ProjectedWidthMarkerRightTickName);
            if (markerRightTickTransform != null)
            {
                _projectedWidthMarkerRightTick = markerRightTickTransform.GetComponent<Image>();
            }
        }
    }

    private void RemoveDuplicateRuntimeCanvases()
    {
        var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        var keptOwnedCanvas = false;

        for (var i = 0; i < canvases.Length; i++)
        {
            var candidate = canvases[i];
            if (candidate == null || candidate.name != ReferenceCanvasName)
            {
                continue;
            }

            if (_canvas != null && candidate == _canvas)
            {
                keptOwnedCanvas = true;
                continue;
            }

            if (!keptOwnedCanvas && candidate.transform.IsChildOf(transform))
            {
                _canvas = candidate;
                keptOwnedCanvas = true;
                continue;
            }

            Destroy(candidate.gameObject);
        }
    }

    private static Experiment1ReferenceArcGraphic CreateArcGraphic(string objectName, RectTransform parent)
    {
        var graphObject = new GameObject(objectName);
        graphObject.transform.SetParent(parent, false);

        var rect = graphObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var graphic = graphObject.AddComponent<Experiment1ReferenceArcGraphic>();
        graphic.raycastTarget = false;
        return graphic;
    }

    private static Image CreateImage(string objectName, RectTransform parent)
    {
        var imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);

        var rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.0f);
        rect.anchorMax = new Vector2(0.5f, 0.0f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        var image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static Image CreateCenteredImage(string objectName, RectTransform parent)
    {
        var imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);

        var rect = imageObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        var image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private void ApplyViewMode(Experiment1ViewMode viewMode)
    {
        if (_panelRect == null)
        {
            return;
        }

        if (viewMode == Experiment1ViewMode.Participant)
        {
            _panelRect.anchorMin = _practiceParticipantLayoutActive ? practiceParticipantAnchorMin : participantAnchorMin;
            _panelRect.anchorMax = _practiceParticipantLayoutActive ? practiceParticipantAnchorMax : participantAnchorMax;
        }
        else
        {
            _panelRect.anchorMin = experimenterAnchorMin;
            _panelRect.anchorMax = experimenterAnchorMax;
        }

        _panelRect.offsetMin = Vector2.zero;
        _panelRect.offsetMax = Vector2.zero;
        _panelRect.hasChanged = true;

        if (_panelBackground != null)
        {
            _panelBackground.color = panelBackgroundColor;
        }

        _arcDirty = true;
    }

    private void ApplyVisibility()
    {
        if (_canvas == null)
        {
            return;
        }

        var shouldShow = visible || (_viewMode == Experiment1ViewMode.Experimenter && showPreviewInExperimenterMode);
        _canvas.gameObject.SetActive(shouldShow);
    }

    private void UpdateArcMesh()
    {
        if (_panelRect == null || _arcGraphic == null)
        {
            return;
        }

        _arcPoints.Clear();

        var samples = Mathf.Max(3, sampleCount);
        var panelSize = _panelRect.rect.size;
        var center = arcCenterOffsetPx;
        var rMm = Mathf.Max(referenceRadiusMinMm, _currentReferenceRadiusMm);
        var baseArcHalfWidthMm = ResolveArcHalfWidthMm();
        var drawHalfWidthMm = clampArcHalfWidthToRadius
            ? Mathf.Min(baseArcHalfWidthMm, Mathf.Max(0.001f, rMm * 0.999f))
            : baseArcHalfWidthMm;
        var edgeRoot = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm - drawHalfWidthMm * drawHalfWidthMm));

        for (var i = 0; i < samples; i++)
        {
            var t = samples <= 1 ? 0.5f : i / (float)(samples - 1);
            var xMm = Mathf.Lerp(-drawHalfWidthMm, drawHalfWidthMm, t);
            var root = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm - xMm * xMm));
            var yMm = arcVerticalAlignment == ArcVerticalAlignment.EdgeAligned
                ? root - edgeRoot
                : rMm - root;
            var yPx = arcVerticalAlignment == ArcVerticalAlignment.EdgeAligned
                ? yMm * displayScalePxPerVirtualMm
                : -yMm * displayScalePxPerVirtualMm;

            _arcPoints.Add(new Vector2(
                center.x + xMm * displayScalePxPerVirtualMm,
                center.y + yPx));
        }

        _arcGraphic.SetArc(_arcPoints, lineThicknessPx, arcColor);
        UpdateProjectedWidthMarker(center, rMm, drawHalfWidthMm, edgeRoot);
        UpdateCalibrationBar(panelSize);
        _arcDirty = false;
        _panelRect.hasChanged = false;
    }

    private void UpdateProjectedWidthMarker(Vector2 center, float rMm, float drawHalfWidthMm, float edgeRoot)
    {
        _projectedWidthMarkerPoints.Clear();

        _projectedWidthMarkerGraphic?.SetArc(_projectedWidthMarkerPoints, projectedWidthMarkerThicknessPx, projectedWidthMarkerColor);

        if (!_projectedWidthMarkerVisible || _projectedWidthMarkerDisplayMm <= 0.0f)
        {
            SetProjectedWidthMarkerImagesVisible(false);
            return;
        }

        var displayMmPerVirtualMm = ResolveDisplayMmPerVirtualMm();
        var markerHalfWidthMm = Mathf.Min(
            drawHalfWidthMm,
            (_projectedWidthMarkerDisplayMm * 0.5f) / Mathf.Max(0.000001f, displayMmPerVirtualMm));
        if (markerHalfWidthMm <= 0.0001f)
        {
            SetProjectedWidthMarkerImagesVisible(false);
            return;
        }

        var topRoot = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm));
        var topYMm = arcVerticalAlignment == ArcVerticalAlignment.EdgeAligned
            ? topRoot - edgeRoot
            : rMm - topRoot;
        var topYPx = arcVerticalAlignment == ArcVerticalAlignment.EdgeAligned
            ? topYMm * displayScalePxPerVirtualMm
            : -topYMm * displayScalePxPerVirtualMm;
        var widthPx = markerHalfWidthMm * 2.0f * displayScalePxPerVirtualMm;
        var y = center.y + topYPx + lineThicknessPx * 0.5f + projectedWidthMarkerOffsetPx;

        SetProjectedWidthMarkerImagesVisible(true);
        ConfigureImage(
            _projectedWidthMarkerBar,
            new Vector2(center.x, y),
            new Vector2(widthPx, projectedWidthMarkerThicknessPx),
            projectedWidthMarkerColor);
        ConfigureImage(
            _projectedWidthMarkerLeftTick,
            new Vector2(center.x - widthPx * 0.5f, y),
            new Vector2(projectedWidthMarkerThicknessPx, projectedWidthMarkerTickHeightPx),
            projectedWidthMarkerColor);
        ConfigureImage(
            _projectedWidthMarkerRightTick,
            new Vector2(center.x + widthPx * 0.5f, y),
            new Vector2(projectedWidthMarkerThicknessPx, projectedWidthMarkerTickHeightPx),
            projectedWidthMarkerColor);
    }

    private void SetProjectedWidthMarkerImagesVisible(bool isVisible)
    {
        SetImageVisible(_projectedWidthMarkerBar, isVisible);
        SetImageVisible(_projectedWidthMarkerLeftTick, isVisible);
        SetImageVisible(_projectedWidthMarkerRightTick, isVisible);
    }

    private void UpdateCalibrationBar(Vector2 panelSize)
    {
        var barVisible = showCalibrationBar && calibrationBarPx > 0.0f && _viewMode != Experiment1ViewMode.Participant;
        SetImageVisible(_calibrationBar, barVisible);
        SetImageVisible(_calibrationLeftTick, barVisible);
        SetImageVisible(_calibrationRightTick, barVisible);

        if (!barVisible)
        {
            return;
        }

        var y = Mathf.Max(16.0f, panelSize.y * 0.08f);
        var tickHeight = 12.0f;
        var offset = _viewMode == Experiment1ViewMode.Experimenter
            ? experimenterCalibrationBarOffsetPx
            : Vector2.zero;

        ConfigureImage(_calibrationBar, new Vector2(0.0f, y) + offset, new Vector2(calibrationBarPx, 2.0f), calibrationColor);
        ConfigureImage(_calibrationLeftTick, new Vector2(-calibrationBarPx * 0.5f, y) + offset, new Vector2(2.0f, tickHeight), calibrationColor);
        ConfigureImage(_calibrationRightTick, new Vector2(calibrationBarPx * 0.5f, y) + offset, new Vector2(2.0f, tickHeight), calibrationColor);
    }

    private static void SetImageVisible(Image image, bool isVisible)
    {
        if (image != null)
        {
            image.enabled = isVisible;
        }
    }

    private static void ConfigureImage(Image image, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        if (image == null)
        {
            return;
        }

        var rect = image.rectTransform;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        image.color = color;
    }

    private void AdjustRadius(bool increaseCurvature)
    {
        AdjustRadius(increaseCurvature, false);
    }

    private void AdjustRadius(bool increaseCurvature, bool isHoldStep)
    {
        if (adjustmentMode == Experiment1ReferenceAdjustmentMode.ExponentialControl)
        {
            AdjustExponentialControl(increaseCurvature, isHoldStep);
            return;
        }

        var ratio = isHoldStep ? HoldStepRatio : SinglePressStepRatio;

        switch (adjustmentMode)
        {
            case Experiment1ReferenceAdjustmentMode.LogCurvature:
                _currentReferenceRadiusMm = increaseCurvature
                    ? _currentReferenceRadiusMm / ratio
                    : _currentReferenceRadiusMm * ratio;
                break;
            case Experiment1ReferenceAdjustmentMode.LogRadius:
            default:
                _currentReferenceRadiusMm = increaseCurvature
                    ? _currentReferenceRadiusMm / ratio
                    : _currentReferenceRadiusMm * ratio;
                break;
        }

        _currentReferenceRadiusMm = Mathf.Clamp(_currentReferenceRadiusMm, referenceRadiusMinMm, referenceRadiusMaxMm);
        controlU = ControlUFromRadius(_currentReferenceRadiusMm);
    }

    private void AdjustExponentialControl(bool increaseCurvature, bool isHoldStep)
    {
        var step = isHoldStep ? HoldControlStep : SinglePressControlStep;
        controlU = Mathf.Clamp01(controlU + (increaseCurvature ? -step : step));
        _currentReferenceRadiusMm = RadiusFromControlU(controlU);
    }

    private void UpdateDisplayScaleFromTargetWidthIfNeeded()
    {
        displayScalePxPerVirtualMm = Mathf.Max(0.001f, displayScalePxPerVirtualMm);
        targetDisplayWidthMm = Mathf.Max(0.001f, targetDisplayWidthMm);
        calibrationBarPx = Mathf.Max(0.001f, calibrationBarPx);
        calibrationBarMeasuredMm = Mathf.Max(0.001f, calibrationBarMeasuredMm);

        if (!autoComputeDisplayScaleFromTargetWidth)
        {
            return;
        }

        var computedScale = ComputeDisplayScalePxPerVirtualMm();
        if (!Mathf.Approximately(displayScalePxPerVirtualMm, computedScale))
        {
            displayScalePxPerVirtualMm = computedScale;
            _arcDirty = true;
        }
    }

    private float ComputeDisplayScalePxPerVirtualMm()
    {
        var virtualArcWidthMm = 2.0f * Mathf.Max(0.001f, arcHalfWidthMm);
        var screenMmPerPx = ScreenMmPerPx;

        if (screenMmPerPx <= 0.000001f)
        {
            return Mathf.Max(0.001f, displayScalePxPerVirtualMm);
        }

        return Mathf.Max(0.001f, targetDisplayWidthMm / (virtualArcWidthMm * screenMmPerPx));
    }

    private float ResolveDisplayMmPerVirtualMm()
    {
        var scale = PhysicalScale;
        return scale > 0.000001f ? scale : FallbackDisplayMmPerVirtualMm;
    }

    private float ResolveArcHalfWidthMm()
    {
        if (!useExtendedDisplayRadiusMapping)
        {
            return Mathf.Max(0.001f, arcHalfWidthMm);
        }

        var displayMmPerVirtualMm = ResolveDisplayMmPerVirtualMm();
        var displayHalfWidthMm = ResolveReferenceDisplayWidthMm(CurrentReferenceRadiusDisplayMm) * 0.5f;
        return Mathf.Max(0.001f, displayHalfWidthMm / displayMmPerVirtualMm);
    }

    private float ResolveDisplayRadiusMinMm()
    {
        return useExtendedDisplayRadiusMapping
            ? Mathf.Max(0.001f, normalizedLogRadiusDisplayMinMm)
            : NormalizedLogRadiusDisplayMinMm;
    }

    private float ResolveDisplayRadiusSemicircleMm()
    {
        if (!useExtendedDisplayRadiusMapping)
        {
            return NormalizedLogRadiusDisplayMinMm;
        }

        return Mathf.Clamp(
            normalizedLogRadiusDisplaySemicircleMm,
            ResolveDisplayRadiusMinMm(),
            ResolveDisplayRadiusMaxMm());
    }

    private float ResolveDisplayRadiusMaxMm()
    {
        return useExtendedDisplayRadiusMapping
            ? Mathf.Max(ResolveDisplayRadiusMinMm(), normalizedLogRadiusDisplayMaxMm)
            : NormalizedLogRadiusDisplayMaxMm;
    }

    private float ResolveReferenceDisplayWidthMm(float rDisplayMm)
    {
        if (!useExtendedDisplayRadiusMapping)
        {
            return Mathf.Max(0.001f, 2.0f * arcHalfWidthMm * ResolveDisplayMmPerVirtualMm());
        }

        var safeRadius = Mathf.Clamp(rDisplayMm, ResolveDisplayRadiusMinMm(), ResolveDisplayRadiusMaxMm());
        var semicircleRadius = ResolveDisplayRadiusSemicircleMm();
        return safeRadius < semicircleRadius
            ? safeRadius * 2.0f
            : semicircleRadius * 2.0f;
    }

    private Experiment1ReferenceCurveDisplayMode ResolveReferenceDisplayMode(float rDisplayMm)
    {
        return useExtendedDisplayRadiusMapping &&
               rDisplayMm < ResolveDisplayRadiusSemicircleMm()
            ? Experiment1ReferenceCurveDisplayMode.SmallSemicircle
            : Experiment1ReferenceCurveDisplayMode.FixedWidthArc;
    }

    private float RadiusFromControlU(float u)
    {
        var minRadius = Mathf.Max(0.001f, referenceRadiusMinMm);
        var maxRadius = Mathf.Max(minRadius, referenceRadiusMaxMm);
        var logRange = Mathf.Log(maxRadius / minRadius);

        if (logRange <= 0.000001f)
        {
            return minRadius;
        }

        var mapped = ExponentialMap(Mathf.Clamp01(u));
        return Mathf.Clamp(minRadius * Mathf.Exp(logRange * mapped), minRadius, maxRadius);
    }

    private float ControlUFromRadius(float radiusMm)
    {
        var minRadius = Mathf.Max(0.001f, referenceRadiusMinMm);
        var maxRadius = Mathf.Max(minRadius, referenceRadiusMaxMm);
        var logRange = Mathf.Log(maxRadius / minRadius);

        if (logRange <= 0.000001f)
        {
            return 0.0f;
        }

        var clampedRadius = Mathf.Clamp(radiusMm, minRadius, maxRadius);
        var normalizedLog = Mathf.Clamp01(Mathf.Log(clampedRadius / minRadius) / logRange);
        return InverseExponentialMap(normalizedLog);
    }

    private float ExponentialMap(float u)
    {
        var beta = ExponentialControlBeta;
        if (beta < 0.0001f)
        {
            return Mathf.Clamp01(u);
        }

        var denominator = Mathf.Exp(beta) - 1.0f;
        if (Mathf.Abs(denominator) < 0.000001f)
        {
            return Mathf.Clamp01(u);
        }

        return Mathf.Clamp01((Mathf.Exp(beta * Mathf.Clamp01(u)) - 1.0f) / denominator);
    }

    private float InverseExponentialMap(float normalizedLog)
    {
        var beta = ExponentialControlBeta;
        var x = Mathf.Clamp01(normalizedLog);

        if (beta < 0.0001f)
        {
            return x;
        }

        var expBetaMinusOne = Mathf.Exp(beta) - 1.0f;
        var insideLog = Mathf.Max(0.000001f, 1.0f + x * expBetaMinusOne);
        return Mathf.Clamp01(Mathf.Log(insideLog) / beta);
    }

    private void SetReferenceRadius(float radiusMm)
    {
        _currentReferenceRadiusMm = Mathf.Clamp(radiusMm, referenceRadiusMinMm, referenceRadiusMaxMm);
        controlU = ControlUFromRadius(_currentReferenceRadiusMm);
        _initialReferenceRadiusMm = _currentReferenceRadiusMm;
    }

    private void SetControlU(float u)
    {
        controlU = Mathf.Clamp01(u);
        _currentReferenceRadiusMm = RadiusFromControlU(controlU);
        _initialReferenceRadiusMm = _currentReferenceRadiusMm;
    }

    private void RemoveDuplicateChildren()
    {
        if (_panelRect == null)
        {
            return;
        }

        var keptArc = _arcGraphic;

        if (keptArc == null)
        {
            for (var i = 0; i < _panelRect.childCount; i++)
            {
                var candidate = _panelRect.GetChild(i);
                if (candidate.name != ReferenceArcName)
                {
                    continue;
                }

                keptArc = candidate.GetComponent<Experiment1ReferenceArcGraphic>();
                if (keptArc != null)
                {
                    break;
                }
            }
        }

        for (var i = _panelRect.childCount - 1; i >= 0; i--)
        {
            var child = _panelRect.GetChild(i);
            if (child.name != ReferenceArcName)
            {
                continue;
            }

            var arc = child.GetComponent<Experiment1ReferenceArcGraphic>();
            if (arc == keptArc)
            {
                continue;
            }

            Destroy(child.gameObject);
        }

        _arcGraphic = keptArc;
    }

    private double GetElapsedResponseSec()
    {
        return Mathf.Max(0.0f, Time.realtimeSinceStartup - (float)_responseStartRealtimeSec);
    }

    private void RecordTrajectorySample(double elapsedSec)
    {
        _trajectory.Add(new TrajectorySample
        {
            ElapsedSec = elapsedSec,
            RadiusMm = _currentReferenceRadiusMm
        });
    }
}
