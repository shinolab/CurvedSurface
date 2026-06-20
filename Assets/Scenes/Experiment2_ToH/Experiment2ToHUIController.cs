using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum Experiment2ToHViewMode
{
    Participant,
    Experimenter
}

public class Experiment2ToHUIController : MonoBehaviour
{
    [Header("View Mode")]
    [SerializeField] private Experiment2ToHViewMode viewMode = Experiment2ToHViewMode.Participant;
    public KeyCode toggleViewModeKey = KeyCode.T;

    [Header("Runtime Canvas")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private bool createRuntimeCanvas = true;
    [SerializeField] private Color participantBackgroundColor = Color.white;
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 0.94f);
    [SerializeField] private Color textColor = Color.black;

    [Header("Debug")]
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private int participantFontSize = 42;
    [SerializeField] private int participantTitleFontSize = 48;
    [SerializeField] private int participantBodyFontSize = 34;
    [SerializeField] private int participantInstructionBodyFontSize = 44;
    [SerializeField] private int participantActionFontSize = 40;
    [SerializeField] private int participantStatusFontSize = 38;
    [SerializeField] private int participantProgressFontSize = 60;
    [SerializeField] private int experimenterStatusFontSize = 20;
    [SerializeField] private int debugFontSize = 13;

    private RectTransform _backgroundPanel;
    private RectTransform _mainPanel;
    private RectTransform _statusPanel;
    private RectTransform _debugPanel;
    private RectTransform _viewModePanel;
    private RectTransform _registrationPanel;
    private Image _backgroundImage;
    private Image _mainImage;
    private Image _statusImage;
    private Image _debugImage;
    private Image _viewModeImage;
    private TextMeshProUGUI _mainText;
    private TextMeshProUGUI _statusText;
    private TextMeshProUGUI _debugText;
    private TextMeshProUGUI _viewModeText;
    private TMP_InputField _participantNumberInput;
    private TMP_InputField _sessionIdInput;
    private TMP_InputField _randomSeedInput;
    private TextMeshProUGUI _registrationErrorText;
    private RectTransform _participantNumberFallbackCaretRect;
    private Image _participantNumberFallbackCaretImage;

    private Experiment2ToHTrialState _lastState = Experiment2ToHTrialState.ParticipantRegistration;
    private Experiment2ToHCondition _lastCondition;
    private string _lastDebugText = string.Empty;
    private string _registrationErrorTextValue = string.Empty;
    private int _completedStageCount;
    private int _totalStageCount = Experiment2ToHStaircaseDefaults.StageCount;
    private bool _useApproxProgress;
    private float _approxProgressPercent;
    private float _completedProgressUnits;
    private float _totalProgressUnits;
    private Experiment2ToHResponse _selectedResponse = Experiment2ToHResponse.None;
    private int _practiceIndex;
    private int _practiceCount;
    private string _practiceInstructionText = string.Empty;
    private string _practiceExpectedResponse = string.Empty;
    private bool _practiceTwoViewActive;
    private string _resumeSummaryText = string.Empty;
    private bool _resumePresentationActive;
    private bool _registrationInputActivated;
    private bool _registrationInputFocused;
    private float _registrationFallbackCaretBlink;
    private Coroutine _registrationFocusCoroutine;

    public Experiment2ToHViewMode ViewMode => viewMode;

    private void Awake()
    {
        EnsureRuntimeCanvas();
        ApplyViewMode();
    }

    private void OnValidate()
    {
        participantFontSize = Mathf.Max(1, participantFontSize);
        participantTitleFontSize = Mathf.Max(1, participantTitleFontSize);
        participantBodyFontSize = Mathf.Max(1, participantBodyFontSize);
        participantInstructionBodyFontSize = Mathf.Max(1, participantInstructionBodyFontSize);
        participantActionFontSize = Mathf.Max(1, participantActionFontSize);
        participantStatusFontSize = Mathf.Max(1, participantStatusFontSize);
        participantProgressFontSize = Mathf.Max(1, participantProgressFontSize);
        experimenterStatusFontSize = Mathf.Max(1, experimenterStatusFontSize);
        debugFontSize = Mathf.Max(1, debugFontSize);

        if (Application.isPlaying)
        {
            ApplyViewMode();
        }
    }

    private void Update()
    {
        UpdateRegistrationFallbackCaret();
    }

    public void SetStateText(Experiment2ToHTrialState state, Experiment2ToHCondition condition)
    {
        EnsureRuntimeCanvas();
        _lastState = state;
        _lastCondition = condition;
        UpdateText();
        ApplyViewMode();
    }

    public void SetTrialPresentation(int completedStageCount, int totalStageCount, Experiment2ToHResponse selectedResponse)
    {
        EnsureRuntimeCanvas();
        _completedStageCount = Mathf.Clamp(completedStageCount, 0, Mathf.Max(1, totalStageCount));
        _totalStageCount = Mathf.Max(1, totalStageCount);
        _useApproxProgress = false;
        _approxProgressPercent = 0.0f;
        _completedProgressUnits = 0.0f;
        _totalProgressUnits = 0.0f;
        _selectedResponse = selectedResponse;
        UpdateText();
    }

    public void SetTrialPresentation(
        int completedStageCount,
        int totalStageCount,
        float approxProgressPercent,
        float completedProgressUnits,
        float totalProgressUnits,
        Experiment2ToHResponse selectedResponse)
    {
        EnsureRuntimeCanvas();
        _completedStageCount = Mathf.Clamp(completedStageCount, 0, Mathf.Max(1, totalStageCount));
        _totalStageCount = Mathf.Max(1, totalStageCount);
        _useApproxProgress = true;
        _approxProgressPercent = Mathf.Clamp01(approxProgressPercent);
        _completedProgressUnits = Mathf.Max(0.0f, completedProgressUnits);
        _totalProgressUnits = Mathf.Max(0.0f, totalProgressUnits);
        _selectedResponse = selectedResponse;
        UpdateText();
    }

    public void SetResumePresentation(string summaryText, bool active)
    {
        EnsureRuntimeCanvas();
        _resumeSummaryText = summaryText ?? string.Empty;
        _resumePresentationActive = active;
        UpdateText();
    }

    public void SetDebugText(string debugText)
    {
        _lastDebugText = debugText ?? string.Empty;
        if (_debugText != null)
        {
            _debugText.text = _lastDebugText;
        }
    }

    public bool HandleViewModeToggleInput()
    {
        if (toggleViewModeKey == KeyCode.None || !Input.GetKeyDown(toggleViewModeKey))
        {
            return false;
        }

        SetViewMode(viewMode == Experiment2ToHViewMode.Participant
            ? Experiment2ToHViewMode.Experimenter
            : Experiment2ToHViewMode.Participant);
        return true;
    }

    public void SetViewMode(Experiment2ToHViewMode nextViewMode)
    {
        viewMode = nextViewMode;
        ApplyViewMode();
    }

    private void EnsureRuntimeCanvas()
    {
        if (!createRuntimeCanvas || canvas != null)
        {
            return;
        }

        var canvasObject = new GameObject("Experiment2ToHCanvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 130;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        _backgroundPanel = CreatePanel("Experiment2ToHBackground", canvas.transform, participantBackgroundColor, out _backgroundImage);
        _mainPanel = CreatePanel("Experiment2ToHMainPanel", canvas.transform, Color.clear, out _mainImage);
        _statusPanel = CreatePanel("Experiment2ToHStatusPanel", canvas.transform, panelBackgroundColor, out _statusImage);
        _debugPanel = CreatePanel("Experiment2ToHDebugPanel", canvas.transform, panelBackgroundColor, out _debugImage);
        _viewModePanel = CreatePanel("Experiment2ToHViewModePanel", canvas.transform, Color.clear, out _viewModeImage);
        _registrationPanel = CreatePanel("Experiment2ToHRegistrationPanel", canvas.transform, panelBackgroundColor, out _);

        _mainText = CreateText("Experiment2ToHMainText", _mainPanel, participantFontSize, TextAlignmentOptions.Center);
        _statusText = CreateText("Experiment2ToHStatusText", _statusPanel, experimenterStatusFontSize, TextAlignmentOptions.Center);
        _debugText = CreateText("Experiment2ToHDebugText", _debugPanel, debugFontSize, TextAlignmentOptions.TopLeft);
        _viewModeText = CreateText("Experiment2ToHViewModeText", _viewModePanel, 20.0f, TextAlignmentOptions.TopLeft);
        CreateRegistrationUi();
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        var eventSystemObject = new GameObject("Experiment2ToHEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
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

        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(24.0f, 18.0f);
        rect.offsetMax = new Vector2(-24.0f, -18.0f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = textColor;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        text.lineSpacing = 4.0f;
        text.paragraphSpacing = 6.0f;
        return text;
    }

    private TextMeshProUGUI CreateAnchoredText(string objectName, RectTransform parent, string textValue, float fontSize, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax)
    {
        var text = CreateText(objectName, parent, fontSize, alignment);
        var rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        text.text = textValue;
        return text;
    }

    private void CreateRegistrationUi()
    {
        if (_registrationPanel == null) return;

        CreateAnchoredText("RegistrationTitle", _registrationPanel, "Participant Registration", 48.0f, TextAlignmentOptions.Center, new Vector2(0.25f, 0.70f), new Vector2(0.75f, 0.82f));
        CreateAnchoredText("ParticipantNumberLabel", _registrationPanel, "Participant ID:", 32.0f, TextAlignmentOptions.Center, new Vector2(0.34f, 0.59f), new Vector2(0.66f, 0.66f));
        _participantNumberInput = CreateInputField("ParticipantNumberInput", _registrationPanel, string.Empty, new Vector2(0.43f, 0.50f), new Vector2(0.57f, 0.59f));
        _participantNumberInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        _participantNumberInput.characterLimit = 3;
        _participantNumberFallbackCaretImage = CreateFallbackCaret(_participantNumberInput.textViewport, out _participantNumberFallbackCaretRect);
        _participantNumberInput.onSelect.AddListener(_ =>
        {
            _registrationInputFocused = true;
            _registrationFallbackCaretBlink = 0.0f;
            UpdateRegistrationFallbackCaret(true);
        });
        _participantNumberInput.onDeselect.AddListener(_ =>
        {
            _registrationInputFocused = false;
            HideRegistrationFallbackCaret();
        });

        CreateAnchoredText("RegistrationInstruction", _registrationPanel, "Press [Space] to continue.", 30.0f, TextAlignmentOptions.Center, new Vector2(0.28f, 0.30f), new Vector2(0.72f, 0.39f));
        _registrationErrorText = CreateAnchoredText("RegistrationError", _registrationPanel, _registrationErrorTextValue, 26.0f, TextAlignmentOptions.Center, new Vector2(0.25f, 0.20f), new Vector2(0.75f, 0.29f));
        _registrationErrorText.color = new Color(0.78f, 0.08f, 0.08f, 1.0f);
    }

    private TMP_InputField CreateInputField(string objectName, RectTransform parent, string placeholderText, Vector2 anchorMin, Vector2 anchorMax)
    {
        var inputObject = new GameObject(objectName);
        inputObject.transform.SetParent(parent, false);

        var rect = inputObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var background = inputObject.AddComponent<Image>();
        background.raycastTarget = true;
        background.color = new Color(0.96f, 0.96f, 0.96f, 1.0f);
        var outline = inputObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.25f, 0.25f, 0.25f, 1.0f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var input = inputObject.AddComponent<TMP_InputField>();
        input.textViewport = CreateInputViewport(inputObject.transform);
        input.textComponent = CreateInputText("Text", input.textViewport, textColor, TextAlignmentOptions.MidlineLeft);
        input.placeholder = CreateInputText("Placeholder", input.textViewport, new Color(0.55f, 0.55f, 0.55f, 1.0f), TextAlignmentOptions.MidlineLeft);
        input.placeholder.GetComponent<TextMeshProUGUI>().text = placeholderText;
        input.text = placeholderText;
        input.characterLimit = 16;
        input.interactable = true;
        input.readOnly = false;
        input.caretColor = textColor;
        input.caretWidth = 2;
        input.caretBlinkRate = 0.85f;
        input.selectionColor = new Color(0.35f, 0.55f, 1.0f, 0.35f);
        input.onSelect.AddListener(_ =>
        {
            input.ActivateInputField();
            input.MoveTextEnd(false);
        });
        return input;
    }

    private static Image CreateFallbackCaret(RectTransform viewport, out RectTransform caretRect)
    {
        var caretObject = new GameObject("VisibleCaret");
        caretObject.transform.SetParent(viewport, false);

        caretRect = caretObject.AddComponent<RectTransform>();
        caretRect.anchorMin = new Vector2(0.0f, 0.0f);
        caretRect.anchorMax = new Vector2(0.0f, 1.0f);
        caretRect.pivot = new Vector2(0.0f, 0.5f);
        caretRect.offsetMin = new Vector2(0.0f, 26.0f);
        caretRect.offsetMax = new Vector2(2.0f, -26.0f);

        var caretImage = caretObject.AddComponent<Image>();
        caretImage.color = new Color(0.45f, 0.45f, 0.45f, 1.0f);
        caretImage.raycastTarget = false;
        caretObject.SetActive(false);
        return caretImage;
    }

    private static RectTransform CreateInputViewport(Transform parent)
    {
        var viewportObject = new GameObject("Text Area");
        viewportObject.transform.SetParent(parent, false);

        var rect = viewportObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(12.0f, 4.0f);
        rect.offsetMax = new Vector2(-12.0f, -4.0f);
        viewportObject.AddComponent<RectMask2D>();
        return rect;
    }

    private TextMeshProUGUI CreateInputText(string objectName, RectTransform parent, Color color, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 30.0f;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.richText = true;
        return text;
    }

    public void SetRegistrationInitialValues(string participantId, string sessionId, int randomSeed)
    {
        EnsureRuntimeCanvas();
        if (_participantNumberInput != null)
        {
            _participantNumberInput.text = string.Empty;
            _registrationInputActivated = false;
            _registrationInputFocused = false;
            HideRegistrationFallbackCaret();
        }
    }

    public bool TryGetRegistrationValues(out string participantId, out string sessionId, out int randomSeed, out string errorMessage)
    {
        EnsureRuntimeCanvas();
        participantId = string.Empty;
        sessionId = "S001";
        randomSeed = 0;
        errorMessage = string.Empty;

        var numberText = _participantNumberInput != null ? _participantNumberInput.text.Trim() : string.Empty;
        if (!int.TryParse(numberText, out var participantNumber) || participantNumber < 1)
        {
            errorMessage = "Please enter a valid participant ID.";
            return false;
        }

        participantId = $"P{participantNumber:000}";
        sessionId = "S001";
        randomSeed = participantNumber;
        return true;
    }

    public void SetRegistrationError(string message)
    {
        _registrationErrorTextValue = message ?? string.Empty;
        if (_registrationErrorText != null)
        {
            _registrationErrorText.text = _registrationErrorTextValue;
        }
    }

    public void SetPracticePresentation(int practiceIndex, int practiceCount, string instructionText, string expectedResponse, bool twoViewActive)
    {
        _practiceIndex = practiceIndex;
        _practiceCount = practiceCount;
        _practiceInstructionText = instructionText ?? string.Empty;
        _practiceExpectedResponse = expectedResponse ?? string.Empty;
        _practiceTwoViewActive = twoViewActive;
        UpdateText();
        ApplyViewMode();
    }

    private static string ExtractParticipantNumber(string participantId)
    {
        if (string.IsNullOrWhiteSpace(participantId)) return string.Empty;
        var trimmed = participantId.Trim();
        if (trimmed.Length > 1 && (trimmed[0] == 'P' || trimmed[0] == 'p'))
        {
            trimmed = trimmed.Substring(1);
        }

        return int.TryParse(trimmed, out var number)
            ? number.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : string.Empty;
    }

    private void ApplyViewMode()
    {
        if (_backgroundPanel == null || _mainPanel == null || _statusPanel == null || _debugPanel == null || _viewModePanel == null || _registrationPanel == null)
        {
            return;
        }

        var registrationActive = _lastState == Experiment2ToHTrialState.ParticipantRegistration;
        var practiceParticipantTwoView = viewMode == Experiment2ToHViewMode.Participant && _practiceTwoViewActive && IsPracticeState(_lastState);
        var practiceParticipantSingleVisual = viewMode == Experiment2ToHViewMode.Participant && IsPracticeSingleVisualState(_lastState);

        SetAnchors(_viewModePanel, new Vector2(0.0f, 0.94f), new Vector2(0.28f, 1.0f));
        _viewModePanel.gameObject.SetActive(viewMode == Experiment2ToHViewMode.Experimenter && !registrationActive);
        SetImageColor(_viewModeImage, Color.clear);

        if (viewMode == Experiment2ToHViewMode.Participant)
        {
            var participantStatusVisible = IsParticipantStatusState(_lastState);
            SetAnchors(_backgroundPanel, Vector2.zero, Vector2.one);
            SetAnchors(_mainPanel, practiceParticipantTwoView
                ? new Vector2(0.52f, 0.12f)
                : ParticipantMainPanelMin(_lastState),
                practiceParticipantTwoView
                    ? new Vector2(0.96f, 0.90f)
                    : ParticipantMainPanelMax(_lastState));
            SetAnchors(_statusPanel,
                participantStatusVisible ? ParticipantStatusPanelMin(_lastState) : Vector2.zero,
                participantStatusVisible ? ParticipantStatusPanelMax(_lastState) : Vector2.zero);
            SetAnchors(_debugPanel, Vector2.zero, Vector2.zero);

            _backgroundPanel.gameObject.SetActive(!registrationActive && !practiceParticipantTwoView && !practiceParticipantSingleVisual);
            _mainPanel.gameObject.SetActive(!registrationActive);
            _statusPanel.gameObject.SetActive(participantStatusVisible);
            _debugPanel.gameObject.SetActive(false);

            SetImageColor(_backgroundImage, participantBackgroundColor);
            SetImageColor(_mainImage, practiceParticipantTwoView ? panelBackgroundColor : Color.clear);
            SetImageColor(_statusImage, Color.clear);
            _mainText.fontSize = ParticipantBaseFontSize(_lastState);
            _mainText.alignment = ParticipantTextAlignment(_lastState, practiceParticipantTwoView);
            _mainText.lineSpacing = practiceParticipantTwoView ? 0.0f : 2.0f;
            _mainText.paragraphSpacing = practiceParticipantTwoView ? 3.0f : 6.0f;
        }
        else
        {
            SetAnchors(_backgroundPanel, Vector2.zero, Vector2.zero);
            SetAnchors(_mainPanel, new Vector2(0.55f, 0.72f), new Vector2(0.98f, 0.93f));
            SetAnchors(_statusPanel, new Vector2(0.55f, 0.94f), new Vector2(0.98f, 0.99f));
            SetAnchors(_debugPanel, new Vector2(0.55f, 0.02f), new Vector2(0.98f, 0.68f));

            _backgroundPanel.gameObject.SetActive(false);
            _mainPanel.gameObject.SetActive(!registrationActive);
            _statusPanel.gameObject.SetActive(!registrationActive);
            _debugPanel.gameObject.SetActive(showDebugOverlay && !registrationActive);

            SetImageColor(_mainImage, panelBackgroundColor);
            SetImageColor(_statusImage, panelBackgroundColor);
            SetImageColor(_debugImage, panelBackgroundColor);
            _mainText.fontSize = experimenterStatusFontSize;
            _mainText.alignment = TextAlignmentOptions.TopLeft;
            _mainText.lineSpacing = 2.0f;
            _mainText.paragraphSpacing = 4.0f;
        }

        SetAnchors(_registrationPanel, Vector2.zero, Vector2.one);
        var registrationImage = _registrationPanel.GetComponent<Image>();
        SetImageColor(registrationImage, participantBackgroundColor);
        _registrationPanel.gameObject.SetActive(registrationActive);
        if (registrationActive)
        {
            FocusRegistrationInput();
        }
        else
        {
            _registrationInputActivated = false;
            _registrationInputFocused = false;
            HideRegistrationFallbackCaret();
        }
        UpdateText();
    }

    private void UpdateText()
    {
        if (_mainText != null)
        {
            var participantText = BuildParticipantText(_lastState);
            _mainText.text = viewMode == Experiment2ToHViewMode.Experimenter
                ? $"Participant preview\n\n{StripRichTextTags(participantText)}"
                : participantText;
        }

        if (_statusText != null)
        {
            var participantStatusVisible = viewMode == Experiment2ToHViewMode.Participant && IsParticipantStatusState(_lastState);
            _statusText.text = participantStatusVisible
                ? BuildParticipantStatusText(_lastState)
                : BuildStatusText(_lastState, _lastCondition);
            _statusText.fontSize = participantStatusVisible
                ? participantProgressFontSize
                : experimenterStatusFontSize;
            _statusText.alignment = TextAlignmentOptions.Center;
        }

        if (_debugText != null)
        {
            _debugText.fontSize = debugFontSize;
            _debugText.text = _lastDebugText;
        }

        if (_viewModeText != null)
        {
            _viewModeText.fontSize = 16.0f;
            _viewModeText.text = viewMode == Experiment2ToHViewMode.Experimenter
                ? "Current View: Experimenter"
                : string.Empty;
        }
    }

    private string BuildParticipantText(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.ParticipantRegistration:
                return string.Empty;
            case Experiment2ToHTrialState.PracticeInstruction:
                return FormatPracticeInstructionScreen(BuildBodyPracticeHeader(), _practiceInstructionText);
            case Experiment2ToHTrialState.PracticeStimulus:
                return FormatStimulusScreen(
                    BuildBodyPracticeHeader(),
                    "Move your finger left and right about 3 strokes.",
                    "If it feels like one bump, press [1].\n"
                    + "If it feels like two bumps, press [2].");
            case Experiment2ToHTrialState.PracticeFinished:
                return FormatInstructionScreen("Practice finished", string.Empty, "Press [S] to continue.");
            case Experiment2ToHTrialState.HeadphoneInstruction:
                return FormatInstructionBodyScreen(
                    "Please put on the headphones.\nAsk the experimenter to adjust the volume.\n\n"
                    + "From now on, the bump and finger visualization will not be shown.",
                    "Press [S] when you are ready.");
            case Experiment2ToHTrialState.MainExperimentInstruction:
                return FormatInstructionBodyScreen(
                    "The exact number of trials is not shown.\n"
                    + "The progress bar shows the approximate progress.\n\n"
                    + "For each trial, move your finger left and right about 3 strokes.\n\n"
                    + "Please do not spend too long deciding.\n"
                    + "If you are unsure, choose the answer that feels closer.",
                    "Press [S] when you are ready.");
            case Experiment2ToHTrialState.ResumeConfirmation:
                return FormatInstructionBodyScreen(
                    "Resume detected\n\n"
                    + "Please wait for the experimenter.",
                    "Press [Space] to resume.");
            case Experiment2ToHTrialState.TrialReady:
                return ActionText("Press [S] to begin.");
            case Experiment2ToHTrialState.Countdown:
                return string.Empty;
            case Experiment2ToHTrialState.MovementGuide:
                return string.Empty;
            case Experiment2ToHTrialState.HapticFocus:
                return BodyText(BuildHapticFocusText());
            case Experiment2ToHTrialState.Response:
                if (HasActivePracticePresentation())
                {
                    return FormatStimulusScreen(
                        string.Empty,
                        string.Empty,
                        "If you felt one convex surface, press [1].\n"
                        + "If you felt two convex surfaces, press [2].",
                        _selectedResponse != Experiment2ToHResponse.None);
                }

                return FormatStimulusScreen(
                    BuildFlowHeader(),
                    string.Empty,
                    "If it feels like one, press [1].\n"
                    + "If it feels like two, press [2].",
                    _selectedResponse != Experiment2ToHResponse.None);
            case Experiment2ToHTrialState.StimulusActive:
                return FormatStimulusScreen(
                    string.Empty,
                    "Move your finger left and right about 3 strokes.",
                    "If it feels like one, press [1].\n"
                    + "If it feels like two, press [2].");
            case Experiment2ToHTrialState.InterTrial:
                return BodyText("Please wait");
            case Experiment2ToHTrialState.BreakInstruction:
                return FormatInstructionScreen(
                    "Short break",
                    "You may relax your hand for a moment.\n"
                    + "You may take off the headphones during the break.\n\n"
                    + "Ask the experimenter if you need a longer break.",
                    "Before resuming, please put the headphones back on.\n"
                    + "Press [Space] when you are ready to continue.");
            case Experiment2ToHTrialState.Aborted:
                return TitleText("Experiment stopped");
            case Experiment2ToHTrialState.Finished:
                return $"{TitleText("Experiment finished.")}\n\n{ActionText("Please call the experimenter.")}";
            default:
                return "Preparing experiment";
        }
    }

    private string BuildPracticeHeader()
    {
        var count = Mathf.Max(1, _practiceCount);
        var index = Mathf.Clamp(_practiceIndex, 1, count);
        return $"Practice {index} / {count}";
    }

    private string BuildFlowHeader()
    {
        return BuildBodyPracticeHeader();
    }

    private string BuildBodyPracticeHeader()
    {
        return HasActivePracticePresentation() && !_practiceTwoViewActive
            ? string.Empty
            : BuildPracticeHeader();
    }

    private bool HasActivePracticePresentation()
    {
        return _practiceIndex > 0 && _practiceCount > 0;
    }

    private string BuildHapticFocusText()
    {
        if (HasActivePracticePresentation())
        {
            switch (_practiceIndex)
            {
                case 2:
                    return "Keep moving. In some trials, the convex surfaces may overlap completely.";
                case 3:
                    return "Keep moving. In some trials, the convex surfaces may overlap slightly.";
            }
        }

        return "Keep moving and decide the number.";
    }

    private string FormatFlowScreen(string title, string body)
    {
        var header = BuildFlowHeader();
        var fullTitle = string.IsNullOrWhiteSpace(header) ? title : $"{header}\n{title}";
        return FormatInstructionScreen(fullTitle, body);
    }

    private string BuildProgressText(Experiment2ToHTrialState state)
    {
        if (_useApproxProgress)
        {
            const int totalSegments = 20;
            var percent = state == Experiment2ToHTrialState.Finished
                ? 1.0f
                : Mathf.Clamp01(_approxProgressPercent);
            var filled = Mathf.Clamp(Mathf.RoundToInt(percent * totalSegments), 0, totalSegments);
            var progressBuilder = new StringBuilder(totalSegments);
            for (var i = 0; i < totalSegments; i++)
            {
                progressBuilder.Append(i < filled ? '#' : '-');
            }

            return $"Progress: [{progressBuilder}] {Mathf.RoundToInt(percent * 100.0f)}%";
        }

        var total = Mathf.Max(1, _totalStageCount);
        var completed = state == Experiment2ToHTrialState.Finished
            ? total
            : Mathf.Clamp(_completedStageCount, 0, total);

        var builder = new StringBuilder(total);
        for (var i = 0; i < total; i++)
        {
            builder.Append(i < completed ? '#' : '-');
        }

        return $"Progress: [{builder}] {completed}/{total}";
    }

    private string BuildParticipantStatusText(Experiment2ToHTrialState state)
    {
        if (HasActivePracticePresentation() && IsPracticeState(state))
        {
            if (state == Experiment2ToHTrialState.Response)
            {
                return $"<b>{BuildPracticeHeader()}</b>\n"
                    + "<size=18>\n</size>"
                    + $"<size={participantBodyFontSize}>Please report the number of convex surfaces you perceived.</size>";
            }

            return $"<b>{BuildPracticeHeader()}</b>";
        }

        switch (state)
        {
            case Experiment2ToHTrialState.HeadphoneInstruction:
                return "Headphone Instruction";
            case Experiment2ToHTrialState.MainExperimentInstruction:
                return "Main Experiment";
            case Experiment2ToHTrialState.ResumeConfirmation:
                return "Resume";
            default:
                return BuildProgressText(state);
        }
    }

    private string FormatSelectedResponse()
    {
        switch (_selectedResponse)
        {
            case Experiment2ToHResponse.One:
                return "One";
            case Experiment2ToHResponse.Two:
                return "Two";
            case Experiment2ToHResponse.None:
            default:
                return "-";
        }
    }

    private string FormatInstructionScreen(string title, string body, string action = null)
    {
        var builder = new StringBuilder(256);
        if (!string.IsNullOrWhiteSpace(title))
        {
            builder.Append(TitleText(title));
        }

        if (!string.IsNullOrWhiteSpace(body))
        {
            if (builder.Length > 0)
            {
                builder.Append("\n\n");
            }

            builder.Append(BodyText(body));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            if (builder.Length > 0)
            {
                builder.Append("\n\n");
            }

            builder.Append(ActionText(action));
        }

        return builder.ToString();
    }

    private string FormatInstructionBodyScreen(string body, string action = null)
    {
        var builder = new StringBuilder(256);
        if (!string.IsNullOrWhiteSpace(body))
        {
            builder.Append(InstructionBodyText(body));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            if (builder.Length > 0)
            {
                builder.Append("\n\n\n");
            }

            builder.Append(InstructionActionText(action));
        }

        return builder.ToString();
    }

    private string FormatPracticeInstructionScreen(string title, string body)
    {
        var normalizedBody = (body ?? string.Empty).Replace("\r\n", "\n").Trim();
        var action = string.Empty;
        var actionOptions = new[]
        {
            "Press [S] to start.",
            "Press [S] to continue.",
            "Press [S] to answer.",
        };

        for (var i = 0; i < actionOptions.Length; i++)
        {
            var actionOption = actionOptions[i];
            if (!normalizedBody.EndsWith(actionOption, System.StringComparison.Ordinal))
            {
                continue;
            }

            action = actionOption;
            normalizedBody = normalizedBody.Substring(0, normalizedBody.Length - actionOption.Length).TrimEnd();
            break;
        }

        return string.IsNullOrEmpty(action)
            ? FormatInstructionScreen(title, normalizedBody)
            : FormatInstructionScreen(title, normalizedBody, action);
    }

    private string FormatStimulusScreen(string title, string movementText, string choiceText, bool showConfirmAction = true)
    {
        var builder = new StringBuilder(256);
        if (!string.IsNullOrWhiteSpace(title))
        {
            builder.Append(TitleText(title));
            builder.Append("\n\n");
        }

        if (!string.IsNullOrWhiteSpace(movementText))
        {
            builder.Append(BodyText(movementText));
            builder.Append("\n\n");
        }

        builder.Append(ChoiceText(choiceText));
        builder.Append("\n\n");
        builder.Append("\n");
        builder.Append(StatusText($"Selected: {FormatSelectedResponse()}"));

        if (showConfirmAction)
        {
            builder.Append("\n\n");
            builder.Append(ActionText("Press [Enter] to confirm."));
        }

        return builder.ToString();
    }

    private string TitleText(string value)
    {
        return $"<size={participantTitleFontSize}><b>{value}</b></size>";
    }

    private string BodyText(string value)
    {
        return $"<size={participantBodyFontSize}>{value}</size>";
    }

    private string InstructionBodyText(string value)
    {
        return $"<size={participantInstructionBodyFontSize}>{value}</size>";
    }

    private string InstructionActionText(string value)
    {
        return $"<size={participantInstructionBodyFontSize}><b>{value}</b></size>";
    }

    private string ActionText(string value)
    {
        return $"<size={participantActionFontSize}><b>{value}</b></size>";
    }

    private string StatusText(string value)
    {
        return $"<size={participantStatusFontSize}><b>{value}</b></size>";
    }

    private string ChoiceText(string value)
    {
        return $"<size={participantStatusFontSize}><b>{value}</b></size>";
    }

    private string ProgressText(string value)
    {
        return $"<size={participantProgressFontSize}>{value}</size>";
    }

    private static string StripRichTextTags(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        var insideTag = false;

        for (var i = 0; i < value.Length; i++)
        {
            var ch = value[i];
            if (ch == '<')
            {
                insideTag = true;
                continue;
            }

            if (ch == '>' && insideTag)
            {
                insideTag = false;
                continue;
            }

            if (!insideTag)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    private string BuildStatusText(Experiment2ToHTrialState state, Experiment2ToHCondition condition)
    {
        if (state == Experiment2ToHTrialState.PracticeInstruction ||
            state == Experiment2ToHTrialState.PracticeStimulus ||
            (_practiceTwoViewActive && IsPracticeState(state)))
        {
            return $"{BuildPracticeHeader()}  |  expected: {(_practiceExpectedResponse.Length > 0 ? _practiceExpectedResponse : "-")}";
        }

        if (state == Experiment2ToHTrialState.PracticeFinished)
        {
            return "Practice finished";
        }

        if (state == Experiment2ToHTrialState.HeadphoneInstruction)
        {
            return "Headphone Instruction";
        }

        if (state == Experiment2ToHTrialState.MainExperimentInstruction)
        {
            return "Main Experiment Instruction";
        }

        if (state == Experiment2ToHTrialState.BreakInstruction)
        {
            return $"Break Instruction{BuildApproxProgressStatusSuffix()}";
        }

        if (state == Experiment2ToHTrialState.ResumeConfirmation)
        {
            return _resumePresentationActive && !string.IsNullOrWhiteSpace(_resumeSummaryText)
                ? _resumeSummaryText
                : $"Resume Confirmation{BuildApproxProgressStatusSuffix()}";
        }

        if (condition == null)
        {
            return state.ToString();
        }

        return $"{state}{BuildApproxProgressStatusSuffix()}  |  {condition.Method}  |  W {condition.StimulusWidthMm:F1} mm  |  theta {condition.ThetaMaxDeg:F1} deg  |  Distance {condition.DistanceMm:F1} mm";
    }

    private string BuildApproxProgressStatusSuffix()
    {
        if (!_useApproxProgress)
        {
            return string.Empty;
        }

        return $"  |  approxProgress {Mathf.RoundToInt(_approxProgressPercent * 100.0f)}%  |  units {_completedProgressUnits:F1}/{_totalProgressUnits:F1}  |  stage {_completedStageCount}/{_totalStageCount}";
    }

    private static bool IsPracticeState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.PracticeInstruction
            || state == Experiment2ToHTrialState.PracticeStimulus
            || state == Experiment2ToHTrialState.Countdown
            || state == Experiment2ToHTrialState.MovementGuide
            || state == Experiment2ToHTrialState.HapticFocus
            || state == Experiment2ToHTrialState.Response;
    }

    private static bool IsMainProgressState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.TrialReady
            || state == Experiment2ToHTrialState.Countdown
            || state == Experiment2ToHTrialState.MovementGuide
            || state == Experiment2ToHTrialState.HapticFocus
            || state == Experiment2ToHTrialState.Response
            || state == Experiment2ToHTrialState.StimulusActive
            || state == Experiment2ToHTrialState.InterTrial;
    }

    private bool IsParticipantStatusState(Experiment2ToHTrialState state)
    {
        return (HasActivePracticePresentation() && IsPracticeState(state))
            || IsMainProgressState(state)
            || state == Experiment2ToHTrialState.HeadphoneInstruction
            || state == Experiment2ToHTrialState.MainExperimentInstruction
            || state == Experiment2ToHTrialState.ResumeConfirmation;
    }

    private bool IsPracticeSingleVisualState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.PracticeInstruction
            && HasActivePracticePresentation()
            && !_practiceTwoViewActive
            && _practiceIndex == 1;
    }

    private Vector2 ParticipantStatusPanelMin(Experiment2ToHTrialState state)
    {
        if (HasActivePracticePresentation() && IsPracticeState(state))
        {
            return state == Experiment2ToHTrialState.Response
                ? new Vector2(0.16f, 0.78f)
                : new Vector2(0.22f, 0.84f);
        }

        return new Vector2(0.22f, 0.84f);
    }

    private Vector2 ParticipantStatusPanelMax(Experiment2ToHTrialState state)
    {
        if (HasActivePracticePresentation() && IsPracticeState(state))
        {
            return state == Experiment2ToHTrialState.Response
                ? new Vector2(0.84f, 0.97f)
                : new Vector2(0.78f, 0.97f);
        }

        return new Vector2(0.78f, 0.97f);
    }

    private static bool IsInstructionState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.PracticeInstruction
            || state == Experiment2ToHTrialState.PracticeStimulus
            || state == Experiment2ToHTrialState.Countdown
            || state == Experiment2ToHTrialState.MovementGuide
            || state == Experiment2ToHTrialState.HapticFocus
            || state == Experiment2ToHTrialState.Response
            || state == Experiment2ToHTrialState.PracticeFinished
            || state == Experiment2ToHTrialState.HeadphoneInstruction
            || state == Experiment2ToHTrialState.MainExperimentInstruction
            || state == Experiment2ToHTrialState.BreakInstruction
            || state == Experiment2ToHTrialState.ResumeConfirmation;
    }

    private Vector2 ParticipantMainPanelMin(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.TrialReady:
            case Experiment2ToHTrialState.StimulusActive:
                return state == Experiment2ToHTrialState.TrialReady
                    ? new Vector2(0.10f, 0.20f)
                    : new Vector2(0.12f, 0.12f);
            case Experiment2ToHTrialState.Countdown:
            case Experiment2ToHTrialState.MovementGuide:
            case Experiment2ToHTrialState.HapticFocus:
                return new Vector2(0.12f, 0.08f);
            case Experiment2ToHTrialState.Response:
                return HasActivePracticePresentation()
                    ? new Vector2(0.12f, 0.06f)
                    : new Vector2(0.12f, 0.08f);
            case Experiment2ToHTrialState.PracticeInstruction:
                return _practiceIndex > 0 && !_practiceTwoViewActive
                    ? new Vector2(0.12f, 0.06f)
                    : new Vector2(0.12f, 0.16f);
            case Experiment2ToHTrialState.HeadphoneInstruction:
            case Experiment2ToHTrialState.MainExperimentInstruction:
            case Experiment2ToHTrialState.BreakInstruction:
            case Experiment2ToHTrialState.ResumeConfirmation:
                return new Vector2(0.13f, 0.32f);
            case Experiment2ToHTrialState.PracticeFinished:
                return new Vector2(0.14f, 0.16f);
            case Experiment2ToHTrialState.Finished:
                return new Vector2(0.16f, 0.24f);
            default:
                return new Vector2(0.12f, 0.16f);
        }
    }

    private Vector2 ParticipantMainPanelMax(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.TrialReady:
            case Experiment2ToHTrialState.StimulusActive:
                return state == Experiment2ToHTrialState.TrialReady
                    ? new Vector2(0.90f, 0.56f)
                    : new Vector2(0.88f, 0.74f);
            case Experiment2ToHTrialState.Countdown:
            case Experiment2ToHTrialState.MovementGuide:
            case Experiment2ToHTrialState.HapticFocus:
                return new Vector2(0.88f, 0.36f);
            case Experiment2ToHTrialState.Response:
                return HasActivePracticePresentation()
                    ? new Vector2(0.88f, 0.42f)
                    : new Vector2(0.88f, 0.36f);
            case Experiment2ToHTrialState.PracticeInstruction:
                return _practiceIndex > 0 && !_practiceTwoViewActive
                    ? new Vector2(0.88f, 0.38f)
                    : new Vector2(0.88f, 0.92f);
            case Experiment2ToHTrialState.HeadphoneInstruction:
            case Experiment2ToHTrialState.MainExperimentInstruction:
            case Experiment2ToHTrialState.BreakInstruction:
            case Experiment2ToHTrialState.ResumeConfirmation:
                return new Vector2(0.87f, 0.74f);
            case Experiment2ToHTrialState.PracticeFinished:
                return new Vector2(0.86f, 0.88f);
            case Experiment2ToHTrialState.Finished:
                return new Vector2(0.84f, 0.78f);
            default:
                return new Vector2(0.88f, 0.92f);
        }
    }

    private float ParticipantBaseFontSize(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.TrialReady:
            case Experiment2ToHTrialState.Finished:
                return participantActionFontSize;
            case Experiment2ToHTrialState.Countdown:
            case Experiment2ToHTrialState.MovementGuide:
            case Experiment2ToHTrialState.HapticFocus:
            case Experiment2ToHTrialState.Response:
                return participantBodyFontSize;
            case Experiment2ToHTrialState.StimulusActive:
                return participantBodyFontSize;
            case Experiment2ToHTrialState.PracticeInstruction:
            case Experiment2ToHTrialState.PracticeStimulus:
            case Experiment2ToHTrialState.PracticeFinished:
                return participantBodyFontSize;
            case Experiment2ToHTrialState.HeadphoneInstruction:
            case Experiment2ToHTrialState.MainExperimentInstruction:
            case Experiment2ToHTrialState.BreakInstruction:
            case Experiment2ToHTrialState.ResumeConfirmation:
                return participantInstructionBodyFontSize;
            default:
                return participantFontSize;
        }
    }

    private TextAlignmentOptions ParticipantTextAlignment(Experiment2ToHTrialState state, bool practiceParticipantTwoView)
    {
        if (practiceParticipantTwoView)
        {
            return TextAlignmentOptions.TopLeft;
        }

        switch (state)
        {
            case Experiment2ToHTrialState.HeadphoneInstruction:
            case Experiment2ToHTrialState.MainExperimentInstruction:
            case Experiment2ToHTrialState.BreakInstruction:
            case Experiment2ToHTrialState.ResumeConfirmation:
                return TextAlignmentOptions.Center;
            case Experiment2ToHTrialState.PracticeFinished:
                return TextAlignmentOptions.Top;
            case Experiment2ToHTrialState.StimulusActive:
                return TextAlignmentOptions.Top;
            case Experiment2ToHTrialState.Countdown:
            case Experiment2ToHTrialState.MovementGuide:
            case Experiment2ToHTrialState.HapticFocus:
                return TextAlignmentOptions.Center;
            case Experiment2ToHTrialState.Response:
                return HasActivePracticePresentation()
                    ? TextAlignmentOptions.Top
                    : TextAlignmentOptions.Center;
            case Experiment2ToHTrialState.TrialReady:
                return TextAlignmentOptions.Center;
            case Experiment2ToHTrialState.Finished:
                return TextAlignmentOptions.Top;
            default:
                return TextAlignmentOptions.Top;
        }
    }

    private void HideRegistrationFallbackCaret()
    {
        if (_participantNumberFallbackCaretImage != null)
        {
            _participantNumberFallbackCaretImage.gameObject.SetActive(false);
        }
    }

    private void UpdateRegistrationFallbackCaret(bool forceVisible = false)
    {
        if (_participantNumberFallbackCaretImage == null || _participantNumberFallbackCaretRect == null || _participantNumberInput == null)
        {
            return;
        }

        var selectedByEventSystem = EventSystem.current != null &&
                                    EventSystem.current.currentSelectedGameObject == _participantNumberInput.gameObject;
        var focused = _lastState == Experiment2ToHTrialState.ParticipantRegistration &&
                      _participantNumberInput.gameObject.activeInHierarchy &&
                      (_registrationInputFocused || _participantNumberInput.isFocused || selectedByEventSystem);

        if (!focused)
        {
            _participantNumberFallbackCaretImage.gameObject.SetActive(false);
            return;
        }

        _registrationFallbackCaretBlink += Time.unscaledDeltaTime;
        var blinkVisible = forceVisible || Mathf.Repeat(_registrationFallbackCaretBlink, 1.0f) < 0.55f;
        _participantNumberFallbackCaretImage.gameObject.SetActive(blinkVisible);
        if (!blinkVisible)
        {
            return;
        }

        var textWidth = 0.0f;
        var currentText = _participantNumberInput.text;
        if (!string.IsNullOrEmpty(currentText) && _participantNumberInput.textComponent != null)
        {
            textWidth = _participantNumberInput.textComponent.GetPreferredValues(currentText).x;
        }

        var viewportWidth = _participantNumberInput.textViewport != null
            ? _participantNumberInput.textViewport.rect.width
            : 0.0f;
        var x = viewportWidth > 0.0f
            ? Mathf.Clamp(textWidth + 1.0f, 0.0f, Mathf.Max(0.0f, viewportWidth - 3.0f))
            : textWidth + 1.0f;

        _participantNumberFallbackCaretRect.offsetMin = new Vector2(x, 26.0f);
        _participantNumberFallbackCaretRect.offsetMax = new Vector2(x + 2.0f, -26.0f);
    }

    private void FocusRegistrationInput()
    {
        if (_registrationInputActivated || _participantNumberInput == null || !_participantNumberInput.gameObject.activeInHierarchy)
        {
            return;
        }

        _registrationInputActivated = true;
        if (_registrationFocusCoroutine != null)
        {
            StopCoroutine(_registrationFocusCoroutine);
        }

        _registrationFocusCoroutine = StartCoroutine(FocusRegistrationInputNextFrame());
    }

    private IEnumerator FocusRegistrationInputNextFrame()
    {
        yield return null;

        if (_participantNumberInput == null || !_participantNumberInput.gameObject.activeInHierarchy)
        {
            yield break;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_participantNumberInput.gameObject);
        }

        _participantNumberInput.ActivateInputField();
        _participantNumberInput.MoveTextEnd(false);
        _registrationInputFocused = true;
        _registrationFallbackCaretBlink = 0.0f;
        UpdateRegistrationFallbackCaret(true);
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
}
