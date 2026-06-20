using System.Text;
using TMPro;
using UnityEngine;

public class Experiment2ToHManager2C2D : MonoBehaviour
{
    [Header("WTheta Geometry")]
    [SerializeField] private Experiment2ToHMethod method = Experiment2ToHMethod.Position;
    [SerializeField] private float stimulusWidthMm = 10.0f;
    [SerializeField] private Experiment2ToHThetaPreset thetaPreset = Experiment2ToHThetaPreset.PiOver8;
    [SerializeField] private float thetaMaxRad = 0.3926991f;
    [SerializeField] private float curveDistanceMm = 56.0f;
    [SerializeField] private float fingerRadiusM = 0.0075f;
    [SerializeField] private Vector3 planeYZ = new Vector3(0.0f, 0.21f, 0.0f);
    [SerializeField] private float gapM = -0.008f;

    [Header("Manual Controls")]
    [SerializeField] private bool enableManualDebugControls = false;
    [SerializeField] private bool enableKeyboardControls = true;
    [SerializeField] private float distanceStepMm = 1.0f;
    [SerializeField] private KeyCode toggleMethodKey = KeyCode.M;
    [SerializeField] private KeyCode distanceDecreaseKey = KeyCode.A;
    [SerializeField] private KeyCode distanceIncreaseKey = KeyCode.D;

    [Header("Limits")]
    [SerializeField] private float widthMinMm = 10.0f;
    [SerializeField] private float widthMaxMm = 80.0f;
    [SerializeField] private float distanceMinMm = 0.0f;
    [SerializeField] private float distanceMaxMm = 56.0f;

    [Header("UI References")]
    [SerializeField] public TextMeshProUGUI textRadius;
    [SerializeField] public TextMeshProUGUI textDepth;
    [SerializeField] public TextMeshProUGUI textDistance;

    public Experiment2ToHMethod Method => method;
    public float Delay { get; private set; }
    public float StimulusWidth => stimulusWidthMm * 0.001f;
    public float HalfStimulusWidth { get; private set; }
    public float HalfCurveLength => HalfStimulusWidth;
    public float HalfExploreLength => HalfStimulusWidth;
    public float HalfProjectedWidth => HalfStimulusWidth;
    public float FingerRadius { get; private set; }
    public Vector3 PlaneYZ { get; private set; }
    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }
    public float CurveDistance { get; private set; }
    public int FlagLM { get; private set; }
    public bool FlagConvex { get; private set; } = true;
    public bool FlagVideoConvex { get; private set; } = true;
    public float Gap { get; private set; }
    public float ThetaMax { get; private set; }
    public float ThetaMaxDeg => ThetaMax * Mathf.Rad2Deg;
    public Experiment2ToHThetaPreset ThetaPreset => thetaPreset;
    public float StimulusWidthMm => stimulusWidthMm;
    public float CurveDistanceMm => curveDistanceMm;
    public float PTheta { get; private set; }
    public float Kappa { get; private set; }
    public float KappaPerMm => Kappa * 0.001f;
    public float DArc { get; private set; }
    public float DLat { get; private set; }
    public float ActualFingerTravelWidth { get; private set; }
    public string ValidationWarning { get; private set; } = string.Empty;
    public bool IsGeometryValid { get; private set; }
    public string MethodLabel => method == Experiment2ToHMethod.Strength ? "Strength" : "Position";
    public bool ManualDebugControlsEnabled => enableManualDebugControls && enableKeyboardControls;

    private void Awake()
    {
        ApplyThetaPresetIfNeeded();
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    private void OnValidate()
    {
        ApplyThetaPresetIfNeeded();
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    private void Update()
    {
        if (!ManualDebugControlsEnabled) return;

        var changed = false;

        if (toggleMethodKey != KeyCode.None && Input.GetKeyDown(toggleMethodKey))
        {
            ToggleMethod();
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            SetThetaPreset(Experiment2ToHThetaPreset.PiOver8);
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            SetThetaPreset(Experiment2ToHThetaPreset.PiOver4);
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            SetThetaPreset(Experiment2ToHThetaPreset.ThreePiOver8);
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
        {
            SetThetaPreset(Experiment2ToHThetaPreset.PiOver2);
            changed = true;
        }

        if (distanceDecreaseKey != KeyCode.None && Input.GetKeyDown(distanceDecreaseKey))
        {
            AdjustDistanceMm(-GetDistanceStepForInput());
            changed = true;
        }

        if (distanceIncreaseKey != KeyCode.None && Input.GetKeyDown(distanceIncreaseKey))
        {
            AdjustDistanceMm(GetDistanceStepForInput());
            changed = true;
        }

        if (changed)
        {
            CalculateDerivedGeometry();
            UpdateStatusTexts();
        }
    }

    public void ApplyCondition(Experiment2ToHCondition condition)
    {
        if (condition == null) return;

        method = condition.Method;
        stimulusWidthMm = condition.StimulusWidthMm;
        thetaMaxRad = condition.ThetaMaxRad;
        thetaPreset = GetPresetForTheta(thetaMaxRad);
        curveDistanceMm = condition.DistanceMm;
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    public Experiment2ToHCondition CreateCurrentCondition(int conditionId)
    {
        return new Experiment2ToHCondition(conditionId, method, stimulusWidthMm, thetaMaxRad, curveDistanceMm);
    }

    public void SetMethod(Experiment2ToHMethod nextMethod)
    {
        method = nextMethod;
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    public void ToggleMethod()
    {
        method = method == Experiment2ToHMethod.Position
            ? Experiment2ToHMethod.Strength
            : Experiment2ToHMethod.Position;
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    public void SetThetaPreset(Experiment2ToHThetaPreset preset)
    {
        thetaPreset = preset;
        ApplyThetaPresetIfNeeded();
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    public void SetDistanceMm(float nextDistanceMm)
    {
        curveDistanceMm = nextDistanceMm;
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    public void AdjustDistanceMm(float deltaMm)
    {
        curveDistanceMm += deltaMm;
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    private void CalculateDerivedGeometry()
    {
        var warnings = new StringBuilder();
        var derivedInvalid = false;

        var minWidth = Mathf.Max(0.001f, widthMinMm);
        var maxWidth = Mathf.Max(minWidth, widthMaxMm);
        var minDistance = Mathf.Max(0.0f, distanceMinMm);
        var maxDistance = Mathf.Max(minDistance, distanceMaxMm);

        var requestedWidthMm = stimulusWidthMm;
        var clampedWidthMm = Mathf.Clamp(stimulusWidthMm, minWidth, maxWidth);
        if (!Mathf.Approximately(clampedWidthMm, requestedWidthMm))
        {
            AppendWarning(warnings, $"W clamped from {requestedWidthMm:F1} mm to {clampedWidthMm:F1} mm.");
        }

        stimulusWidthMm = clampedWidthMm;

        var requestedDistanceMm = curveDistanceMm;
        var clampedDistanceMm = Mathf.Clamp(curveDistanceMm, minDistance, maxDistance);
        if (!Mathf.Approximately(clampedDistanceMm, requestedDistanceMm))
        {
            AppendWarning(warnings, $"Distance clamped from {requestedDistanceMm:F1} mm to {clampedDistanceMm:F1} mm.");
        }

        thetaMaxRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        curveDistanceMm = clampedDistanceMm;

        FingerRadius = Mathf.Max(0.000001f, fingerRadiusM);
        PlaneYZ = planeYZ;
        Gap = gapM;
        FlagLM = method == Experiment2ToHMethod.Strength ? 1 : 0;
        FlagConvex = true;
        FlagVideoConvex = true;
        CurveDistance = curveDistanceMm * 0.001f;

        HalfStimulusWidth = stimulusWidthMm * 0.0005f;
        ThetaMax = thetaMaxRad;
        PTheta = ThetaMax / (Mathf.PI * 0.5f);

        var sinTheta = Mathf.Sin(ThetaMax);
        if (sinTheta <= 0.000001f)
        {
            AppendWarning(warnings, "sin(theta_max) was too small.");
            sinTheta = 0.000001f;
            derivedInvalid = true;
        }

        CurveRadius = HalfStimulusWidth / sinTheta;
        CurveHeightDepth = HalfStimulusWidth * Mathf.Tan(ThetaMax * 0.5f);
        Kappa = 1.0f / Mathf.Max(0.000001f, CurveRadius);
        DArc = PTheta * Mathf.PI * FingerRadius;

        var delta = FingerRadius * sinTheta;
        DLat = 2.0f * delta;
        Delay = HalfStimulusWidth / Mathf.Max(0.000001f, HalfStimulusWidth + delta);
        ActualFingerTravelWidth = 2.0f * (HalfStimulusWidth + delta);

        if (!IsFinite(CurveRadius) || CurveRadius <= 0.0f)
        {
            AppendWarning(warnings, "Derived radius was invalid.");
            derivedInvalid = true;
        }

        if (!IsFinite(Kappa) || Kappa <= 0.0f)
        {
            AppendWarning(warnings, "Derived curvature was invalid.");
            derivedInvalid = true;
        }

        if (!IsFinite(CurveHeightDepth) || CurveHeightDepth < 0.0f)
        {
            AppendWarning(warnings, "Derived height was invalid.");
            derivedInvalid = true;
        }

        if (!IsFinite(Delay) || Delay <= 0.0f || Delay >= 1.0f)
        {
            AppendWarning(warnings, "alpha was outside (0, 1).");
            derivedInvalid = true;
        }

        ValidationWarning = warnings.ToString();
        IsGeometryValid = !derivedInvalid;
    }

    private void UpdateStatusTexts()
    {
        if (textRadius != null)
        {
            textRadius.text = $"{MethodLabel}\nW: {stimulusWidthMm:F1} mm\ntheta_max: {ThetaMaxDeg:F1} deg\nDistance: {curveDistanceMm:F1} mm";
        }

        if (textDepth != null)
        {
            textDepth.text = $"r_c: {CurveRadius * 1000.0f:F1} mm\nh: {CurveHeightDepth * 1000.0f:F1} mm\nkappa: {KappaPerMm:F4} 1/mm";
        }

        if (textDistance != null)
        {
            textDistance.text = string.Empty;
        }
    }

    private void ApplyThetaPresetIfNeeded()
    {
        if (thetaPreset == Experiment2ToHThetaPreset.Manual) return;
        thetaMaxRad = ThetaPresetToRadians(thetaPreset);
    }

    private float GetDistanceStepForInput()
    {
        var multiplier = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 5.0f : 1.0f;
        return Mathf.Max(0.0f, distanceStepMm) * multiplier;
    }

    public static float ThetaPresetToRadians(Experiment2ToHThetaPreset preset)
    {
        switch (preset)
        {
            case Experiment2ToHThetaPreset.PiOver4:
                return Mathf.PI / 4.0f;
            case Experiment2ToHThetaPreset.ThreePiOver8:
                return 3.0f * Mathf.PI / 8.0f;
            case Experiment2ToHThetaPreset.PiOver2:
                return Mathf.PI / 2.0f;
            case Experiment2ToHThetaPreset.PiOver8:
            default:
                return Mathf.PI / 8.0f;
        }
    }

    private static Experiment2ToHThetaPreset GetPresetForTheta(float thetaRad)
    {
        if (Mathf.Abs(thetaRad - Mathf.PI / 8.0f) < 0.0001f) return Experiment2ToHThetaPreset.PiOver8;
        if (Mathf.Abs(thetaRad - Mathf.PI / 4.0f) < 0.0001f) return Experiment2ToHThetaPreset.PiOver4;
        if (Mathf.Abs(thetaRad - 3.0f * Mathf.PI / 8.0f) < 0.0001f) return Experiment2ToHThetaPreset.ThreePiOver8;
        if (Mathf.Abs(thetaRad - Mathf.PI / 2.0f) < 0.0001f) return Experiment2ToHThetaPreset.PiOver2;
        return Experiment2ToHThetaPreset.Manual;
    }

    private static void AppendWarning(StringBuilder builder, string message)
    {
        if (builder.Length > 0) builder.Append(' ');
        builder.Append(message);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
