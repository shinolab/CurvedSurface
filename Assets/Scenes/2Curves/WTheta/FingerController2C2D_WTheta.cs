using UnityEngine;

public class FingerController2C2D_WTheta : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager2C2D_WTheta _manager;
    [SerializeField] private AUTDController2C2D_WTheta _autdController;

    [Header("Finger Objects")]
    public GameObject FingerVirtual = null;
    public GameObject FingerReal = null;

    [Header("Visual Settings")]
    [SerializeField] private float VisualZ = -0.125f;
    [SerializeField] private bool alignVirtualRendererCenterToComputedCenter = true;

    private Renderer _fingerVirtualRenderer;
    private Vector3 _planeYZ;
    private float _fingerRadius;
    private float _halfStimulusWidth;
    private float _curveRadius;
    private float _curveHeightDepth;
    private float _fingerPosX;
    private float _curveCenterX;
    private float _localSurfaceX;

    private void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Manager2C2D_WTheta>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController2C2D_WTheta>();

        _fingerVirtualRenderer = FindPreferredRenderer(FingerVirtual);
    }

    private void Update()
    {
        if (_manager == null || _autdController == null) return;

        _planeYZ = _manager.PlaneYZ;
        _fingerRadius = _manager.FingerRadius;
        _halfStimulusWidth = _manager.HalfStimulusWidth;
        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _fingerPosX = _autdController.CurrentFingerX;
        _curveCenterX = _autdController.CurrentCurveCenterX;
        _localSurfaceX = _autdController.CurrentLocalSurfaceX;

        DisplayConvexFingers();
    }

    private void DisplayConvexFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        var active = Mathf.Abs(_localSurfaceX) <= _halfStimulusWidth && _curveRadius > 0.0f;
        var expectedCenter = active
            ? ComputeVirtualFingerCenterOnConvex()
            : ComputeVirtualFingerCenterOnPlane();

        FingerVirtual.transform.position = expectedCenter;
        AlignVirtualFingerRendererToCenter(expectedCenter);
        FingerReal.transform.position = ComputeVirtualFingerCenterOnPlane();
    }

    private Vector3 ComputeVirtualFingerCenterOnConvex()
    {
        var curveCircleCenterX = _curveCenterX;
        var curveCircleCenterY = _planeYZ.y + _curveHeightDepth - _curveRadius;
        var localSurfaceX = Mathf.Clamp(_localSurfaceX, -_halfStimulusWidth, _halfStimulusWidth);
        var surfaceLocalYFromCircleCenter = Mathf.Sqrt(
            Mathf.Max(0.0f, _curveRadius * _curveRadius - localSurfaceX * localSurfaceX));

        var surfaceWorldX = curveCircleCenterX + localSurfaceX;
        var surfaceWorldY = curveCircleCenterY + surfaceLocalYFromCircleCenter;
        var normalX = localSurfaceX / _curveRadius;
        var normalY = surfaceLocalYFromCircleCenter / _curveRadius;
        var centerX = surfaceWorldX + _fingerRadius * normalX;
        var centerY = surfaceWorldY + _fingerRadius * normalY;

        centerX = _fingerPosX;
        return new Vector3(centerX, centerY, VisualZ);
    }

    private Vector3 ComputeVirtualFingerCenterOnPlane()
    {
        return new Vector3(_fingerPosX, _planeYZ.y + _fingerRadius, VisualZ);
    }

    private void AlignVirtualFingerRendererToCenter(Vector3 expectedCenter)
    {
        if (!alignVirtualRendererCenterToComputedCenter || FingerVirtual == null)
        {
            return;
        }

        if (_fingerVirtualRenderer == null)
        {
            _fingerVirtualRenderer = FindPreferredRenderer(FingerVirtual);
        }

        if (_fingerVirtualRenderer == null)
        {
            return;
        }

        var visualCenter = _fingerVirtualRenderer.bounds.center;
        var delta = expectedCenter - visualCenter;
        delta.z = 0.0f;
        FingerVirtual.transform.position += delta;
    }

    private static Renderer FindPreferredRenderer(GameObject root)
    {
        if (root == null)
        {
            return null;
        }

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        Renderer firstRenderer = null;
        Renderer firstActiveRenderer = null;
        Renderer firstCylinderRenderer = null;

        foreach (var rendererComponent in renderers)
        {
            if (rendererComponent == null)
            {
                continue;
            }

            if (firstRenderer == null)
            {
                firstRenderer = rendererComponent;
            }

            if (rendererComponent.gameObject.name.Contains("FingerCylinder"))
            {
                if (firstCylinderRenderer == null)
                {
                    firstCylinderRenderer = rendererComponent;
                }
            }

            if (!rendererComponent.gameObject.activeInHierarchy || !rendererComponent.enabled)
            {
                continue;
            }

            if (rendererComponent.gameObject.name.Contains("FingerCylinder"))
            {
                return rendererComponent;
            }

            if (firstActiveRenderer == null)
            {
                firstActiveRenderer = rendererComponent;
            }
        }

        return firstActiveRenderer ?? firstCylinderRenderer ?? firstRenderer;
    }
}
