using UnityEngine;

public class FingerController1C2D_WTheta : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager1C2D_WTheta _manager;
    [SerializeField] private AUTDController1C2D_WTheta _autdController;

    [Header("Finger Objects")]
    public GameObject FingerVirtual = null;
    public GameObject FingerReal = null;

    [Header("Visual Settings")]
    [SerializeField] private float VisualZ = -0.125f;

    private Vector3 _planeYZ;
    private float _fingerRadius;
    private float _delay;
    private float _halfStimulusWidth;
    private float _curveRadius;
    private float _curveHeightDepth;
    private float _fingerPosX;

    private void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Manager1C2D_WTheta>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController1C2D_WTheta>();
    }

    private void Update()
    {
        if (_manager == null || _autdController == null) return;

        _planeYZ = _manager.PlaneYZ;
        _fingerRadius = _manager.FingerRadius;
        _delay = _manager.Delay;
        _halfStimulusWidth = _manager.HalfStimulusWidth;
        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _fingerPosX = _autdController.CurrentFingerX;

        DisplayConvexFingers();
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

        var surfaceX = _delay * _fingerPosX;
        if (Mathf.Abs(surfaceX) <= _halfStimulusWidth)
        {
            var radius = _curveRadius + _fingerRadius;
            var dist = Mathf.Sqrt(Mathf.Max(0.0f, radius * radius - _fingerPosX * _fingerPosX));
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
}
