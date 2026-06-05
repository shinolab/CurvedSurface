using TMPro;
using UnityEngine;

public class Manager2C2D_NoAwaitCompare : MonoBehaviour
{
    public float Delay { get; private set; }
    public float HalfCurveLength { get; private set; }
    public float HalfExploreLength { get; private set; }
    public float FingerRadius { get; private set; } = 0.0075f;
    public Vector3 PlaneYZ { get; private set; } = new Vector3(0f, 0.21f, 0f);
    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }
    public float CurveDistance { get; private set; }
    public int FlagLM { get; private set; }
    public bool FlagConvex { get; private set; } = true;
    public bool FlagVideoConvex { get; private set; } = true;
    public float Gap { get; private set; } = -0.008f;

    [Header("UI References")]
    [SerializeField] public TextMeshProUGUI textRadius;
    [SerializeField] public TextMeshProUGUI textDepth;
    [SerializeField] public TextMeshProUGUI textDistance;

    private const float RadiusStep = 0.001f;
    private const float HeightDepthStep = 0.001f;
    private const float DistanceStep = 0.0005f;
    private const float MinRadius = 0.0001f;
    private const float MinHeightDepth = 0.0f;
    private const float MinDistance = 0.0f;
    private const float MinConcaveDenominator = 0.0001f;

    private void Start()
    {
        CurveRadius = 0.005f;
        CurveHeightDepth = 0.005f;
        CurveDistance = 0.012f;

        CalcRadiusDelay();
        UpdateAllTexts();
    }

    private void Update()
    {
        HandleModeControls();
        HandleVideoToggle();
        HandleParameterControls();
    }

    private void HandleModeControls()
    {
        if (!(Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))) return;

        switch (FlagLM)
        {
            case 0:
                FlagLM = 1;
                break;
            case 1:
                FlagLM = 2;
                break;
            case 2:
                FlagLM = 3;
                FlagConvex = false;
                VideoConvexReverse();
                break;
            case 3:
                FlagLM = 4;
                break;
            case 4:
                FlagLM = 5;
                break;
            case 5:
                FlagLM = 0;
                FlagConvex = true;
                VideoConvexReverse();
                break;
        }

        CalcRadiusDelay();
        UpdateDepthText();
        Debug.Log($"2Curves mode changed: {GetMethodLabel()}");
    }

    private void HandleVideoToggle()
    {
        if (!(Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))) return;

        VideoConvexReverse();
        Debug.Log($"2Curves visual convex toggled: {FlagVideoConvex}");
    }

    private void HandleParameterControls()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            CurveRadius = Mathf.Max(MinRadius, CurveRadius - RadiusStep);
            CalcRadiusDelay();
            UpdateRadiusText();
            Debug.Log($"2Curves radius: {CurveRadius * 1000.0f:F1} mm");
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            CurveRadius += RadiusStep;
            CalcRadiusDelay();
            UpdateRadiusText();
            Debug.Log($"2Curves radius: {CurveRadius * 1000.0f:F1} mm");
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            CurveHeightDepth = Mathf.Max(MinHeightDepth, CurveHeightDepth - HeightDepthStep);
            CalcRadiusDelay();
            UpdateDepthText();
            Debug.Log($"{GetHeightDepthLabel()}: {CurveHeightDepth * 1000.0f:F1} mm");
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            CurveHeightDepth += HeightDepthStep;
            CalcRadiusDelay();
            UpdateDepthText();
            Debug.Log($"{GetHeightDepthLabel()}: {CurveHeightDepth * 1000.0f:F1} mm");
        }

        if (Input.GetKeyDown(KeyCode.A))
        {
            CurveDistance = Mathf.Max(MinDistance, CurveDistance - DistanceStep);
            CalcRadiusDelay();
            UpdateDistanceText();
            Debug.Log($"2Curves distance: {CurveDistance * 1000.0f:F1} mm");
        }

        if (Input.GetKeyDown(KeyCode.D))
        {
            CurveDistance += DistanceStep;
            CalcRadiusDelay();
            UpdateDistanceText();
            Debug.Log($"2Curves distance: {CurveDistance * 1000.0f:F1} mm");
        }
    }

    private void UpdateAllTexts()
    {
        UpdateRadiusText();
        UpdateDepthText();
        UpdateDistanceText();
    }

    private void UpdateRadiusText()
    {
        if (textRadius != null)
        {
            textRadius.text = $"Radius: {CurveRadius * 1000.0f:F1} mm";
        }
    }

    private void UpdateDepthText()
    {
        if (textDepth != null)
        {
            textDepth.text = $"{GetHeightDepthLabel()}: {CurveHeightDepth * 1000.0f:F1} mm";
        }
    }

    private void UpdateDistanceText()
    {
        if (textDistance != null)
        {
            textDistance.text = $"Distance: {CurveDistance * 1000.0f:F1} mm";
        }
    }

    private string GetHeightDepthLabel()
    {
        return FlagLM <= 2 ? "Height" : "Depth";
    }

    public string GetMethodLabel()
    {
        return FlagLM switch
        {
            0 => "Position (Convex)",
            1 => "Strength (Convex)",
            2 => "Pos + Str (Convex)",
            3 => "Position (Concave)",
            4 => "Strength (Concave)",
            5 => "Pos + Str (Concave)",
            _ => "Unknown"
        };
    }

    private void CalcRadiusDelay()
    {
        var rootTerm = 2.0f * CurveRadius * CurveHeightDepth - CurveHeightDepth * CurveHeightDepth;
        HalfCurveLength = rootTerm > 0.0f ? Mathf.Sqrt(rootTerm) : 0.0f;
        HalfExploreLength = CurveDistance * 0.5f + HalfCurveLength;

        switch (FlagLM)
        {
            case 0:
            case 1:
            case 2:
                Delay = CurveRadius / Mathf.Max(MinRadius, CurveRadius + FingerRadius);
                break;
            case 3:
            case 4:
            case 5:
                var denominator = Mathf.Abs(CurveRadius - FingerRadius);
                if (denominator < MinConcaveDenominator) denominator = MinConcaveDenominator;
                Delay = CurveRadius / denominator;
                break;
        }
    }

    private void VideoConvexReverse()
    {
        FlagVideoConvex = !FlagVideoConvex;
    }
}
