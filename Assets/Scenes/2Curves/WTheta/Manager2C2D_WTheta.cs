using System.Text;
using TMPro;
using UnityEngine;

public class Manager2C2D_WTheta : MonoBehaviour
{
    [Header("Geometry")]
    [SerializeField] private float stimulusWidthM = 0.030f;
    [SerializeField] private float thetaMaxDeg = 45.0f;
    [SerializeField] private float fingerRadiusM = 0.0075f;
    [SerializeField] private Vector3 planeYZ = new Vector3(0.0f, 0.21f, 0.0f);
    [SerializeField] private float gapM = -0.008f;
    [SerializeField] private float curveDistanceM = 0.030f;

    [Header("Input Steps")]
    [SerializeField] private float widthStepMm = 5.0f;
    [SerializeField] private float thetaMaxStepDeg = 5.0f;
    [SerializeField] private float distanceStepMm = 0.5f;

    [Header("Limits")]
    [SerializeField] private float widthMinMm = 10.0f;
    [SerializeField] private float widthMaxMm = 80.0f;
    [SerializeField] private float thetaMaxDegMin = 5.0f;
    [SerializeField] private float thetaMaxDegMax = 90.0f;
    [SerializeField] private float distanceMinMm = 0.0f;
    [SerializeField] private float distanceMaxMm = 80.0f;

    [Header("UI References")]
    // Main left UI column: method, W, theta_max, and Distance.
    [SerializeField] public TextMeshProUGUI textRadius;
    // Derived left UI column: r_c and h only.
    [SerializeField] public TextMeshProUGUI textDepth;
    // Optional legacy slot; cleared so Distance is not duplicated outside the main column.
    [SerializeField] public TextMeshProUGUI textDistance;

    public float Delay { get; private set; } // W/theta alpha coefficient, kept as Delay for compatibility.
    public float HalfStimulusWidth { get; private set; }
    public float FingerRadius { get; private set; }
    public Vector3 PlaneYZ { get; private set; }
    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }
    public int FlagLM { get; private set; }
    public bool FlagConvex { get; private set; } = true;
    public bool FlagVideoConvex { get; private set; } = true;
    public float Gap { get; private set; }

    public float StimulusWidth => stimulusWidthM;
    public float CurveDistance => curveDistanceM;
    public float HalfCurveLength => HalfStimulusWidth; // Legacy compatibility alias.
    public float HalfExploreLength => HalfStimulusWidth; // Legacy compatibility alias.
    public float HalfProjectedWidth => HalfStimulusWidth;
    public float NormalizedAngularExtent => PTheta;
    public float ThetaMaxDeg => thetaMaxDeg;
    public float PTheta { get; private set; }
    public float ThetaMax { get; private set; }
    public float DArc { get; private set; }
    public float DLat { get; private set; }
    public float ActualFingerTravelWidth { get; private set; }
    public string ValidationWarning { get; private set; } = string.Empty;
    public bool IsGeometryValid { get; private set; }
    public string MethodLabel => FlagLM == 1 ? "Strength" : "Position";

    private void Awake()
    {
        ApplySerializedDefaults();
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    private void OnValidate()
    {
        ApplySerializedDefaults();
        CalculateDerivedGeometry();
        UpdateStatusTexts();
    }

    private void Update()
    {
        var changed = false;

        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
        {
            FlagLM = FlagLM == 0 ? 1 : 0;
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            stimulusWidthM -= Mathf.Max(0.0f, widthStepMm) * 0.001f;
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            stimulusWidthM += Mathf.Max(0.0f, widthStepMm) * 0.001f;
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            thetaMaxDeg -= Mathf.Max(0.0f, thetaMaxStepDeg);
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            thetaMaxDeg += Mathf.Max(0.0f, thetaMaxStepDeg);
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.A))
        {
            curveDistanceM -= Mathf.Max(0.0f, distanceStepMm) * 0.001f;
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.D))
        {
            curveDistanceM += Mathf.Max(0.0f, distanceStepMm) * 0.001f;
            changed = true;
        }

        if (changed)
        {
            CalculateDerivedGeometry();
            UpdateStatusTexts();
        }
    }

    private void ApplySerializedDefaults()
    {
        FingerRadius = Mathf.Max(0.000001f, fingerRadiusM);
        PlaneYZ = planeYZ;
        Gap = gapM;
        FlagConvex = true;
        FlagVideoConvex = true;
        FlagLM = FlagLM == 1 ? 1 : 0;
    }

    private void CalculateDerivedGeometry()
    {
        var warnings = new StringBuilder();
        var derivedInvalid = false;
        var minWidth = Mathf.Max(0.000001f, widthMinMm * 0.001f);
        var maxWidth = Mathf.Max(minWidth, widthMaxMm * 0.001f);
        var safeThetaMin = Mathf.Clamp(thetaMaxDegMin, 0.0001f, 90.0f);
        var safeThetaMax = Mathf.Clamp(Mathf.Max(safeThetaMin, thetaMaxDegMax), safeThetaMin, 90.0f);
        var minDistance = Mathf.Max(0.0f, distanceMinMm * 0.001f);
        var maxDistance = Mathf.Max(minDistance, distanceMaxMm * 0.001f);

        if (stimulusWidthM <= 0.0f)
        {
            AppendWarning(warnings, "W was <= 0 and was clamped.");
        }

        var clampedWidth = Mathf.Clamp(stimulusWidthM, minWidth, maxWidth);
        if (!Mathf.Approximately(clampedWidth, stimulusWidthM))
        {
            AppendWarning(warnings, $"W clamped to {clampedWidth * 1000.0f:F0} mm.");
            stimulusWidthM = clampedWidth;
        }

        if (thetaMaxDeg <= 0.0f || thetaMaxDeg > 90.0f)
        {
            AppendWarning(warnings, "theta_max was outside (0, 90] deg and was clamped.");
        }

        var clampedThetaDeg = Mathf.Clamp(thetaMaxDeg, safeThetaMin, safeThetaMax);
        if (!Mathf.Approximately(clampedThetaDeg, thetaMaxDeg))
        {
            AppendWarning(warnings, $"theta_max clamped to {clampedThetaDeg:F0} deg.");
            thetaMaxDeg = clampedThetaDeg;
        }

        var clampedDistance = Mathf.Clamp(curveDistanceM, minDistance, maxDistance);
        if (!Mathf.Approximately(clampedDistance, curveDistanceM))
        {
            AppendWarning(warnings, $"Distance clamped to {clampedDistance * 1000.0f:F1} mm.");
            curveDistanceM = clampedDistance;
        }

        var a = stimulusWidthM * 0.5f;
        ThetaMax = thetaMaxDeg * Mathf.Deg2Rad;
        PTheta = thetaMaxDeg / 90.0f;
        var sinTheta = Mathf.Sin(ThetaMax);

        if (sinTheta <= 0.000001f)
        {
            AppendWarning(warnings, "sin(theta_max) was too small.");
            sinTheta = 0.000001f;
            derivedInvalid = true;
        }

        CurveRadius = a / sinTheta;
        CurveHeightDepth = a * Mathf.Tan(ThetaMax * 0.5f);
        DArc = PTheta * Mathf.PI * FingerRadius;

        var delta = FingerRadius * sinTheta;
        DLat = 2.0f * delta;
        Delay = a / Mathf.Max(0.000001f, a + delta);
        ActualFingerTravelWidth = 2.0f * (a + delta);

        HalfStimulusWidth = a;

        if (!IsFinite(CurveRadius) || CurveRadius <= 0.0f)
        {
            AppendWarning(warnings, "Derived radius was invalid.");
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
            textRadius.text = $"{MethodLabel}\nW: {stimulusWidthM * 1000.0f:F0} mm\ntheta_max: {thetaMaxDeg:F0}\u00B0\nDistance: {curveDistanceM * 1000.0f:F1} mm";
        }

        if (textDepth != null)
        {
            textDepth.text = $"r_c: {CurveRadius * 1000.0f:F1} mm\nh: {CurveHeightDepth * 1000.0f:F1} mm";
        }

        if (textDistance != null)
        {
            textDistance.text = string.Empty;
        }
    }

    private static void AppendWarning(StringBuilder builder, string message)
    {
        if (builder.Length > 0)
        {
            builder.Append(' ');
        }

        builder.Append(message);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
