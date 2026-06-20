using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class Experiment1StaircaseUIController : MonoBehaviour
{
    [Header("View Mode")]
    [SerializeField] private Experiment1ViewMode viewMode = Experiment1ViewMode.Participant;
    [SerializeField] private KeyCode toggleViewModeKey = KeyCode.T;

    [Header("Runtime Canvas")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private bool createRuntimeCanvas = true;
    [SerializeField] private Color panelBackgroundColor = Color.white;
    [SerializeField] private Color textColor = new Color(0.05f, 0.05f, 0.05f, 1.0f);

    [Header("Text")]
    [SerializeField] private int participantStatusFontSize = 46;
    [SerializeField] private int participantInstructionFontSize = 42;
    [SerializeField] private int experimenterStatusFontSize = 20;
    [SerializeField] private int experimenterInstructionFontSize = 26;
    [SerializeField] private int debugFontSize = 13;
    [SerializeField] private bool showDebugOverlay = true;

    private RectTransform _statusPanel;
    private RectTransform _instructionPanel;
    private RectTransform _debugPanel;
    private RectTransform _registrationPanel;
    private RectTransform _viewModeLabelPanel;
    private TextMeshProUGUI _statusText;
    private TextMeshProUGUI _instructionText;
    private TextMeshProUGUI _debugText;
    private TextMeshProUGUI _registrationErrorText;
    private TextMeshProUGUI _viewModeLabelText;
    private TMP_InputField _participantNumberInput;

    private Experiment1StaircaseTrialState _lastState = Experiment1StaircaseTrialState.TrialReady;
    private Experiment1StaircaseTrack _lastTrack;
    private int _lastGlobalTrialIndex;
    private int _lastCurrentStage;
    private int _lastStageOrderIndex;
    private int _lastFinishedTrackCount;
    private int _lastTotalTrackCount;
    private Experiment1StaircaseResponse _lastSelectedResponse = Experiment1StaircaseResponse.None;
    private string _lastSelectedResponseCode = string.Empty;
    private int _lastPracticeIndex;
    private string _lastPracticeInstructionText = string.Empty;
    private string _lastResumeSummaryText = string.Empty;
    private float _lastCompletedProgressUnits;
    private float _lastTotalProgressUnits = 180.0f;
    private float _lastProgressPercent;
    private string _lastStatusMessage = string.Empty;
    private string _lastDebugText = string.Empty;
    private string _registrationErrorTextValue = string.Empty;

    public Experiment1ViewMode ViewMode => viewMode;

    private void Awake()
    {
        EnsureRuntimeCanvas();
        ApplyViewMode();
    }

    private void OnValidate()
    {
        participantStatusFontSize = Mathf.Max(1, participantStatusFontSize);
        participantInstructionFontSize = Mathf.Max(1, participantInstructionFontSize);
        experimenterStatusFontSize = Mathf.Max(1, experimenterStatusFontSize);
        experimenterInstructionFontSize = Mathf.Max(1, experimenterInstructionFontSize);
        debugFontSize = Mathf.Max(1, debugFontSize);
    }

    public bool HandleViewModeToggleInput()
    {
        if (toggleViewModeKey == KeyCode.None || !Input.GetKeyDown(toggleViewModeKey))
        {
            return false;
        }

        viewMode = viewMode == Experiment1ViewMode.Experimenter
            ? Experiment1ViewMode.Participant
            : Experiment1ViewMode.Experimenter;
        ApplyViewMode();
        return true;
    }

    public void SetRegistrationInitialValue(int participantNumber)
    {
        EnsureRuntimeCanvas();
        if (_participantNumberInput != null)
        {
            _participantNumberInput.text = Mathf.Clamp(participantNumber, 1, 20).ToString();
            _participantNumberInput.ActivateInputField();
            _participantNumberInput.Select();
        }
    }

    public bool TryGetRegistrationParticipantNumber(out int participantNumber, out string errorMessage)
    {
        EnsureRuntimeCanvas();
        participantNumber = 1;
        errorMessage = string.Empty;

        var text = _participantNumberInput != null ? _participantNumberInput.text.Trim() : string.Empty;
        if (!int.TryParse(text, out participantNumber) || participantNumber < 1 || participantNumber > 20)
        {
            errorMessage = "Please enter a participant number from 1 to 20.";
            return false;
        }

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

    public void SetDebugOverlayVisible(bool visible)
    {
        showDebugOverlay = visible;
        ApplyViewMode();
    }

    public void SetTrialPresentation(
        Experiment1StaircaseTrialState state,
        Experiment1StaircaseTrack track,
        int globalTrialIndex,
        int currentStage,
        int stageOrderIndex,
        int finishedTrackCount,
        int totalTrackCount,
        Experiment1StaircaseResponse selectedResponse,
        string selectedResponseCode,
        int practiceIndex,
        string practiceInstructionText,
        float completedProgressUnits,
        float totalProgressUnits,
        float progressPercent,
        string resumeSummaryText,
        string statusMessage)
    {
        EnsureRuntimeCanvas();

        _lastState = state;
        _lastTrack = track;
        _lastGlobalTrialIndex = globalTrialIndex;
        _lastCurrentStage = currentStage;
        _lastStageOrderIndex = stageOrderIndex;
        _lastFinishedTrackCount = finishedTrackCount;
        _lastTotalTrackCount = totalTrackCount;
        _lastSelectedResponse = selectedResponse;
        _lastSelectedResponseCode = selectedResponseCode ?? string.Empty;
        _lastPracticeIndex = practiceIndex;
        _lastPracticeInstructionText = practiceInstructionText ?? string.Empty;
        _lastResumeSummaryText = resumeSummaryText ?? string.Empty;
        _lastCompletedProgressUnits = completedProgressUnits;
        _lastTotalProgressUnits = Mathf.Max(1.0f, totalProgressUnits);
        _lastProgressPercent = Mathf.Clamp01(progressPercent);
        _lastStatusMessage = statusMessage ?? string.Empty;

        if (_statusText != null)
        {
            _statusText.text = BuildStatusText();
        }

        if (_instructionText != null)
        {
            _instructionText.text = BuildInstructionText();
        }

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

    private void EnsureRuntimeCanvas()
    {
        if (!createRuntimeCanvas || canvas != null)
        {
            return;
        }

        EnsureEventSystem();
        var canvasObject = new GameObject("Experiment1StaircaseCanvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        _statusPanel = CreatePanel("Experiment1StaircaseStatusPanel", canvas.transform);
        _instructionPanel = CreatePanel("Experiment1StaircaseInstructionPanel", canvas.transform);
        _debugPanel = CreatePanel("Experiment1StaircaseDebugPanel", canvas.transform);
        _registrationPanel = CreatePanel("Experiment1StaircaseRegistrationPanel", canvas.transform);
        _viewModeLabelPanel = CreatePanel("Experiment1StaircaseViewModeLabelPanel", canvas.transform);

        _statusText = CreateText("Experiment1StaircaseStatusText", _statusPanel, participantStatusFontSize, TextAlignmentOptions.Center);
        _instructionText = CreateText("Experiment1StaircaseInstructionText", _instructionPanel, participantInstructionFontSize, TextAlignmentOptions.Center);
        _debugText = CreateText("Experiment1StaircaseDebugText", _debugPanel, debugFontSize, TextAlignmentOptions.TopLeft);
        _viewModeLabelText = CreateText("Experiment1StaircaseViewModeLabelText", _viewModeLabelPanel, 28, TextAlignmentOptions.MidlineLeft);
        _viewModeLabelText.text = "Experimenter mode";
        CreateRegistrationUi();
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        var eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private RectTransform CreatePanel(string objectName, Transform parent)
    {
        var panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        var rectTransform = panelObject.AddComponent<RectTransform>();
        var image = panelObject.AddComponent<Image>();
        image.color = new Color(panelBackgroundColor.r, panelBackgroundColor.g, panelBackgroundColor.b, panelBackgroundColor.a);
        image.raycastTarget = false;
        return rectTransform;
    }

    private void CreateRegistrationUi()
    {
        if (_registrationPanel == null)
        {
            return;
        }

        CreateAnchoredText("RegistrationTitle", _registrationPanel, "Participant Registration", 48, TextAlignmentOptions.Center, new Vector2(0.25f, 0.70f), new Vector2(0.75f, 0.82f));
        CreateAnchoredText("ParticipantNumberLabel", _registrationPanel, "Participant number:", 32, TextAlignmentOptions.Center, new Vector2(0.34f, 0.58f), new Vector2(0.66f, 0.66f));
        _participantNumberInput = CreateInputField("ParticipantNumberInput", _registrationPanel, "1", new Vector2(0.43f, 0.48f), new Vector2(0.57f, 0.58f));
        _participantNumberInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        _participantNumberInput.characterLimit = 2;
        CreateAnchoredText("RegistrationInstruction", _registrationPanel, "Press [Space] to continue.", 30, TextAlignmentOptions.Center, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.38f));
        _registrationErrorText = CreateAnchoredText("RegistrationError", _registrationPanel, _registrationErrorTextValue, 26, TextAlignmentOptions.Center, new Vector2(0.25f, 0.18f), new Vector2(0.75f, 0.28f));
        _registrationErrorText.color = new Color(0.78f, 0.08f, 0.08f, 1.0f);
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
        input.caretColor = textColor;
        input.selectionColor = new Color(0.35f, 0.55f, 1.0f, 0.35f);
        return input;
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
        text.fontSize = 30;
        text.color = color;
        text.alignment = alignment;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private TextMeshProUGUI CreateText(string objectName, RectTransform parent, float fontSize, TextAlignmentOptions alignment)
    {
        var textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        var rectTransform = textObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(18.0f, 12.0f);
        rectTransform.offsetMax = new Vector2(-18.0f, -12.0f);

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
        if (_statusPanel == null || _instructionPanel == null || _debugPanel == null)
        {
            return;
        }

        var registrationActive = _lastState == Experiment1StaircaseTrialState.ParticipantRegistration;
        var practiceActive = IsPracticeState(_lastState);
        var instructionActive = IsInstructionState(_lastState);
        var guideCueActive = _lastState == Experiment1StaircaseTrialState.Countdown ||
                             _lastState == Experiment1StaircaseTrialState.MovementGuide ||
                             _lastState == Experiment1StaircaseTrialState.HapticFocus;

        if (viewMode == Experiment1ViewMode.Participant)
        {
            SetAnchors(_statusPanel, new Vector2(0.18f, 0.84f), new Vector2(0.82f, 0.97f));
            SetAnchors(_instructionPanel, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.32f));
            SetAnchors(_debugPanel, Vector2.zero, Vector2.zero);

            _debugPanel.gameObject.SetActive(false);
            if (_viewModeLabelPanel != null) _viewModeLabelPanel.gameObject.SetActive(false);
            _statusPanel.gameObject.SetActive(!registrationActive && !guideCueActive);
            _instructionPanel.gameObject.SetActive(!registrationActive);
            if (_statusText != null) _statusText.fontSize = instructionActive ? 44 : participantStatusFontSize;
            if (_instructionText != null) _instructionText.fontSize = instructionActive || practiceActive ? 36 : participantInstructionFontSize;

            if (_lastState == Experiment1StaircaseTrialState.HapticFocus)
            {
                SetAnchors(_instructionPanel, new Vector2(0.18f, 0.68f), new Vector2(0.82f, 0.82f));
                if (_instructionText != null) _instructionText.fontSize = 44;
            }
            else if (_lastState == Experiment1StaircaseTrialState.Countdown ||
                     _lastState == Experiment1StaircaseTrialState.MovementGuide)
            {
                SetAnchors(_instructionPanel, Vector2.zero, Vector2.zero);
                _instructionPanel.gameObject.SetActive(false);
            }
            else if (practiceActive)
            {
                if (_lastState == Experiment1StaircaseTrialState.PracticeInstruction && _lastPracticeIndex == 1)
                {
                    SetAnchors(_instructionPanel, new Vector2(0.14f, 0.04f), new Vector2(0.86f, 0.30f));
                    if (_instructionText != null) _instructionText.fontSize = 30;
                }
                else if (_lastState == Experiment1StaircaseTrialState.PracticeInstruction)
                {
                    SetAnchors(_instructionPanel, new Vector2(0.14f, 0.04f), new Vector2(0.86f, 0.26f));
                    if (_instructionText != null) _instructionText.fontSize = 30;
                }
                else
                {
                    SetAnchors(_instructionPanel, new Vector2(0.14f, 0.04f), new Vector2(0.86f, 0.30f));
                    if (_instructionText != null) _instructionText.fontSize = 32;
                }
            }
            else if (instructionActive)
            {
                SetAnchors(_instructionPanel, new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.76f));
            }
        }
        else
        {
            SetAnchors(_statusPanel, new Vector2(0.55f, 0.955f), new Vector2(0.98f, 0.995f));
            SetAnchors(_instructionPanel, new Vector2(0.55f, 0.43f), new Vector2(0.98f, 0.55f));
            SetAnchors(_debugPanel, new Vector2(0.55f, 0.02f), new Vector2(0.98f, 0.41f));

            _debugPanel.gameObject.SetActive(showDebugOverlay && !registrationActive);
            if (_viewModeLabelPanel != null)
            {
                SetAnchors(_viewModeLabelPanel, new Vector2(0.01f, 0.935f), new Vector2(0.24f, 0.99f));
                _viewModeLabelPanel.gameObject.SetActive(!registrationActive);
            }
            _statusPanel.gameObject.SetActive(!registrationActive);
            _instructionPanel.gameObject.SetActive(!registrationActive);
            if (_statusText != null) _statusText.fontSize = experimenterStatusFontSize;
            if (_instructionText != null) _instructionText.fontSize = experimenterInstructionFontSize;

            if (instructionActive)
            {
                SetAnchors(_instructionPanel, new Vector2(0.55f, 0.48f), new Vector2(0.98f, 0.88f));
            }
        }

        if (_registrationPanel != null)
        {
            SetAnchors(_registrationPanel, Vector2.zero, Vector2.one);
            _registrationPanel.gameObject.SetActive(registrationActive);
        }

        if (_statusText != null) _statusText.text = BuildStatusText();
        if (_instructionText != null) _instructionText.text = BuildInstructionText();
        if (_debugText != null)
        {
            _debugText.fontSize = debugFontSize;
            _debugText.text = _lastDebugText;
        }
    }

    private string BuildStatusText()
    {
        switch (_lastState)
        {
            case Experiment1StaircaseTrialState.ParticipantRegistration:
                return "Participant Registration";
            case Experiment1StaircaseTrialState.PracticeInstruction:
            case Experiment1StaircaseTrialState.PracticeStimulus:
            case Experiment1StaircaseTrialState.PracticeFinished:
                return $"Practice {_lastPracticeIndex} / 3";
            case Experiment1StaircaseTrialState.HeadphoneInstruction:
                return "Headphone Instruction";
            case Experiment1StaircaseTrialState.MainExperimentInstruction:
                return "Main Experiment";
            case Experiment1StaircaseTrialState.ResumeConfirmation:
                return "Resume";
            case Experiment1StaircaseTrialState.Countdown:
                return string.Empty;
            case Experiment1StaircaseTrialState.MovementGuide:
                return string.Empty;
            case Experiment1StaircaseTrialState.HapticFocus:
                return string.Empty;
        }

        if (_lastState == Experiment1StaircaseTrialState.Finished)
        {
            return BuildProgressText("Experiment finished");
        }

        if (_lastState == Experiment1StaircaseTrialState.Aborted)
        {
            return "Experiment stopped";
        }

        if (viewMode == Experiment1ViewMode.Participant)
        {
            if (ShowsProgress(_lastState))
            {
                return BuildProgressText(string.Empty);
            }

            return _lastState.ToString();
        }

        if (_lastTrack == null)
        {
            return $"{_lastState}  |  Progress {_lastProgressPercent * 100.0f:F0}%";
        }

        return $"Trial {_lastGlobalTrialIndex}  |  Stage {_lastCurrentStage} order {_lastStageOrderIndex}  |  Track {_lastTrack.TrackId}  |  reversals {_lastTrack.ReversalCount}/5  |  {_lastState}  |  Progress {_lastProgressPercent * 100.0f:F0}%";
    }

    private string BuildInstructionText()
    {
        switch (_lastState)
        {
            case Experiment1StaircaseTrialState.ParticipantRegistration:
                return string.Empty;
            case Experiment1StaircaseTrialState.PracticeInstruction:
                return string.IsNullOrEmpty(_lastPracticeInstructionText)
                    ? "Practice\n\nPress [S] to start."
                    : _lastPracticeInstructionText;
            case Experiment1StaircaseTrialState.PracticeStimulus:
            {
                var selected = string.IsNullOrEmpty(_lastSelectedResponseCode)
                    ? "Selected: -"
                    : $"Selected: {_lastSelectedResponseCode}";
                return "Compare what you felt with the screen curve.\n\n"
                    + "If what you felt was more curved, press C.\n"
                    + "If what you felt was flatter, press F.\n\n"
                    + selected + "\n\n"
                    + "Press [Enter] to confirm.";
            }
            case Experiment1StaircaseTrialState.PracticeFinished:
                return "Practice completed.";
            case Experiment1StaircaseTrialState.HeadphoneInstruction:
                return "Please put on the headphones.\n"
                    + "Ask the experimenter to adjust the volume.\n\n"
                    + "The contact visualization shown during practice\n"
                    + "will not appear in the main experiment.\n\n"
                    + "In the main experiment, please rely on what you feel\n"
                    + "and compare it with the screen curve.\n\n"
                    + "Press [S] when you are ready.";
            case Experiment1StaircaseTrialState.MainExperimentInstruction:
                return "In the main experiment, there are no correct or incorrect answers.\n\n"
                    + "Please compare the curve you feel with the curve shown on the screen.\n\n"
                    + "The width of the tactile bump may change from trial to trial.\n"
                    + "Please do not match the width itself.\n"
                    + "Focus only on how strongly curved it feels.\n\n"
                    + "Please do not spend too long deciding.\n"
                    + "If you are unsure, choose the answer that feels closer.\n\n"
                    + "Press [S] when you are ready.";
            case Experiment1StaircaseTrialState.ResumeConfirmation:
                return string.IsNullOrEmpty(_lastResumeSummaryText)
                    ? "Resume detected\n\nPress [Space] to resume.\nPress [Esc] to cancel."
                    : _lastResumeSummaryText;
            case Experiment1StaircaseTrialState.BreakInstruction:
                return "Short break\n\n"
                    + "You may relax your hand for a moment.\n"
                    + "You may take off the headphones during the break.\n\n"
                    + "Ask the experimenter if you need a longer break.\n\n"
                    + "Before resuming, please put the headphones back on.\n"
                    + "Press [Space] when you are ready to continue.";
            case Experiment1StaircaseTrialState.TrialReady:
                return "Press [S] to begin.";
            case Experiment1StaircaseTrialState.Countdown:
                return string.Empty;
            case Experiment1StaircaseTrialState.MovementGuide:
                return string.Empty;
            case Experiment1StaircaseTrialState.HapticFocus:
                return "Keep moving and feel the curve.";
            case Experiment1StaircaseTrialState.StimulusActive:
                var mainSelected = _lastSelectedResponse == Experiment1StaircaseResponse.None
                    ? "Selected: -"
                    : $"Selected: {Experiment1StaircaseTrack.ResponseCode(_lastSelectedResponse)}";
                var responseChoices = _lastTrack != null && _lastTrack.ReversalCount >= 1
                    ? "What I felt was:\n\n"
                      + "C: More curved\n"
                      + "F: Flatter"
                    : "What I felt was...\n\n"
                      + "C: More curved than the screen curve\n"
                      + "F: Flatter than the screen curve";
                return responseChoices + "\n\n"
                    + mainSelected + "\n\n"
                    + "Press [Enter] to confirm.";
            case Experiment1StaircaseTrialState.ResponseConfirmed:
            case Experiment1StaircaseTrialState.InterTrial:
                return string.IsNullOrEmpty(_lastStatusMessage) ? "Response recorded." : _lastStatusMessage;
            case Experiment1StaircaseTrialState.Finished:
                return "Thank you.";
            case Experiment1StaircaseTrialState.Aborted:
                return string.IsNullOrEmpty(_lastStatusMessage) ? "Stopped." : _lastStatusMessage;
            default:
                return _lastState.ToString();
        }
    }

    private string BuildProgressText(string prefix)
    {
        var percent = Mathf.Clamp01(_lastProgressPercent);
        var totalSegments = 20;
        var filledSegments = Mathf.Clamp(Mathf.RoundToInt(percent * totalSegments), 0, totalSegments);
        var bar = new string('#', filledSegments) + new string('-', totalSegments - filledSegments);
        var progress = $"Progress: [{bar}] {percent * 100.0f:F0}%";
        return string.IsNullOrEmpty(prefix) ? progress : $"{prefix}\n{progress}";
    }

    private static bool ShowsProgress(Experiment1StaircaseTrialState state)
    {
        return state == Experiment1StaircaseTrialState.TrialReady ||
               state == Experiment1StaircaseTrialState.Countdown ||
               state == Experiment1StaircaseTrialState.MovementGuide ||
               state == Experiment1StaircaseTrialState.HapticFocus ||
               state == Experiment1StaircaseTrialState.StimulusActive ||
               state == Experiment1StaircaseTrialState.ResponseConfirmed ||
               state == Experiment1StaircaseTrialState.InterTrial ||
               state == Experiment1StaircaseTrialState.BreakInstruction ||
               state == Experiment1StaircaseTrialState.ResumeConfirmation ||
               state == Experiment1StaircaseTrialState.Finished;
    }

    private static bool IsPracticeState(Experiment1StaircaseTrialState state)
    {
        return state == Experiment1StaircaseTrialState.PracticeInstruction ||
               state == Experiment1StaircaseTrialState.PracticeStimulus ||
               state == Experiment1StaircaseTrialState.PracticeFinished;
    }

    private static bool IsInstructionState(Experiment1StaircaseTrialState state)
    {
        return state == Experiment1StaircaseTrialState.HeadphoneInstruction ||
               state == Experiment1StaircaseTrialState.MainExperimentInstruction ||
               state == Experiment1StaircaseTrialState.ResumeConfirmation ||
               state == Experiment1StaircaseTrialState.BreakInstruction;
    }

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
