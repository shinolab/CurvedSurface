using UnityEngine;

public class FingerController1C2D_Diagnostic : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private AUTDController1C2D_Diagnostic _autdController;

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

    private void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Manager1C2D>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController1C2D_Diagnostic>();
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

        posCurve.x = _fingerPosX;
        posReal.x = _fingerPosX;
        posReal.y = _planeYZ.y + _fingerRadius;
        posReal.z = VisualZ;

        if (Mathf.Abs(_fingerPosX * _delay) <= _halfCurveLength)
        {
            var term = Mathf.Pow(_curveRadius + _fingerRadius, 2) - Mathf.Pow(_fingerPosX, 2);
            var dist = Mathf.Sqrt(Mathf.Max(0.0f, term));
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
                posCurve.y = term > 0.0f
                    ? _planeYZ.y + _curveRadius - _curveHeightDepth - Mathf.Sqrt(term)
                    : _planeYZ.y + _curveRadius - _curveHeightDepth;
            }
            else
            {
                var term = Mathf.Pow(_fingerRadius - _curveRadius, 2) - Mathf.Pow(_fingerPosX, 2);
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
