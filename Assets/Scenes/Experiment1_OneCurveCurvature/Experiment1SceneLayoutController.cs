using UnityEngine;

public class Experiment1SceneLayoutController : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private Camera virtualCamera;
    [SerializeField] private Camera realCamera;
    [SerializeField] private bool disableLegacyCanvas = true;
    [SerializeField] private Color backgroundClearColor = Color.white;

    [Header("Experimenter Layout")]
    [SerializeField] private Rect experimenterVirtualRect = new Rect(0.0f, 0.50f, 0.50f, 0.50f);
    [SerializeField] private Rect experimenterRealRect = new Rect(0.0f, 0.00f, 0.50f, 0.50f);
    [SerializeField] private int virtualCullingMask = 1;
    [SerializeField] private int realCullingMask = 35;

    [Header("Participant Layout")]
    [SerializeField] private Color participantBackgroundColor = Color.white;
    [SerializeField] private Rect practiceParticipantVirtualRect = new Rect(0.18f, 0.36f, 0.64f, 0.46f);
    [SerializeField] private float practiceParticipantPreviewThetaMaxRad = 0.7853982f;

    private GameObject _legacyCanvas;
    private Camera _backgroundClearCamera;
    private Experiment1CurveController1C2D[] _curvePreviewControllers;
    private FingerController1C2D_Experiment1[] _fingerPreviewControllers;
    private Experiment1ViewMode _currentViewMode = Experiment1ViewMode.Participant;
    private bool _practiceParticipantLayoutActive;
    private bool _registrationLayoutActive;

    private void Awake()
    {
        FindSceneObjects();
        EnsureBackgroundClearCamera();
    }

    private void Start()
    {
        ApplyViewMode(_currentViewMode);
    }

    public void SetViewMode(Experiment1ViewMode viewMode)
    {
        if (_currentViewMode == viewMode)
        {
            ApplyViewMode(viewMode);
            return;
        }

        _currentViewMode = viewMode;
        ApplyViewMode(viewMode);
    }

    public void SetPracticeParticipantLayoutActive(bool active)
    {
        if (_practiceParticipantLayoutActive == active)
        {
            ApplyViewMode(_currentViewMode);
            return;
        }

        _practiceParticipantLayoutActive = active;
        ApplyViewMode(_currentViewMode);
    }

    public void SetRegistrationLayoutActive(bool active)
    {
        if (_registrationLayoutActive == active)
        {
            ApplyViewMode(_currentViewMode);
            return;
        }

        _registrationLayoutActive = active;
        ApplyViewMode(_currentViewMode);
    }

    private void FindSceneObjects()
    {
        if (virtualCamera == null)
        {
            var cameraObject = GameObject.Find("CameraVirtual");
            if (cameraObject != null)
            {
                virtualCamera = cameraObject.GetComponent<Camera>();
            }
        }

        if (realCamera == null)
        {
            var cameraObject = GameObject.Find("CameraReal");
            if (cameraObject != null)
            {
                realCamera = cameraObject.GetComponent<Camera>();
            }
        }

        if (_legacyCanvas == null)
        {
            _legacyCanvas = GameObject.Find("Canvas");
        }

        if (_curvePreviewControllers == null || _curvePreviewControllers.Length == 0)
        {
            _curvePreviewControllers = FindObjectsOfType<Experiment1CurveController1C2D>();
        }

        if (_fingerPreviewControllers == null || _fingerPreviewControllers.Length == 0)
        {
            _fingerPreviewControllers = FindObjectsOfType<FingerController1C2D_Experiment1>();
        }
    }

    private void ApplyViewMode(Experiment1ViewMode viewMode)
    {
        FindSceneObjects();
        EnsureBackgroundClearCamera();

        if (_legacyCanvas != null && disableLegacyCanvas)
        {
            _legacyCanvas.SetActive(false);
        }

        if (_registrationLayoutActive)
        {
            ApplyRegistrationLayout();
        }
        else if (viewMode == Experiment1ViewMode.Participant && _practiceParticipantLayoutActive)
        {
            ApplyPracticeParticipantLayout();
        }
        else if (viewMode == Experiment1ViewMode.Participant)
        {
            ApplyParticipantLayout();
        }
        else
        {
            ApplyExperimenterLayout();
        }

        ApplyCurvePreviewOverride(!_registrationLayoutActive &&
                                  viewMode == Experiment1ViewMode.Participant &&
                                  _practiceParticipantLayoutActive);
    }

    private void EnsureBackgroundClearCamera()
    {
        if (_backgroundClearCamera == null)
        {
            var cameraObject = new GameObject("Experiment1BackgroundClearCamera");
            cameraObject.transform.SetParent(transform, false);
            _backgroundClearCamera = cameraObject.AddComponent<Camera>();
        }

        _backgroundClearCamera.clearFlags = CameraClearFlags.SolidColor;
        _backgroundClearCamera.backgroundColor = backgroundClearColor;
        _backgroundClearCamera.cullingMask = 0;
        _backgroundClearCamera.rect = new Rect(0.0f, 0.0f, 1.0f, 1.0f);
        _backgroundClearCamera.depth = CalculateBackgroundClearDepth();
        _backgroundClearCamera.enabled = true;
    }

    private float CalculateBackgroundClearDepth()
    {
        var depth = -1000.0f;

        if (virtualCamera != null)
        {
            depth = Mathf.Min(depth, virtualCamera.depth - 100.0f);
        }

        if (realCamera != null)
        {
            depth = Mathf.Min(depth, realCamera.depth - 100.0f);
        }

        return depth;
    }

    private void ApplyRegistrationLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = false;
        }

        if (realCamera != null)
        {
            realCamera.enabled = false;
        }
    }

    private void ApplyExperimenterLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = true;
            virtualCamera.rect = experimenterVirtualRect;
            virtualCamera.cullingMask = virtualCullingMask;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = Color.white;
        }

        if (realCamera != null)
        {
            realCamera.enabled = true;
            realCamera.rect = experimenterRealRect;
            realCamera.cullingMask = realCullingMask;
            realCamera.clearFlags = CameraClearFlags.SolidColor;
            realCamera.backgroundColor = new Color(0.95f, 0.92f, 1.0f, 1.0f);
        }
    }

    private void ApplyParticipantLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = false;
            virtualCamera.rect = new Rect(0.0f, 0.0f, 1.0f, 1.0f);
            virtualCamera.cullingMask = 0;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = participantBackgroundColor;
        }

        if (realCamera != null)
        {
            realCamera.enabled = false;
        }
    }

    private void ApplyPracticeParticipantLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = true;
            virtualCamera.rect = practiceParticipantVirtualRect;
            virtualCamera.cullingMask = virtualCullingMask;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = participantBackgroundColor;
        }

        if (realCamera != null)
        {
            realCamera.enabled = false;
        }
    }

    private void ApplyCurvePreviewOverride(bool enabled)
    {
        if (_curvePreviewControllers != null)
        {
            foreach (var curvePreview in _curvePreviewControllers)
            {
                if (curvePreview != null)
                {
                    curvePreview.SetPreviewThetaMaxOverride(enabled, practiceParticipantPreviewThetaMaxRad);
                }
            }
        }

        if (_fingerPreviewControllers != null)
        {
            foreach (var fingerPreview in _fingerPreviewControllers)
            {
                if (fingerPreview != null)
                {
                    fingerPreview.SetPreviewThetaMaxOverride(enabled, practiceParticipantPreviewThetaMaxRad);
                }
            }
        }
    }
}
