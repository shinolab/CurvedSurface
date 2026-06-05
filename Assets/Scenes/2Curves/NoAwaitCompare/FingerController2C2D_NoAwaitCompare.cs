using UnityEngine;

public class FingerController2C2D_NoAwaitCompare : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager2C2D_NoAwaitCompare _manager;
    [SerializeField] private AUTDController2C2D_NoAwaitCompare _autdController;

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
    private float _curveDistance;
    private bool _flagVideoConvex;
    private float _fingerPosX;
    private float _curveCenterX;
    private float _localFingerX;

    private void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Manager2C2D_NoAwaitCompare>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController2C2D_NoAwaitCompare>();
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
        _curveDistance = _manager.CurveDistance;
        _flagVideoConvex = _manager.FlagVideoConvex;

        _fingerPosX = _autdController.CurrentFingerX;
        _curveCenterX = _autdController.CurrentCurveCenterX;
        _localFingerX = _autdController.CurrentLocalFingerX;

        if (Mathf.Approximately(_curveDistance, 0.0f))
        {
            _curveCenterX = 0.0f;
            _localFingerX = _fingerPosX;
        }

        if (_flagVideoConvex)
        {
            DisplayConvexFingers();
        }
        else
        {
            DisplayConcaveFingers();
        }
    }

    private void DisplayConvexFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        var posCurve = FingerVirtual.transform.position;
        var posReal = FingerReal.transform.position;

        posCurve.x = _curveCenterX + _localFingerX;
        posReal.x = _fingerPosX;
        posReal.y = _planeYZ.y + _fingerRadius;
        posReal.z = VisualZ;

        if (Mathf.Abs(_localFingerX * _delay) <= _halfCurveLength)
        {
            var radius = _curveRadius + _fingerRadius;
            var distTerm = radius * radius - _localFingerX * _localFingerX;
            posCurve.y = _planeYZ.y - _curveRadius + _curveHeightDepth + Mathf.Sqrt(Mathf.Max(0.0f, distTerm));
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

        posCurve.x = _curveCenterX + _localFingerX;
        posReal.x = _fingerPosX;
        posReal.y = _planeYZ.y + _fingerRadius;
        posReal.z = VisualZ;

        if (Mathf.Abs(_localFingerX * _delay) <= _halfCurveLength)
        {
            if (_curveRadius >= _fingerRadius)
            {
                var term = Mathf.Pow(_curveRadius - _fingerRadius, 2) - _localFingerX * _localFingerX;
                posCurve.y = term > 0.0f
                    ? _planeYZ.y + _curveRadius - _curveHeightDepth - Mathf.Sqrt(term)
                    : _planeYZ.y + _curveRadius - _curveHeightDepth;
            }
            else
            {
                var term = Mathf.Pow(_fingerRadius - _curveRadius, 2) - _localFingerX * _localFingerX;
                posCurve.y = _planeYZ.y + _curveRadius - _curveHeightDepth + Mathf.Sqrt(Mathf.Max(0.0f, term));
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
