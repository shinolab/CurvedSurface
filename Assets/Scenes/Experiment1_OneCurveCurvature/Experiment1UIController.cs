using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Experiment1ViewMode
{
    Experimenter,
    Participant
}

public class Experiment1UIController : MonoBehaviour
{
    [Header("View Mode")]
    [SerializeField] private Experiment1ViewMode viewMode = Experiment1ViewMode.Participant;
    public KeyCode toggleViewModeKey = KeyCode.T;

    [Header("Runtime Canvas")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private bool createRuntimeCanvas = true;
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
    [SerializeField] private Color textColor = new Color(0.05f, 0.05f, 0.05f, 1.0f);

    [Header("Debug / Log Panel")]
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private int debugFontSize = 13;

    [Header("Participant Text")]
    [SerializeField] private int participantTrialFontSize = 72;
    [SerializeField] private int participantInstructionFontSize = 72;
    [SerializeField] private int experimenterStatusFontSize = 20;
    [SerializeField] private int experimenterInstructionFontSize = 30;

    private RectTransform _instructionPanel;
    private RectTransform _statusPanel;
    private RectTransform _debugPanel;
    private RectTransform _registrationPanel;
    private RectTransform _viewModeLabelPanel;
    private TextMeshProUGUI _mainText;
    private TextMeshProUGUI _statusText;
    private TextMeshProUGUI _debugText;
    private TextMeshProUGUI _viewModeLabelText;
    private TMP_InputField _participantNumberInput;
    private TMP_InputField _startTrialInput;
    private TextMeshProUGUI _registrationErrorText;

    private string _lastDebugText = string.Empty;
    private string _registrationErrorTextValue = string.Empty;
    private Experiment1TrialState _lastState = Experiment1TrialState.Idle;
    private Experiment1Condition _lastCondition;
    private int _lastTrialIndex;
    private int _lastTotalTrials;

    public Experiment1ViewMode ViewMode => viewMode;

    private void Awake()
    {
        EnsureRuntimeCanvas();
        ApplyViewMode();
    }

    private void OnValidate()
    {
        debugFontSize = Mathf.Max(1, debugFontSize);
        participantTrialFontSize = Mathf.Max(1, participantTrialFontSize);
        participantInstructionFontSize = Mathf.Max(1, participantInstructionFontSize);
        experimenterStatusFontSize = Mathf.Max(1, experimenterStatusFontSize);
        experimenterInstructionFontSize = Mathf.Max(1, experimenterInstructionFontSize);

        if (Application.isPlaying)
        {
            ApplyViewMode();
        }
    }

    public void SetStateText(Experiment1TrialState state, Experiment1Condition condition, int trialIndex, int totalTrials)
    {
        EnsureRuntimeCanvas();

        _lastState = state;
        _lastCondition = condition;
        _lastTrialIndex = trialIndex;
        _lastTotalTrials = totalTrials;

        if (_mainText != null)
        {
            _mainText.text = BuildMainText(state, viewMode);
            _mainText.enabled = state != Experiment1TrialState.Idle;
        }

        if (_statusText != null)
        {
            _statusText.text = BuildStatusText(state, condition, trialIndex, totalTrials, viewMode);
            _statusText.enabled = state != Experiment1TrialState.Idle;
        }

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

    public void SetRegistrationInitialValues(string participantId, string sessionId)
    {
        EnsureRuntimeCanvas();

        if (_participantNumberInput != null)
        {
            _participantNumberInput.text = string.Empty;
        }

        if (_startTrialInput != null)
        {
            _startTrialInput.text = "1";
        }
    }

    public bool TryGetRegistrationValues(out string participantId, out string sessionId, out int startTrialIndex, out string errorMessage)
    {
        EnsureRuntimeCanvas();

        participantId = string.Empty;
        sessionId = "S001";
        startTrialIndex = 1;
        errorMessage = string.Empty;

        var numberText = _participantNumberInput != null ? _participantNumberInput.text.Trim() : string.Empty;
        if (!int.TryParse(numberText, out var participantNumber) || participantNumber < 1 || participantNumber > 20)
        {
            errorMessage = "Please enter a participant number from 1 to 20.";
            return false;
        }

        var startTrialText = _startTrialInput != null ? _startTrialInput.text.Trim() : string.Empty;
        if (!string.IsNullOrEmpty(startTrialText) &&
            (!int.TryParse(startTrialText, out startTrialIndex) || startTrialIndex < 1 || startTrialIndex > 48))
        {
            errorMessage = "Please enter a start trial from 1 to 48.";
            return false;
        }

        participantId = $"P{participantNumber:000}";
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
        SetViewMode(viewMode == Experiment1ViewMode.Experimenter
            ? Experiment1ViewMode.Participant
            : Experiment1ViewMode.Experimenter);
    }

    public void SetViewMode(Experiment1ViewMode nextViewMode)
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

        var canvasObject = new GameObject("Experiment1Canvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920.0f, 1080.0f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        _instructionPanel = CreatePanel("Experiment1InstructionPanel", canvas.transform);
        _statusPanel = CreatePanel("Experiment1StatusPanel", canvas.transform);
        _debugPanel = CreatePanel("Experiment1DebugPanel", canvas.transform);
        _viewModeLabelPanel = CreatePanel("Experiment1ViewModeLabelPanel", canvas.transform);
        _registrationPanel = CreatePanel("Experiment1RegistrationPanel", canvas.transform);

        _mainText = CreateText("Experiment1MainText", _instructionPanel, 30, TextAlignmentOptions.Center);
        _statusText = CreateText("Experiment1StatusText", _statusPanel, 20, TextAlignmentOptions.Center);
        _debugText = CreateText("Experiment1DebugText", _debugPanel, debugFontSize, TextAlignmentOptions.TopLeft);
        _viewModeLabelText = CreateText("Experiment1ViewModeLabelText", _viewModeLabelPanel, 28, TextAlignmentOptions.MidlineLeft);
        _viewModeLabelText.text = "Experimenter mode";
        CreateRegistrationUi();
    }

    private RectTransform CreatePanel(string objectName, Transform parent)
    {
        var panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        var rectTransform = panelObject.AddComponent<RectTransform>();
        var image = panelObject.AddComponent<Image>();
        image.color = new Color(panelBackgroundColor.r, panelBackgroundColor.g, panelBackgroundColor.b, 1.0f);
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

    private void CreateRegistrationUi()
    {
        if (_registrationPanel == null)
        {
            return;
        }

        CreateAnchoredText("RegistrationTitle", _registrationPanel, "Participant Registration", 48, TextAlignmentOptions.Center, new Vector2(0.25f, 0.70f), new Vector2(0.75f, 0.82f));
        CreateAnchoredText("ParticipantNumberLabel", _registrationPanel, "Participant number:", 32, TextAlignmentOptions.Center, new Vector2(0.34f, 0.59f), new Vector2(0.66f, 0.66f));
        _participantNumberInput = CreateInputField("ParticipantNumberInput", _registrationPanel, string.Empty, new Vector2(0.43f, 0.50f), new Vector2(0.57f, 0.59f));
        _participantNumberInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        _participantNumberInput.characterLimit = 2;
        CreateAnchoredText("StartTrialLabel", _registrationPanel, "Start trial:", 32, TextAlignmentOptions.Center, new Vector2(0.34f, 0.39f), new Vector2(0.66f, 0.46f));
        _startTrialInput = CreateInputField("StartTrialInput", _registrationPanel, "1", new Vector2(0.43f, 0.30f), new Vector2(0.57f, 0.39f));
        _startTrialInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        _startTrialInput.characterLimit = 2;
        CreateAnchoredText("RegistrationInstruction", _registrationPanel, "Press [Space] to continue.", 30, TextAlignmentOptions.Center, new Vector2(0.28f, 0.18f), new Vector2(0.72f, 0.27f));
        _registrationErrorText = CreateAnchoredText("RegistrationError", _registrationPanel, _registrationErrorTextValue, 26, TextAlignmentOptions.Center, new Vector2(0.25f, 0.09f), new Vector2(0.75f, 0.18f));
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

    private void ApplyViewMode()
    {
        if (_instructionPanel == null || _statusPanel == null || _debugPanel == null)
        {
            return;
        }

        var registrationActive = _lastState == Experiment1TrialState.ParticipantRegistration;

        if (viewMode == Experiment1ViewMode.Participant)
        {
            SetAnchors(_instructionPanel, new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.30f));
            SetAnchors(_statusPanel, new Vector2(0.22f, 0.84f), new Vector2(0.78f, 0.97f));
            SetAnchors(_debugPanel, new Vector2(0.0f, 0.0f), new Vector2(0.0f, 0.0f));

            _debugPanel.gameObject.SetActive(false);
            if (_viewModeLabelPanel != null) _viewModeLabelPanel.gameObject.SetActive(false);
            _statusPanel.gameObject.SetActive(true);
            _instructionPanel.gameObject.SetActive(_lastState != Experiment1TrialState.Idle);

            if (_mainText != null)
            {
                _mainText.fontSize = IsPracticeState(_lastState) || IsMainInstructionState(_lastState)
                    ? Mathf.Min(participantInstructionFontSize, 44)
                    : participantInstructionFontSize;
            }
            if (_statusText != null) _statusText.fontSize = participantTrialFontSize;

            if (IsPracticeState(_lastState))
            {
                SetAnchors(_instructionPanel, new Vector2(0.52f, 0.06f), new Vector2(0.96f, 0.32f));
            }
            else if (IsMainInstructionState(_lastState))
            {
                SetAnchors(_instructionPanel, new Vector2(0.13f, 0.32f), new Vector2(0.87f, 0.74f));
            }
        }
        else
        {
            SetAnchors(_instructionPanel, new Vector2(0.55f, 0.43f), new Vector2(0.98f, 0.54f));
            SetAnchors(_statusPanel, new Vector2(0.55f, 0.97f), new Vector2(0.98f, 0.995f));
            SetAnchors(_debugPanel, new Vector2(0.55f, 0.02f), new Vector2(0.98f, 0.41f));

            _debugPanel.gameObject.SetActive(showDebugOverlay);
            if (_viewModeLabelPanel != null)
            {
                SetAnchors(_viewModeLabelPanel, new Vector2(0.01f, 0.935f), new Vector2(0.22f, 0.99f));
                _viewModeLabelPanel.gameObject.SetActive(!registrationActive);
            }
            _statusPanel.gameObject.SetActive(true);
            _instructionPanel.gameObject.SetActive(_lastState != Experiment1TrialState.Idle);

            if (_mainText != null) _mainText.fontSize = experimenterInstructionFontSize;
            if (_statusText != null) _statusText.fontSize = experimenterStatusFontSize;

            if (IsMainInstructionState(_lastState))
            {
                SetAnchors(_instructionPanel, new Vector2(0.55f, 0.48f), new Vector2(0.98f, 0.88f));
                if (_mainText != null) _mainText.fontSize = Mathf.RoundToInt(experimenterInstructionFontSize * 1.15f);
            }
        }

        if (_registrationPanel != null)
        {
            SetAnchors(_registrationPanel, Vector2.zero, Vector2.one);
            var registrationBackground = _registrationPanel.GetComponent<Image>();
            if (registrationBackground != null)
            {
                registrationBackground.color = Color.white;
            }
            _registrationPanel.gameObject.SetActive(registrationActive);
        }

        if (registrationActive)
        {
            _instructionPanel.gameObject.SetActive(false);
            _statusPanel.gameObject.SetActive(false);
            _debugPanel.gameObject.SetActive(false);
            if (_viewModeLabelPanel != null) _viewModeLabelPanel.gameObject.SetActive(false);
        }

        if (_mainText != null)
        {
            _mainText.text = BuildMainText(_lastState, viewMode);
        }

        if (_statusText != null)
        {
            _statusText.text = BuildStatusText(_lastState, _lastCondition, _lastTrialIndex, _lastTotalTrials, viewMode);
        }

        if (_debugText != null)
        {
            _debugText.fontSize = debugFontSize;
            _debugText.text = _lastDebugText;
        }
    }

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static string BuildMainText(Experiment1TrialState state, Experiment1ViewMode mode)
    {
        switch (state)
        {
            case Experiment1TrialState.ParticipantRegistration:
                return string.Empty;
            case Experiment1TrialState.Practice1Ready:
                return "You will practice adjusting the curve.\nPress [S] to begin.";
            case Experiment1TrialState.Practice1Active:
                return "Adjust with [Up] / [Down]\nPress [Enter] when it feels matched.";
            case Experiment1TrialState.Practice1Completed:
                return "Practice 1 completed";
            case Experiment1TrialState.Practice2Ready:
                return mode == Experiment1ViewMode.Participant
                    ? "You will practice one more curve.\nPress [S] to begin.\n\nEven if the touched area feels narrower,\nmatch how strongly it feels raised, not its width."
                    : "You will practice one more curve.\nPress [S] to begin.";
            case Experiment1TrialState.Practice2Active:
                return mode == Experiment1ViewMode.Participant
                    ? "Adjust with [Up] / [Down]\nPress [Enter] when it feels matched.\n\nEven if the touched area feels narrower,\nmatch how strongly it feels raised, not its width."
                    : "Adjust with [Up] / [Down]\nPress [Enter] when it feels matched.";
            case Experiment1TrialState.Practice2Completed:
                return "Practice 2 completed";
            case Experiment1TrialState.HeadphoneInstruction:
                return "Please put on the headphones.\nAsk the experimenter to adjust the volume.\n\nThe contact illustration shown during practice\nwill not appear in the main experiment.\n\nIn the main experiment, please rely on\nwhat you feel and adjust the reference curve.\n\nPress [S] to continue.";
            case Experiment1TrialState.MainExperimentReady:
                return "In the main experiment, the touched width may change\nfrom trial to trial.\n\nPlease do not match the width itself.\nAdjust the curve based on how strongly curved it feels.\n\nPress [S] to continue.";
            case Experiment1TrialState.TrialReady:
                return "Press [S] to begin";
            case Experiment1TrialState.StimulusActive:
                return mode == Experiment1ViewMode.Participant
                    ? "Adjust the curve with [Up] / [Down]\nPress [Enter] to confirm"
                    : "Stimulus active  |  Up/Down or Keypad7/4: adjust  |  Enter: confirm  |  Esc: abort";
            case Experiment1TrialState.ResponseConfirmed:
            case Experiment1TrialState.InterTrial:
                return "Response recorded";
            case Experiment1TrialState.Rest:
                return "Rest. Press [S] to continue";
            case Experiment1TrialState.Finished:
                return "Experiment finished";
            case Experiment1TrialState.Aborted:
                return mode == Experiment1ViewMode.Participant ? "Experiment stopped" : "Experiment aborted";
            case Experiment1TrialState.Setup:
                return "Preparing experiment";
            case Experiment1TrialState.Idle:
            default:
                return string.Empty;
        }
    }

    private static string BuildStatusText(Experiment1TrialState state, Experiment1Condition condition, int trialIndex, int totalTrials, Experiment1ViewMode mode)
    {
        switch (state)
        {
            case Experiment1TrialState.ParticipantRegistration:
                return "Participant Registration";
            case Experiment1TrialState.Practice1Ready:
            case Experiment1TrialState.Practice1Active:
            case Experiment1TrialState.Practice1Completed:
                return "Practice 1 / 2";
            case Experiment1TrialState.Practice2Ready:
            case Experiment1TrialState.Practice2Active:
            case Experiment1TrialState.Practice2Completed:
                return "Practice 2 / 2";
            case Experiment1TrialState.HeadphoneInstruction:
                return "Headphone Instruction";
            case Experiment1TrialState.MainExperimentReady:
                return "Main Experiment";
        }

        if (mode == Experiment1ViewMode.Participant)
        {
            return totalTrials > 0 ? $"Trial {trialIndex + 1} / {totalTrials}" : state.ToString();
        }

        if (condition == null)
        {
            return state.ToString();
        }

        return $"Trial {trialIndex + 1}/{totalTrials}  |  Condition {condition.ConditionId}  |  {state}";
    }

    private static bool IsPracticeState(Experiment1TrialState state)
    {
        return state == Experiment1TrialState.Practice1Ready ||
               state == Experiment1TrialState.Practice1Active ||
               state == Experiment1TrialState.Practice1Completed ||
               state == Experiment1TrialState.Practice2Ready ||
               state == Experiment1TrialState.Practice2Active ||
               state == Experiment1TrialState.Practice2Completed;
    }

    private static bool IsMainInstructionState(Experiment1TrialState state)
    {
        return state == Experiment1TrialState.HeadphoneInstruction ||
               state == Experiment1TrialState.MainExperimentReady;
    }
}
