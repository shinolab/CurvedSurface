using UnityEngine;

public class Experiment2ToHSceneLayoutController : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private Camera virtualCamera;
    [SerializeField] private Camera realCamera;
    [SerializeField] private bool disableLegacyCanvas = true;
    [SerializeField] private Color backgroundClearColor = Color.white;

    [Header("Experimenter Layout")]
    [SerializeField] private Rect experimenterVirtualRect = new Rect(0.0f, 0.50f, 0.50f, 0.50f);
    [SerializeField] private Rect experimenterRealRect = new Rect(0.0f, 0.00f, 0.50f, 0.50f);
    [SerializeField] private Rect practiceParticipantVirtualRect = new Rect(0.04f, 0.18f, 0.44f, 0.64f);
    [SerializeField] private Rect practiceParticipantSingleVisualRect = new Rect(0.18f, 0.42f, 0.64f, 0.40f);
    [SerializeField] private int virtualCullingMask = 1;
    [SerializeField] private int realCullingMask = 35;

    private GameObject _legacyCanvas;
    private Camera _backgroundClearCamera;
    private Experiment2ToHViewMode _currentViewMode = Experiment2ToHViewMode.Participant;
    private bool _practiceParticipantLayoutActive;
    private bool _practiceParticipantSingleVisualActive;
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

    public void SetViewMode(Experiment2ToHViewMode viewMode)
    {
        _currentViewMode = viewMode;
        ApplyViewMode(viewMode);
    }

    public void SetPracticeParticipantLayoutActive(bool active)
    {
        _practiceParticipantLayoutActive = active;
        ApplyViewMode(_currentViewMode);
    }

    public void SetPracticeParticipantSingleVisualActive(bool active)
    {
        _practiceParticipantSingleVisualActive = active;
        ApplyViewMode(_currentViewMode);
    }

    public void SetRegistrationLayoutActive(bool active)
    {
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
    }

    private void ApplyViewMode(Experiment2ToHViewMode viewMode)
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
        else if (viewMode == Experiment2ToHViewMode.Experimenter)
        {
            ApplyExperimenterLayout();
        }
        else if (_practiceParticipantLayoutActive)
        {
            ApplyPracticeParticipantLayout();
        }
        else if (_practiceParticipantSingleVisualActive)
        {
            ApplyPracticeParticipantSingleVisualLayout();
        }
        else
        {
            ApplyParticipantLayout();
        }
    }

    private void EnsureBackgroundClearCamera()
    {
        if (_backgroundClearCamera == null)
        {
            var cameraObject = new GameObject("Experiment2ToHBackgroundClearCamera");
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

    private void ApplyParticipantLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = true;
            virtualCamera.rect = new Rect(0.0f, 0.0f, 1.0f, 1.0f);
            virtualCamera.cullingMask = 0;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = Color.white;
        }

        if (realCamera != null)
        {
            realCamera.enabled = false;
        }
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

    private void ApplyPracticeParticipantLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = true;
            virtualCamera.rect = practiceParticipantVirtualRect;
            virtualCamera.cullingMask = virtualCullingMask;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = Color.white;
        }

        if (realCamera != null)
        {
            realCamera.enabled = false;
        }
    }

    private void ApplyPracticeParticipantSingleVisualLayout()
    {
        if (virtualCamera != null)
        {
            virtualCamera.enabled = true;
            virtualCamera.rect = practiceParticipantSingleVisualRect;
            virtualCamera.cullingMask = virtualCullingMask;
            virtualCamera.clearFlags = CameraClearFlags.SolidColor;
            virtualCamera.backgroundColor = Color.white;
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
}
