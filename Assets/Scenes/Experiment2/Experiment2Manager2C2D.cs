using TMPro;
using UnityEngine;

public class Experiment2Manager2C2D : MonoBehaviour
{
    [Header("Geometry Defaults")]
    [SerializeField] private float defaultRadiusMm = 5.0f;
    [SerializeField] private float defaultHeightMm = 5.0f;
    [SerializeField] private float defaultDistanceMm = 0.0f;
    [SerializeField] private float fingerRadiusM = 0.0075f;
    [SerializeField] private Vector3 planeYZ = new Vector3(0.0f, 0.21f, 0.0f);
    [SerializeField] private float gapM = -0.008f;

    [Header("UI References")]
    [SerializeField] public TextMeshProUGUI textRadius;
    [SerializeField] public TextMeshProUGUI textDepth;
    [SerializeField] public TextMeshProUGUI textDistance;

    public float Delay { get; private set; }
    public float HalfCurveLength { get; private set; }
    public float HalfExploreLength { get; private set; }
    public float FingerRadius { get; private set; }
    public Vector3 PlaneYZ { get; private set; }
    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }
    public float CurveDistance { get; private set; }
    public int FlagLM { get; private set; }
    public bool FlagConvex { get; private set; } = true;
    public bool FlagVideoConvex { get; private set; } = true;
    public float Gap { get; private set; }
    public Experiment2Condition CurrentCondition { get; private set; }

    private const float MinRadiusMm = 0.001f;

    private void Awake()
    {
        FingerRadius = fingerRadiusM;
        PlaneYZ = planeYZ;
        Gap = gapM;
        ApplyCondition(Experiment2Method.Position, defaultRadiusMm, defaultHeightMm, defaultDistanceMm);
    }

    public void ApplyCondition(Experiment2Condition condition, float distanceMm)
    {
        CurrentCondition = condition;
        ApplyCondition(condition.Method, condition.RadiusMm, condition.HeightMm, distanceMm);
    }

    public void ApplyCondition(Experiment2Method method, float radiusMm, float heightMm, float distanceMm)
    {
        var safeRadiusMm = Mathf.Max(MinRadiusMm, radiusMm);
        var safeHeightMm = Mathf.Clamp(heightMm, 0.0f, safeRadiusMm);
        var safeDistanceMm = Mathf.Max(0.0f, distanceMm);

        CurveRadius = safeRadiusMm * 0.001f;
        CurveHeightDepth = safeHeightMm * 0.001f;
        CurveDistance = safeDistanceMm * 0.001f;
        FlagLM = method == Experiment2Method.Position ? 0 : 1;
        FlagConvex = true;
        FlagVideoConvex = true;

        CalculateRadiusDelay();
        UpdateStatusTexts();
    }

    public void SetDistanceMm(float distanceMm)
    {
        CurveDistance = Mathf.Max(0.0f, distanceMm) * 0.001f;
        CalculateRadiusDelay();
        UpdateStatusTexts();
    }

    private void CalculateRadiusDelay()
    {
        var rootTerm = 2.0f * CurveRadius * CurveHeightDepth - CurveHeightDepth * CurveHeightDepth;
        HalfCurveLength = rootTerm > 0.0f ? Mathf.Sqrt(rootTerm) : 0.0f;
        HalfExploreLength = CurveDistance * 0.5f + HalfCurveLength;

        var denominator = CurveRadius + Mathf.Max(0.000001f, FingerRadius);
        Delay = denominator > 0.0f ? CurveRadius / denominator : 0.0f;
    }

    private void UpdateStatusTexts()
    {
        if (textRadius != null)
        {
            textRadius.text = $"Radius: {CurveRadius * 1000.0f:F1} mm";
        }

        if (textDepth != null)
        {
            textDepth.text = $"Height: {CurveHeightDepth * 1000.0f:F1} mm";
        }

        if (textDistance != null)
        {
            textDistance.text = $"Distance: {CurveDistance * 1000.0f:F1} mm";
        }
    }
}
