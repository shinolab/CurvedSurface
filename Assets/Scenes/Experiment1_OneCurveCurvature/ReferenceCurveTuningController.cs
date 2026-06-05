using System;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReferenceCurveTuningController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Experiment1ReferenceCurveController referenceCurve;

    [Header("Keys")]
    [SerializeField] private KeyCode increaseCurvatureKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode decreaseCurvatureKey = KeyCode.DownArrow;
    [SerializeField] private KeyCode resetLowStartKey = KeyCode.R;
    [SerializeField] private KeyCode resetHighStartKey = KeyCode.H;
    [SerializeField] private KeyCode setMinimumRadiusKey = KeyCode.M;
    [SerializeField] private KeyCode setMaximumRadiusKey = KeyCode.P;
    [SerializeField] private KeyCode saveSettingsKey = KeyCode.S;
    [SerializeField] private KeyCode decreaseCalibrationMeasuredMmKey = KeyCode.LeftBracket;
    [SerializeField] private KeyCode increaseCalibrationMeasuredMmKey = KeyCode.RightBracket;
    [SerializeField] private float calibrationMeasuredMmStep = 1.0f;

    [Header("Key Repeat")]
    [SerializeField] private float singlePressStepRatio = 1.02f;
    [SerializeField] private float holdStepRatio = 1.08f;
    [SerializeField] private float singlePressControlStep = 0.005f;
    [SerializeField] private float holdControlStep = 0.025f;
    [SerializeField] private float exponentialControlBeta = 2.5f;
    [SerializeField, Range(0.0f, 1.0f)] private float controlU;
    [SerializeField] private float keyRepeatDelaySec = 0.35f;
    [SerializeField] private float keyRepeatIntervalSec = 0.05f;

    [Header("Runtime UI")]
    [SerializeField] private bool createRuntimeUi = true;
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 0.9f);
    [SerializeField] private Color textColor = new Color(0.05f, 0.05f, 0.05f, 1.0f);
    [SerializeField] private int infoFontSize = 20;
    [SerializeField] private int instructionFontSize = 21;

    [Header("Output")]
    [SerializeField] private string outputDirectoryName = "_outputs/reference-curve-tuning";
    [SerializeField] private float saveFeedbackDurationSec = 5.0f;

    private Canvas _canvas;
    private RectTransform _infoPanel;
    private RectTransform _instructionPanel;
    private TextMeshProUGUI _infoText;
    private TextMeshProUGUI _instructionText;
    private float _nextIncreaseRepeatRealtime;
    private float _nextDecreaseRepeatRealtime;
    private string _lastSavedPath = "Not saved yet";
    private string _statusMessage = "Not saved yet";
    private float _statusMessageUntilRealtime;
    private string _lastActiveControlStep = "none";

    private void Awake()
    {
        EnsureReferences();
        EnsureRuntimeUi();
    }

    private void OnValidate()
    {
        calibrationMeasuredMmStep = Mathf.Max(0.001f, calibrationMeasuredMmStep);
        singlePressStepRatio = Mathf.Max(1.0001f, singlePressStepRatio);
        holdStepRatio = Mathf.Max(1.0001f, holdStepRatio);
        singlePressControlStep = Mathf.Clamp01(singlePressControlStep);
        holdControlStep = Mathf.Clamp01(holdControlStep);
        exponentialControlBeta = Mathf.Max(0.0f, exponentialControlBeta);
        controlU = Mathf.Clamp01(controlU);
        keyRepeatDelaySec = Mathf.Max(0.0f, keyRepeatDelaySec);
        keyRepeatIntervalSec = Mathf.Max(0.01f, keyRepeatIntervalSec);
        saveFeedbackDurationSec = Mathf.Max(0.0f, saveFeedbackDurationSec);
    }

    private void Start()
    {
        referenceCurve.RefreshDisplayScaleFromTargetWidth();
        referenceCurve.SetViewMode(Experiment1ViewMode.Participant);
        referenceCurve.SetVisible(true);
        SetReferenceRadiusAndSyncControlU(referenceCurve.LowStartReferenceRadiusMm);
        referenceCurve.BeginResponse();
        UpdateUiText();
    }

    private void Update()
    {
        EnsureReferences();
        referenceCurve.RefreshDisplayScaleFromTargetWidth();
        controlU = ControlUFromRadius(referenceCurve.CurrentReferenceRadiusVirtualMm);

        HandleAdjustmentKey(increaseCurvatureKey, true, ref _nextIncreaseRepeatRealtime);
        HandleAdjustmentKey(decreaseCurvatureKey, false, ref _nextDecreaseRepeatRealtime);
        HandleShortcutKeys();

        referenceCurve.SetViewMode(Experiment1ViewMode.Participant);
        referenceCurve.SetVisible(true);
        UpdateUiText();
    }

    private void EnsureReferences()
    {
        if (referenceCurve == null)
        {
            referenceCurve = GetComponent<Experiment1ReferenceCurveController>() ?? FindObjectOfType<Experiment1ReferenceCurveController>();
        }
    }

    private void HandleAdjustmentKey(KeyCode keyCode, bool increaseCurvature, ref float nextRepeatRealtime)
    {
        var now = Time.realtimeSinceStartup;

        if (Input.GetKeyDown(keyCode))
        {
            ApplyReferenceAdjustment(increaseCurvature, false);
            nextRepeatRealtime = now + Mathf.Max(0.0f, keyRepeatDelaySec);
            return;
        }

        if (Input.GetKey(keyCode) && now >= nextRepeatRealtime)
        {
            ApplyReferenceAdjustment(increaseCurvature, true);
            nextRepeatRealtime = now + Mathf.Max(0.01f, keyRepeatIntervalSec);
        }

        if (Input.GetKeyUp(keyCode))
        {
            nextRepeatRealtime = 0.0f;
        }
    }

    private void ApplyReferenceAdjustment(bool increaseCurvature, bool isHoldStep)
    {
        if (referenceCurve.AdjustmentMode == Experiment1ReferenceAdjustmentMode.ExponentialControl)
        {
            ApplyExponentialControlAdjustment(increaseCurvature, isHoldStep);
            return;
        }

        ApplyLogRadiusAdjustment(increaseCurvature, isHoldStep);
    }

    private void ApplyExponentialControlAdjustment(bool increaseCurvature, bool isHoldStep)
    {
        var step = isHoldStep ? holdControlStep : singlePressControlStep;
        controlU = Mathf.Clamp01(controlU + (increaseCurvature ? -step : step));
        referenceCurve.SetReferenceRadiusVirtualMm(RadiusFromControlU(controlU));
        _lastActiveControlStep = $"{(isHoldStep ? "hold" : "single")} u step: {Format(step, 4)}";
    }

    private void ApplyLogRadiusAdjustment(bool increaseCurvature, bool isHoldStep)
    {
        var stepRatio = isHoldStep ? holdStepRatio : singlePressStepRatio;
        var ratio = Mathf.Max(1.0001f, stepRatio);
        var currentRadius = referenceCurve.CurrentReferenceRadiusVirtualMm;
        var nextRadius = increaseCurvature
            ? currentRadius / ratio
            : currentRadius * ratio;

        SetReferenceRadiusAndSyncControlU(nextRadius);
        _lastActiveControlStep = $"{(isHoldStep ? "hold" : "single")} ratio: {Format(ratio, 4)}";
    }

    private void SetReferenceRadiusAndSyncControlU(float radiusMm)
    {
        referenceCurve.SetReferenceRadiusVirtualMm(radiusMm);
        controlU = ControlUFromRadius(referenceCurve.CurrentReferenceRadiusVirtualMm);
    }

    private float RadiusFromControlU(float u)
    {
        var minRadius = Mathf.Max(0.001f, referenceCurve.ReferenceRadiusMinMm);
        var maxRadius = Mathf.Max(minRadius, referenceCurve.ReferenceRadiusMaxMm);
        var logRange = Mathf.Log(maxRadius / minRadius);

        if (logRange <= 0.000001f)
        {
            return minRadius;
        }

        var mapped = ExponentialMap(Mathf.Clamp01(u));
        return minRadius * Mathf.Exp(logRange * mapped);
    }

    private float ControlUFromRadius(float radiusMm)
    {
        var minRadius = Mathf.Max(0.001f, referenceCurve.ReferenceRadiusMinMm);
        var maxRadius = Mathf.Max(minRadius, referenceCurve.ReferenceRadiusMaxMm);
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
        var beta = Mathf.Max(0.0f, exponentialControlBeta);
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
        var beta = Mathf.Max(0.0f, exponentialControlBeta);
        var x = Mathf.Clamp01(normalizedLog);

        if (beta < 0.0001f)
        {
            return x;
        }

        var expBetaMinusOne = Mathf.Exp(beta) - 1.0f;
        var insideLog = Mathf.Max(0.000001f, 1.0f + x * expBetaMinusOne);
        return Mathf.Clamp01(Mathf.Log(insideLog) / beta);
    }

    private void ApplyCalibrationMeasuredMmDelta(float deltaMm)
    {
        referenceCurve.SetCalibrationBarMeasuredMm(referenceCurve.CalibrationBarMeasuredMm + deltaMm);
        _statusMessage = $"calibrationBarMeasuredMm: {Format(referenceCurve.CalibrationBarMeasuredMm)} mm";
        _statusMessageUntilRealtime = Time.realtimeSinceStartup + saveFeedbackDurationSec;
    }

    private void HandleShortcutKeys()
    {
        if (Input.GetKeyDown(resetLowStartKey))
        {
            SetReferenceRadiusAndSyncControlU(referenceCurve.LowStartReferenceRadiusMm);
            _lastActiveControlStep = "direct set: LowStart";
        }

        if (Input.GetKeyDown(resetHighStartKey))
        {
            SetReferenceRadiusAndSyncControlU(referenceCurve.HighStartReferenceRadiusMm);
            _lastActiveControlStep = "direct set: HighStart";
        }

        if (Input.GetKeyDown(setMinimumRadiusKey))
        {
            SetReferenceRadiusAndSyncControlU(referenceCurve.ReferenceRadiusMinMm);
            _lastActiveControlStep = "direct set: R_ref_min";
        }

        if (Input.GetKeyDown(setMaximumRadiusKey))
        {
            SetReferenceRadiusAndSyncControlU(referenceCurve.ReferenceRadiusMaxMm);
            _lastActiveControlStep = "direct set: R_ref_max";
        }

        if (Input.GetKeyDown(decreaseCalibrationMeasuredMmKey))
        {
            ApplyCalibrationMeasuredMmDelta(-calibrationMeasuredMmStep);
        }

        if (Input.GetKeyDown(increaseCalibrationMeasuredMmKey))
        {
            ApplyCalibrationMeasuredMmDelta(calibrationMeasuredMmStep);
        }

        if (Input.GetKeyDown(saveSettingsKey))
        {
            SaveCurrentSettings();
        }
    }

    private void EnsureRuntimeUi()
    {
        if (!createRuntimeUi || _canvas != null)
        {
            return;
        }

        var canvasObject = new GameObject("ReferenceCurveTuningCanvas");
        _canvas = canvasObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 120;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        _infoPanel = CreatePanel("ReferenceCurveTuningInfoPanel", canvasObject.transform, new Vector2(0.02f, 0.14f), new Vector2(0.36f, 0.96f));
        _instructionPanel = CreatePanel("ReferenceCurveTuningInstructionPanel", canvasObject.transform, new Vector2(0.38f, 0.82f), new Vector2(0.98f, 0.96f));

        _infoText = CreateText("ReferenceCurveTuningInfoText", _infoPanel, infoFontSize, TextAlignmentOptions.TopLeft);
        _instructionText = CreateText("ReferenceCurveTuningInstructionText", _instructionPanel, instructionFontSize, TextAlignmentOptions.TopLeft);
    }

    private RectTransform CreatePanel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        var rect = panelObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = panelObject.AddComponent<Image>();
        image.color = panelBackgroundColor;
        image.raycastTarget = false;

        return rect;
    }

    private TextMeshProUGUI CreateText(string objectName, RectTransform parent, float fontSize, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(18.0f, 12.0f);
        rect.offsetMax = new Vector2(-18.0f, -12.0f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private void UpdateUiText()
    {
        if (_infoText != null)
        {
            _infoText.fontSize = infoFontSize;
            _infoText.text = BuildInfoText();
        }

        if (_instructionText != null)
        {
            _instructionText.fontSize = instructionFontSize;
            _instructionText.text = BuildInstructionText();
        }
    }

    private string BuildInfoText()
    {
        var builder = new StringBuilder(1024);

        builder.AppendLine("Reference Curve Tuning");
        builder.AppendLine();
        builder.AppendLine($"adjustmentMode: {referenceCurve.AdjustmentMode}");
        builder.AppendLine($"controlU: {Format(controlU, 4)}");
        builder.AppendLine($"exponentialControlBeta: {Format(exponentialControlBeta, 4)}");
        builder.AppendLine($"singlePressControlStep: {Format(singlePressControlStep, 4)}");
        builder.AppendLine($"holdControlStep: {Format(holdControlStep, 4)}");
        builder.AppendLine($"active control step: {_lastActiveControlStep}");
        builder.AppendLine();
        builder.AppendLine($"R_ref virtual mm: {Format(referenceCurve.CurrentReferenceRadiusVirtualMm)}");
        builder.AppendLine($"virtual curvature = 1 / R_ref: {Format(referenceCurve.CurrentReferenceCurvatureVirtual, 6)}");
        builder.AppendLine($"R_display mm: {Format(referenceCurve.CurrentReferenceRadiusDisplayMm)}");
        builder.AppendLine($"matched visual curvature: {Format(referenceCurve.MatchedVisualCurvature, 6)}");
        builder.AppendLine();
        builder.AppendLine($"CALIBRATION measured mm: {Format(referenceCurve.CalibrationBarMeasuredMm)}");
        builder.AppendLine("Edit: ReferenceCurveTuning > Experiment1ReferenceCurveController");
        builder.AppendLine("Keys: [ / ] adjust calibrationBarMeasuredMm by 1 mm");
        builder.AppendLine();
        builder.AppendLine($"arcHalfWidth: {Format(referenceCurve.ArcHalfWidthMm)}");
        builder.AppendLine($"effective arcHalfWidth: {Format(referenceCurve.EffectiveArcHalfWidthMm)}");
        builder.AppendLine($"arcHalfWidth / R_ref: {Format(referenceCurve.ArcHalfWidthOverCurrentRadius, 4)}");
        builder.AppendLine($"effectiveArcHalfWidth / R_ref: {Format(referenceCurve.EffectiveArcHalfWidthOverCurrentRadius, 4)}");
        builder.AppendLine($"isArcHalfWidthClamped: {referenceCurve.IsArcHalfWidthClamped}");
        builder.AppendLine($"arc vertical alignment mode: {referenceCurve.ArcVerticalAlignmentMode}");
        builder.AppendLine($"R_ref_min: {Format(referenceCurve.ReferenceRadiusMinMm)}");
        builder.AppendLine($"R_ref_max: {Format(referenceCurve.ReferenceRadiusMaxMm)}");
        builder.AppendLine($"singlePressStepRatio: {Format(singlePressStepRatio, 4)}");
        builder.AppendLine($"holdStepRatio: {Format(holdStepRatio, 4)}");
        builder.AppendLine($"keyRepeatDelaySec: {Format(keyRepeatDelaySec, 3)}");
        builder.AppendLine($"keyRepeatIntervalSec: {Format(keyRepeatIntervalSec, 3)}");
        builder.AppendLine($"clampArcHalfWidthToRadius: {referenceCurve.ClampArcHalfWidthToRadius}");
        builder.AppendLine();
        builder.AppendLine($"targetDisplayWidthMm: {Format(referenceCurve.TargetDisplayWidthMm)}");
        builder.AppendLine($"autoComputeDisplayScaleFromTargetWidth: {referenceCurve.AutoComputeDisplayScaleFromTargetWidth}");
        builder.AppendLine($"computedDisplayScalePxPerVirtualMm: {Format(referenceCurve.ComputedDisplayScalePxPerVirtualMm, 6)}");
        builder.AppendLine($"actualDisplayWidthMm: {Format(referenceCurve.ActualDisplayWidthMm, 6)}");
        builder.AppendLine($"displayScalePxPerVirtualMm: {Format(referenceCurve.DisplayScalePxPerVirtualMm)}");
        builder.AppendLine($"calibrationBarPx: {Format(referenceCurve.CalibrationBarPx)}");
        builder.AppendLine($"calibrationBarMeasuredMm: {Format(referenceCurve.CalibrationBarMeasuredMm)}");
        builder.AppendLine($"screenMmPerPx: {Format(referenceCurve.ScreenMmPerPx, 6)}");
        builder.AppendLine($"physicalScale: {Format(referenceCurve.PhysicalScale, 6)}");
        builder.AppendLine();
        builder.AppendLine($"last saved path: {_lastSavedPath}");
        if (Time.realtimeSinceStartup <= _statusMessageUntilRealtime)
        {
            builder.AppendLine($"status: {_statusMessage}");
        }

        return builder.ToString();
    }

    private string BuildInstructionText()
    {
        return "ExponentialControl: Up/Down move controlU, then R_ref follows the beta curve\n"
            + "LogRadius: single uses singlePressStepRatio, hold uses holdStepRatio\n"
            + "R: LowStart  |  H: HighStart  |  M: R_ref_min  |  P: R_ref_max  |  [ / ]: calibration mm  |  S: save CSV";
    }

    private void SaveCurrentSettings()
    {
        try
        {
            var directory = Path.Combine(GetProjectRoot(), outputDirectoryName);
            Directory.CreateDirectory(directory);

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var fileName = $"reference_curve_tuning_{timestamp}.csv";
            var filePath = Path.Combine(directory, fileName);
            var relativePath = $"{outputDirectoryName}/{fileName}".Replace('\\', '/');

            var builder = new StringBuilder();
            builder.AppendLine("timestamp,R_ref_min,R_ref_max,arcHalfWidth,LowStartReferenceRadius,HighStartReferenceRadius,adjustmentStepRatio,adjustmentMode,controlU,exponentialControlBeta,singlePressControlStep,holdControlStep,arcVerticalAlignment,singlePressStepRatio,holdStepRatio,keyRepeatDelaySec,keyRepeatIntervalSec,displayScalePxPerVirtualMm,calibrationBarPx,calibrationBarMeasuredMm,screenMmPerPx,physicalScale,current_R_ref_virtual,current_R_display,current_matchedVisualCurvature,arcHalfWidth_over_R_ref,effectiveArcHalfWidth,effectiveArcHalfWidth_over_R_ref,clampArcHalfWidthToRadius,isArcHalfWidthClamped,lastSavedPath,targetDisplayWidthMm,autoComputeDisplayScaleFromTargetWidth,computedDisplayScalePxPerVirtualMm,actualDisplayWidthMm");
            AppendCsvRow(builder, relativePath);

            File.WriteAllText(filePath, builder.ToString(), Encoding.UTF8);
            _lastSavedPath = relativePath;
            _statusMessage = $"Saved: {relativePath}";
            _statusMessageUntilRealtime = Time.realtimeSinceStartup + saveFeedbackDurationSec;
        }
        catch (Exception ex)
        {
            _statusMessage = $"Save failed: {ex.Message}";
            _statusMessageUntilRealtime = Time.realtimeSinceStartup + saveFeedbackDurationSec;
            Debug.LogError(_statusMessage);
        }
    }

    private void AppendCsvRow(StringBuilder builder, string savedPath)
    {
        var timestamp = DateTime.Now.ToString("o", CultureInfo.InvariantCulture);

        AppendCsv(builder, timestamp);
        AppendCsv(builder, referenceCurve.ReferenceRadiusMinMm);
        AppendCsv(builder, referenceCurve.ReferenceRadiusMaxMm);
        AppendCsv(builder, referenceCurve.ArcHalfWidthMm);
        AppendCsv(builder, referenceCurve.LowStartReferenceRadiusMm);
        AppendCsv(builder, referenceCurve.HighStartReferenceRadiusMm);
        AppendCsv(builder, referenceCurve.AdjustmentStepRatio);
        AppendCsv(builder, referenceCurve.AdjustmentMode.ToString());
        AppendCsv(builder, controlU);
        AppendCsv(builder, exponentialControlBeta);
        AppendCsv(builder, singlePressControlStep);
        AppendCsv(builder, holdControlStep);
        AppendCsv(builder, referenceCurve.ArcVerticalAlignmentMode.ToString());
        AppendCsv(builder, singlePressStepRatio);
        AppendCsv(builder, holdStepRatio);
        AppendCsv(builder, keyRepeatDelaySec);
        AppendCsv(builder, keyRepeatIntervalSec);
        AppendCsv(builder, referenceCurve.DisplayScalePxPerVirtualMm);
        AppendCsv(builder, referenceCurve.CalibrationBarPx);
        AppendCsv(builder, referenceCurve.CalibrationBarMeasuredMm);
        AppendCsv(builder, referenceCurve.ScreenMmPerPx);
        AppendCsv(builder, referenceCurve.PhysicalScale);
        AppendCsv(builder, referenceCurve.CurrentReferenceRadiusVirtualMm);
        AppendCsv(builder, referenceCurve.CurrentReferenceRadiusDisplayMm);
        AppendCsv(builder, referenceCurve.MatchedVisualCurvature);
        AppendCsv(builder, referenceCurve.ArcHalfWidthOverCurrentRadius);
        AppendCsv(builder, referenceCurve.EffectiveArcHalfWidthMm);
        AppendCsv(builder, referenceCurve.EffectiveArcHalfWidthOverCurrentRadius);
        AppendCsv(builder, referenceCurve.ClampArcHalfWidthToRadius.ToString());
        AppendCsv(builder, referenceCurve.IsArcHalfWidthClamped.ToString());
        AppendCsv(builder, savedPath);
        AppendCsv(builder, referenceCurve.TargetDisplayWidthMm);
        AppendCsv(builder, referenceCurve.AutoComputeDisplayScaleFromTargetWidth.ToString());
        AppendCsv(builder, referenceCurve.ComputedDisplayScalePxPerVirtualMm);
        AppendCsv(builder, referenceCurve.ActualDisplayWidthMm, true);
    }

    private static string GetProjectRoot()
    {
        var dataPath = Application.dataPath;
        var assetsDirectory = Directory.GetParent(dataPath);
        return assetsDirectory != null ? assetsDirectory.FullName : dataPath;
    }

    private static void AppendCsv(StringBuilder builder, float value, bool endLine = false)
    {
        AppendCsv(builder, value.ToString("G9", CultureInfo.InvariantCulture), endLine);
    }

    private static void AppendCsv(StringBuilder builder, string value, bool endLine = false)
    {
        if (builder.Length > 0 && builder[builder.Length - 1] != '\n')
        {
            builder.Append(',');
        }

        var safeValue = value ?? string.Empty;
        if (safeValue.Contains(",") || safeValue.Contains("\"") || safeValue.Contains("\n"))
        {
            builder.Append('"');
            builder.Append(safeValue.Replace("\"", "\"\""));
            builder.Append('"');
        }
        else
        {
            builder.Append(safeValue);
        }

        if (endLine)
        {
            builder.AppendLine();
        }
    }

    private static string Format(float value, int digits = 3)
    {
        return value.ToString("F" + digits, CultureInfo.InvariantCulture);
    }
}
