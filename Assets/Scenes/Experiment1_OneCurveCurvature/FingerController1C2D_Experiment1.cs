using UnityEngine;

public class FingerController1C2D_Experiment1 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Experiment1Manager1C2D _manager;
    [SerializeField] private AUTDController1C2D_Experiment1 _autdController;

    [Header("Finger Objects")]
    public GameObject FingerVirtual = null;
    public GameObject FingerReal = null;

    [Header("Visual Settings")]
    [SerializeField] private float VisualZ = -0.125f;

    private Vector3 _planeYZ;
    private float _fingerRadius;
    private float _delay;
    private float _halfCurveLength;
    private float _curveRadius;
    private float _curveHeightDepth;
    private bool _flagVideoConvex;
    private float _fingerPosX;
    private bool _overridePreviewThetaMax;
    private float _previewThetaMaxOverrideRad = Mathf.PI / 4.0f;

    private void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Experiment1Manager1C2D>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController1C2D_Experiment1>();
    }

    private void Update()
    {
        if (_manager == null || _autdController == null) return;

        _planeYZ = _manager.PlaneYZ;
        _fingerRadius = _manager.FingerRadius;
        _delay = _manager.Delay;
        _halfCurveLength = _manager.HalfCurveLength;
        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _flagVideoConvex = _manager.FlagVideoConvex;

        _fingerPosX = _autdController.CurrentFingerX;
        ApplyPreviewThetaOverrideIfNeeded();

        if (_flagVideoConvex)
        {
            DisplayConvexFingers();
        }
        else
        {
            DisplayConcaveFingers();
        }
    }

    public void SetPreviewThetaMaxOverride(bool enabled, float thetaMaxRad)
    {
        _overridePreviewThetaMax = enabled;
        _previewThetaMaxOverrideRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
    }

    private void ApplyPreviewThetaOverrideIfNeeded()
    {
        if (!_overridePreviewThetaMax)
        {
            return;
        }

        var theta = Mathf.Clamp(_previewThetaMaxOverrideRad, 0.0001f, Mathf.PI * 0.5f);
        var sinTheta = Mathf.Max(0.000001f, Mathf.Sin(theta));
        var displayHalfFingerTravel = _halfCurveLength + _fingerRadius * sinTheta;
        var tactileHalfFingerTravel = Mathf.Max(0.000001f, _manager.ActualFingerTravelWidth * 0.5f);
        var normalizedFingerX = (_fingerPosX - _manager.Gap) / tactileHalfFingerTravel;

        _curveRadius = _halfCurveLength / sinTheta;
        _curveHeightDepth = _halfCurveLength * Mathf.Tan(theta * 0.5f);
        _delay = _halfCurveLength / Mathf.Max(0.000001f, displayHalfFingerTravel);
        _fingerPosX = normalizedFingerX * displayHalfFingerTravel + _manager.Gap;
    }

    private void DisplayConvexFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        var posCurve = FingerVirtual.transform.position;
        var posReal = FingerReal.transform.position;

        posCurve.x = _fingerPosX;
        posReal.x = _fingerPosX;

        posReal.y = _planeYZ.y + _fingerRadius;
        posReal.z = VisualZ;

        if (Mathf.Abs(_fingerPosX * _delay) <= _halfCurveLength)
        {
            var dist = Mathf.Sqrt(Mathf.Pow(_curveRadius + _fingerRadius, 2) - Mathf.Pow(_fingerPosX, 2));
            posCurve.y = _planeYZ.y - _curveRadius + _curveHeightDepth + dist;
        }
        else
        {
            posCurve.y = _planeYZ.y + _fingerRadius;
        }

        posCurve.z = VisualZ;

        FingerVirtual.transform.position = posCurve;
        FingerReal.transform.position = posReal;
    }

    private void DisplayConcaveFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        var posCurve = FingerVirtual.transform.position;
        var posReal = FingerReal.transform.position;

        posCurve.x = _fingerPosX;
        posReal.x = _fingerPosX;

        posReal.y = _planeYZ.y + _fingerRadius;
        posReal.z = VisualZ;

        if (Mathf.Abs(_fingerPosX * _delay) <= _halfCurveLength)
        {
            if (_curveRadius >= _fingerRadius)
            {
                var term = Mathf.Pow(_curveRadius - _fingerRadius, 2) - Mathf.Pow(_fingerPosX, 2);
                posCurve.y = term > 0
                    ? _planeYZ.y + _curveRadius - _curveHeightDepth - Mathf.Sqrt(term)
                    : _planeYZ.y + _curveRadius - _curveHeightDepth;
            }
            else
            {
                posCurve.y = _planeYZ.y + _curveRadius - _curveHeightDepth + Mathf.Sqrt(Mathf.Pow(_fingerRadius - _curveRadius, 2) - Mathf.Pow(_fingerPosX, 2));
            }
        }
        else
        {
            posCurve.y = _planeYZ.y + _fingerRadius;
        }

        posCurve.z = VisualZ;

        FingerVirtual.transform.position = posCurve;
        FingerReal.transform.position = posReal;
    }
}
