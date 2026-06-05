using TMPro;
using UnityEngine;

public class Experiment1Manager1C2D : MonoBehaviour
{
    [Header("WTheta Geometry Defaults")]
    [SerializeField] private float defaultStimulusWidthMm = 30.0f;
    [SerializeField] private float defaultThetaMaxDeg = 45.0f;
    [SerializeField] private float fingerRadiusM = 0.0075f;
    [SerializeField] private Vector3 planeYZ = new Vector3(0.0f, 0.21f, 0.0f);
    [SerializeField] private float gapM = -0.008f;

    [Header("UI References")]
    [SerializeField] public TextMeshProUGUI textRadius;
    [SerializeField] public TextMeshProUGUI textDepth;

    public float Delay { get; private set; }
    public float StimulusWidth { get; private set; }
    public float HalfStimulusWidth { get; private set; }
    public float HalfCurveLength { get; private set; }
    public float HalfExploreLength { get; private set; }
    public float HalfProjectedWidth => HalfStimulusWidth;
    public float FingerRadius { get; private set; }
    public Vector3 PlaneYZ { get; private set; }
    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }
    public float ThetaMax { get; private set; }
    public float ThetaMaxDeg { get; private set; }
    public float DerivedCurvaturePerMm { get; private set; }
    public float ActualFingerTravelWidth { get; private set; }
    public int FlagLM { get; private set; }
    public bool FlagConvex { get; private set; } = true;
    public bool FlagVideoConvex { get; private set; } = true;
    public float Gap { get; private set; }
    public bool IsGeometryValid { get; private set; }
    public string ValidationWarning { get; private set; } = string.Empty;

    public Experiment1Condition CurrentCondition { get; private set; }

    private void Awake()
    {
        FingerRadius = fingerRadiusM;
        PlaneYZ = planeYZ;
        Gap = gapM;
        ApplyCondition(Experiment1Method.Position, defaultStimulusWidthMm, defaultThetaMaxDeg * Mathf.Deg2Rad);
    }

    public void ApplyCondition(Experiment1Condition condition)
    {
        CurrentCondition = condition;
        ApplyCondition(condition.Method, condition.StimulusWidthMm, condition.ThetaMaxRad);
    }

    public void ApplyCondition(Experiment1Method method, float stimulusWidthMm, float thetaMaxRad)
    {
        var safeWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        var safeThetaRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);

        Experiment1WThetaGeometry.Calculate(
            safeWidthMm,
            safeThetaRad,
            out var halfStimulusWidthMm,
            out var derivedRadiusMm,
            out var derivedHeightMm,
            out var derivedCurvaturePerMm);

        StimulusWidth = safeWidthMm * 0.001f;
        HalfStimulusWidth = halfStimulusWidthMm * 0.001f;
        HalfCurveLength = HalfStimulusWidth;
        HalfExploreLength = HalfStimulusWidth;
        CurveRadius = derivedRadiusMm * 0.001f;
        CurveHeightDepth = derivedHeightMm * 0.001f;
        DerivedCurvaturePerMm = derivedCurvaturePerMm;
        ThetaMax = safeThetaRad;
        ThetaMaxDeg = safeThetaRad * Mathf.Rad2Deg;
        FlagLM = method == Experiment1Method.Position ? 0 : 1;
        FlagConvex = true;
        FlagVideoConvex = true;

        CalculateWThetaAlpha();
        UpdateStatusTexts();
    }

    private void CalculateWThetaAlpha()
    {
        ValidationWarning = string.Empty;
        IsGeometryValid = true;

        var sinTheta = Mathf.Sin(ThetaMax);
        var denominator = HalfStimulusWidth + Mathf.Max(0.000001f, FingerRadius) * sinTheta;
        Delay = denominator > 0.0f ? HalfStimulusWidth / denominator : 0.0f;
        ActualFingerTravelWidth = 2.0f * denominator;

        if (HalfStimulusWidth <= 0.0f || CurveRadius <= 0.0f || ThetaMax <= 0.0f)
        {
            IsGeometryValid = false;
            ValidationWarning = "Invalid WTheta geometry.";
        }
    }

    private void UpdateStatusTexts()
    {
        if (textRadius != null)
        {
            textRadius.text = $"W: {StimulusWidth * 1000.0f:F0} mm\ntheta_max: {ThetaMaxDeg:F1} deg";
        }

        if (textDepth != null)
        {
            textDepth.text = $"r_c: {CurveRadius * 1000.0f:F1} mm\nh: {CurveHeightDepth * 1000.0f:F1} mm";
        }
    }
}
