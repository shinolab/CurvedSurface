using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Experiment2ViewMode
{
    Participant,
    Experimenter
}

public class Experiment2UIController : MonoBehaviour
{
    [Header("View Mode")]
    [SerializeField] private Experiment2ViewMode viewMode = Experiment2ViewMode.Participant;
    public KeyCode toggleViewModeKey = KeyCode.Tab;

    [Header("Runtime Canvas")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private bool createRuntimeCanvas = true;
    [SerializeField] private Color participantBackgroundColor = Color.white;
    [SerializeField] private Color experimenterPanelColor = new Color(1.0f, 1.0f, 1.0f, 0.94f);
    [SerializeField] private Color textColor = Color.black;

    [Header("Debug / Log Panel")]
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private int debugFontSize = 15;

    [Header("Text Sizes")]
    [SerializeField] private int participantInstructionFontSize = 34;
    [SerializeField] private int experimenterPreviewFontSize = 18;
    [SerializeField] private int experimenterStatusFontSize = 18;

    private RectTransform _backgroundPanel;
    private RectTransform _participantPreviewPanel;
    private RectTransform _statusPanel;
    private RectTransform _debugPanel;
    private Image _backgroundImage;
    private Image _participantPreviewImage;
    private Image _statusImage;
    private Image _debugImage;
    private TextMeshProUGUI _participantPreviewText;
    private TextMeshProUGUI _statusText;
    private TextMeshProUGUI _debugText;

    private string _lastDebugText = string.Empty;
    private Experiment2TrialState _lastState = Experiment2TrialState.Idle;
    private Experiment2Condition _lastCondition;
    private Experiment2Response _lastPendingResponse;
    private int _lastMethodBlockIndex;
    private int _lastMethodBlockCount;
    private int _lastTrialIndexInBlock;
    private int _lastReversalCount;
    private int _lastMaxReversals;

    private static readonly string[] LegacyTextObjectNames =
    {
        "TextRadius",
        "TextDepth",
        "TextDistance",
        "TextMethod"
    };

    public Experiment2ViewMode ViewMode => viewMode;

    private void Awake()
    {
        EnsureRuntimeCanvas();
        HideLegacyTextObjects();
        ApplyViewMode();
    }

    private void OnValidate()
    {
        debugFontSize = Mathf.Max(1, debugFontSize);
        participantInstructionFontSize = Mathf.Max(1, participantInstructionFontSize);
        experimenterPreviewFontSize = Mathf.Max(1, experimenterPreviewFontSize);
        experimenterStatusFontSize = Mathf.Max(1, experimenterStatusFontSize);

        if (Application.isPlaying)
        {
            ApplyViewMode();
        }
    }

    public void SetStateText(
        Experiment2TrialState state,
        Experiment2Condition condition,
        int methodBlockIndex,
        int methodBlockCount,
        int trialIndexInBlock,
        int reversalCount,
        int maxReversals,
        Experiment2Response pendingResponse)
    {
        EnsureRuntimeCanvas();

        _lastState = state;
        _lastCondition = condition;
        _lastMethodBlockIndex = methodBlockIndex;
        _lastMethodBlockCount = methodBlockCount;
        _lastTrialIndexInBlock = trialIndexInBlock;
        _lastReversalCount = reversalCount;
        _lastMaxReversals = maxReversals;
        _lastPendingResponse = pendingResponse;

        UpdateText();
        ApplyViewMode();
    }

    public void SetDebugOverlayVisible(bool visible)
    {
        showDebugOverlay = visible;
        ApplyViewMode();
    }

    public void SetDebugText(string debugText)
    {
        _lastDebugText = debugText ?? string.Empty;

        if (_debugText != null)
        {
            _debugText.text = _lastDebugText;
        }

        ApplyViewMode();
    }

    public bool HandleViewModeToggleInput()
    {
        if (toggleViewModeKey == KeyCode.None || !Input.GetKeyDown(toggleViewModeKey))
        {
            return false;
        }

        ToggleViewMode();
        return true;
    }

    public void ToggleViewMode()
    {
        SetViewMode(viewMode == Experiment2ViewMode.Experimenter
            ? Experiment2ViewMode.Participant
            : Experiment2ViewMode.Experimenter);
    }

    public void SetViewMode(Experiment2ViewMode nextViewMode)
    {
        viewMode = nextViewMode;
        HideLegacyTextObjects();
        UpdateText();
        ApplyViewMode();
    }

    private void EnsureRuntimeCanvas()
    {
        if (!createRuntimeCanvas || canvas != null)
        {
            return;
        }

        var canvasObject = new GameObject("Experiment2Canvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        _backgroundPanel = CreatePanel("Experiment2ParticipantBackground", canvas.transform, participantBackgroundColor, out _backgroundImage);
        _participantPreviewPanel = CreatePanel("Experiment2ParticipantPreviewPanel", canvas.transform, experimenterPanelColor, out _participantPreviewImage);
        _statusPanel = CreatePanel("Experiment2StatusPanel", canvas.transform, experimenterPanelColor, out _statusImage);
        _debugPanel = CreatePanel("Experiment2DebugPanel", canvas.transform, experimenterPanelColor, out _debugImage);

        _participantPreviewText = CreateText("Experiment2ParticipantPreviewText", _participantPreviewPanel, participantInstructionFontSize, TextAlignmentOptions.Center);
        _statusText = CreateText("Experiment2StatusText", _statusPanel, experimenterStatusFontSize, TextAlignmentOptions.Center);
        _debugText = CreateText("Experiment2DebugText", _debugPanel, debugFontSize, TextAlignmentOptions.TopLeft);
    }

    private RectTransform CreatePanel(string objectName, Transform parent, Color backgroundColor, out Image image)
    {
        var panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        var rectTransform = panelObject.AddComponent<RectTransform>();
        image = panelObject.AddComponent<Image>();
        image.color = backgroundColor;
        image.raycastTarget = false;

        return rectTransform;
    }

    private TextMeshProUGUI CreateText(string objectName, RectTransform parent, float fontSize, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        var rectTransform = textObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(24.0f, 18.0f);
        rectTransform.offsetMax = new Vector2(-24.0f, -18.0f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;

        return text;
    }

    private void ApplyViewMode()
    {
        if (_backgroundPanel == null || _participantPreviewPanel == null || _statusPanel == null || _debugPanel == null)
        {
            return;
        }

        HideLegacyTextObjects();

        if (viewMode == Experiment2ViewMode.Participant)
        {
            SetAnchors(_backgroundPanel, Vector2.zero, Vector2.one);
            SetAnchors(_participantPreviewPanel, new Vector2(0.10f, 0.12f), new Vector2(0.90f, 0.88f));
            SetAnchors(_statusPanel, Vector2.zero, Vector2.zero);
            SetAnchors(_debugPanel, Vector2.zero, Vector2.zero);

            _backgroundPanel.gameObject.SetActive(true);
            _participantPreviewPanel.gameObject.SetActive(_lastState != Experiment2TrialState.Idle);
            _statusPanel.gameObject.SetActive(false);
            _debugPanel.gameObject.SetActive(false);

            SetImageColor(_backgroundImage, participantBackgroundColor);
            SetImageColor(_participantPreviewImage, Color.clear);
            if (_participantPreviewText != null)
            {
                _participantPreviewText.fontSize = participantInstructionFontSize;
                _participantPreviewText.alignment = TextAlignmentOptions.Center;
            }
        }
        else
        {
            SetAnchors(_backgroundPanel, Vector2.zero, Vector2.zero);
            SetAnchors(_statusPanel, new Vector2(0.52f, 0.94f), new Vector2(0.98f, 0.99f));
            SetAnchors(_participantPreviewPanel, new Vector2(0.52f, 0.64f), new Vector2(0.98f, 0.93f));
            SetAnchors(_debugPanel, new Vector2(0.52f, 0.02f), new Vector2(0.98f, 0.60f));

            _backgroundPanel.gameObject.SetActive(false);
            _statusPanel.gameObject.SetActive(true);
            _participantPreviewPanel.gameObject.SetActive(true);
            _debugPanel.gameObject.SetActive(showDebugOverlay);

            SetImageColor(_participantPreviewImage, experimenterPanelColor);
            SetImageColor(_statusImage, experimenterPanelColor);
            SetImageColor(_debugImage, experimenterPanelColor);
            if (_participantPreviewText != null)
            {
                _participantPreviewText.fontSize = experimenterPreviewFontSize;
                _participantPreviewText.alignment = TextAlignmentOptions.Center;
            }
        }

        UpdateText();
    }

    private void UpdateText()
    {
        if (_participantPreviewText != null)
        {
            var participantText = BuildParticipantText(_lastState, _lastMethodBlockIndex, _lastMethodBlockCount, _lastTrialIndexInBlock, _lastPendingResponse);
            _participantPreviewText.text = viewMode == Experiment2ViewMode.Experimenter
                ? $"Participant preview\n\n{participantText}"
                : participantText;
            _participantPreviewText.color = textColor;
        }

        if (_statusText != null)
        {
            _statusText.text = BuildExperimenterStatusText(
                _lastState,
                _lastCondition,
                _lastMethodBlockIndex,
                _lastMethodBlockCount,
                _lastTrialIndexInBlock,
                _lastReversalCount,
                _lastMaxReversals);
            _statusText.fontSize = experimenterStatusFontSize;
            _statusText.color = textColor;
        }

        if (_debugText != null)
        {
            _debugText.fontSize = debugFontSize;
            _debugText.color = textColor;
            _debugText.text = _lastDebugText;
        }
    }

    private void HideLegacyTextObjects()
    {
        foreach (var objectName in LegacyTextObjectNames)
        {
            var obj = GameObject.Find(objectName);
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }

    private static void SetImageColor(Image image, Color color)
    {
        if (image != null)
        {
            image.color = color;
        }
    }

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static string BuildParticipantText(
        Experiment2TrialState state,
        int methodBlockIndex,
        int methodBlockCount,
        int trialIndexInBlock,
        Experiment2Response pendingResponse)
    {
        var safeBlockIndex = Mathf.Max(1, methodBlockIndex);
        var safeBlockCount = Mathf.Max(1, methodBlockCount);
        var trialNumber = Mathf.Max(1, trialIndexInBlock + 1);
        var progress = $"Part {safeBlockIndex} / {safeBlockCount}\nTrial {trialNumber}";

        switch (state)
        {
            case Experiment2TrialState.TrialReady:
                return $"{progress}\n\nPress Space to start";
            case Experiment2TrialState.StimulusActive:
                return string.Join("\n\n",
                    progress,
                    "Stroke your finger left and right up to three times.",
                    "Did you feel one surface or two surfaces?",
                    "[1] One surface\n[2] Two surfaces\n[Enter] Confirm",
                    $"Selected: {FormatParticipantResponse(pendingResponse)}");
            case Experiment2TrialState.ResponseConfirmed:
            case Experiment2TrialState.InterTrial:
                return $"{progress}\n\nResponse recorded";
            case Experiment2TrialState.ConditionComplete:
                return $"{progress}\n\nPart complete";
            case Experiment2TrialState.Finished:
                return "Experiment finished";
            case Experiment2TrialState.Aborted:
                return "Experiment aborted";
            case Experiment2TrialState.Setup:
                return "Preparing experiment";
            case Experiment2TrialState.Idle:
            default:
                return string.Empty;
        }
    }

    private static string BuildExperimenterStatusText(
        Experiment2TrialState state,
        Experiment2Condition condition,
        int methodBlockIndex,
        int methodBlockCount,
        int trialIndexInBlock,
        int reversalCount,
        int maxReversals)
    {
        if (condition == null)
        {
            return state.ToString();
        }

        return $"methodBlock {methodBlockIndex}/{methodBlockCount}  |  Method {condition.Method} ({condition.LegacyMethodLabel})  |  Trial {trialIndexInBlock + 1}  |  Reversals {reversalCount}/{maxReversals}  |  {state}";
    }

    private static string FormatParticipantResponse(Experiment2Response response)
    {
        return response switch
        {
            Experiment2Response.One => "One surface",
            Experiment2Response.Two => "Two surfaces",
            _ => "-"
        };
    }
}
