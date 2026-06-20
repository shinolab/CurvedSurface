using System.Globalization;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class Experiment1CurvatureDoubleStaircaseUIController : MonoBehaviour
{
    [Header("Registration")]
    [SerializeField] private string participantNumberText = string.Empty;
    [SerializeField] private string sessionIdText = "S001";

    [Header("Drawing")]
    [SerializeField] private bool showDebugOverlay;
    [SerializeField] private Color backgroundColor = Color.white;
    [SerializeField] private Color textColor = new Color(0.04f, 0.04f, 0.04f, 1.0f);
    [SerializeField] private Color mutedTextColor = new Color(0.22f, 0.22f, 0.22f, 1.0f);
    [SerializeField] private Color selectedColor = new Color(0.0f, 0.22f, 0.65f, 1.0f);
    [SerializeField] private Experiment1CurvatureReferenceView referenceView;
    [SerializeField] private Experiment1CurvatureTempoGuideView tempoGuide;

    private Experiment1CurvatureDoubleStaircaseState _state = Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration;
    private string _statusText = "Participant registration";
    private string _instructionText = string.Empty;
    private string _conditionProgressText = string.Empty;
    private string _selectedResponseText = string.Empty;
    private string _debugText = string.Empty;
    private string _registrationErrorText = string.Empty;
    private float _breakRemainingSec;
    private int _practiceIndex;
    private bool _showVirtualFingerPreview;

    private GUIStyle _titleStyle;
    private GUIStyle _bodyStyle;
    private GUIStyle _smallStyle;
    private GUIStyle _selectedStyle;
    private GUIStyle _debugStyle;
    private GUIStyle _fieldStyle;

    public void SetRegistrationInitialValue(int participantNumber, string sessionId)
    {
        participantNumberText = string.Empty;
        sessionIdText = string.IsNullOrWhiteSpace(sessionId) ? "S001" : sessionId.Trim();
    }

    public bool TryGetRegistrationValues(
        out int participantNumber,
        out string participantId,
        out string sessionId,
        out string error)
    {
        participantNumber = 0;
        participantId = string.Empty;
        sessionId = string.Empty;
        error = string.Empty;

        if (!int.TryParse((participantNumberText ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out participantNumber) ||
            participantNumber < 1 ||
            participantNumber > 20)
        {
            error = "Enter a participant number from 1 to 20.";
            _registrationErrorText = error;
            return false;
        }

        sessionId = string.IsNullOrWhiteSpace(sessionIdText) ? "S001" : sessionIdText.Trim();
        participantId = string.Format(CultureInfo.InvariantCulture, "P{0:000}", participantNumber);
        _registrationErrorText = string.Empty;
        return true;
    }

    public void SetRegistrationError(string error)
    {
        _registrationErrorText = error ?? string.Empty;
    }

    public void SetView(
        Experiment1CurvatureDoubleStaircaseState state,
        string statusText,
        string instructionText,
        string conditionProgressText,
        string selectedResponseText,
        string debugText,
        float breakRemainingSec,
        int practiceIndex,
        bool showVirtualFingerPreview,
        bool debugOverlayVisible)
    {
        _state = state;
        _statusText = statusText ?? string.Empty;
        _instructionText = instructionText ?? string.Empty;
        _conditionProgressText = conditionProgressText ?? string.Empty;
        _selectedResponseText = selectedResponseText ?? string.Empty;
        _debugText = debugText ?? string.Empty;
        _breakRemainingSec = Mathf.Max(0.0f, breakRemainingSec);
        _practiceIndex = practiceIndex;
        _showVirtualFingerPreview = showVirtualFingerPreview;
        showDebugOverlay = debugOverlayVisible;
    }

    private void OnGUI()
    {
        EnsureStyles();
        EnsureVisualReferences();

        if (!ShouldUseScenePracticePreview())
        {
            Experiment1TuningGuiDraw.Rect(new Rect(0.0f, 0.0f, Screen.width, Screen.height), backgroundColor);
        }

        switch (_state)
        {
            case Experiment1CurvatureDoubleStaircaseState.ResumeConfirmation:
                DrawCenteredInstruction(
                    "Resume previous session?",
                    _instructionText,
                    "[Space] Resume    [N] Start new session");
                break;
            case Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration:
                DrawRegistration();
                break;
            case Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady:
                if (ShouldUseScenePracticePreview())
                {
                    DrawPracticeScenePreviewText();
                }
                else
                {
                    DrawCenteredInstruction(
                        _practiceIndex > 0 ? "Practice " + _practiceIndex.ToString(CultureInfo.InvariantCulture) : "Practice",
                        _instructionText,
                        _practiceIndex == 1 ? "Press [Space] to continue." : "Press [S] to continue.");
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.PracticeResponse:
                DrawResponseVisuals();
                DrawResponseText("Practice " + _practiceIndex.ToString(CultureInfo.InvariantCulture));
                break;
            case Experiment1CurvatureDoubleStaircaseState.MainTrialReady:
                DrawCenteredInstruction(_conditionProgressText, _instructionText, "Press [S] to start.");
                break;
            case Experiment1CurvatureDoubleStaircaseState.MainResponse:
                DrawResponseVisuals();
                DrawResponseText(_conditionProgressText);
                break;
            case Experiment1CurvatureDoubleStaircaseState.InterTrial:
                DrawCenteredInstruction("Please wait", _instructionText, string.Empty);
                break;
            case Experiment1CurvatureDoubleStaircaseState.Break:
                DrawBreak();
                break;
            case Experiment1CurvatureDoubleStaircaseState.Finished:
                DrawCenteredInstruction("Finished", "Experiment 1 is finished.\nPlease call the experimenter.", string.Empty);
                break;
            case Experiment1CurvatureDoubleStaircaseState.Aborted:
                DrawCenteredInstruction("Aborted", _instructionText, string.Empty);
                break;
        }

        if (showDebugOverlay)
        {
            DrawStatusLine();
            DrawDebugOverlay();
        }
    }

    private void DrawRegistration()
    {
        var rect = CenterRect(720.0f, 400.0f, -20.0f);
        GUILayout.BeginArea(rect);
        GUILayout.Label("Participant Registration", _titleStyle);
        GUILayout.Space(20.0f);
        GUILayout.Label("Participant number:", _smallStyle);
        participantNumberText = GUILayout.TextField(participantNumberText, _fieldStyle, GUILayout.Height(42.0f));
        participantNumberText = DigitsOnly(participantNumberText);
        GUILayout.Space(20.0f);
        if (IsParticipantNumberReady())
        {
            GUILayout.Label("Press [Space] when ready.", _bodyStyle);
        }
        if (!string.IsNullOrEmpty(_registrationErrorText))
        {
            GUILayout.Space(12.0f);
            GUILayout.Label(_registrationErrorText, _selectedStyle);
        }
        GUILayout.EndArea();
    }

    private void DrawCenteredInstruction(string title, string body, string footer)
    {
        var rect = CenterRect(1120.0f, 520.0f, -20.0f);
        GUILayout.BeginArea(rect);
        GUILayout.Label(title, _titleStyle);
        GUILayout.Space(22.0f);
        GUILayout.Label(body, _bodyStyle);
        if (!string.IsNullOrEmpty(footer))
        {
            GUILayout.Space(26.0f);
            GUILayout.Label(footer, _selectedStyle);
        }
        GUILayout.EndArea();
    }

    private void DrawResponseText(string title)
    {
        var topRect = new Rect(70.0f, 64.0f, Screen.width - 140.0f, 150.0f);
        GUILayout.BeginArea(topRect);
        GUILayout.Label(title, _titleStyle);
        GUILayout.Space(4.0f);
        GUILayout.Label(_instructionText, _bodyStyle);
        GUILayout.EndArea();

        var bottomRect = new Rect(80.0f, Screen.height - 250.0f, Screen.width - 160.0f, 210.0f);
        GUILayout.BeginArea(bottomRect);
        GUILayout.Label("[C]: felt more curved than the screen curve", _bodyStyle);
        GUILayout.Label("[F]: felt flatter than the screen curve", _bodyStyle);
        GUILayout.Space(14.0f);
        GUILayout.Label(string.IsNullOrEmpty(_selectedResponseText) ? "Selected: -" : "Selected: " + _selectedResponseText, _selectedStyle);
        if (!string.IsNullOrEmpty(_selectedResponseText))
        {
            GUILayout.Label("Press [Enter] to confirm.", _selectedStyle);
        }
        GUILayout.EndArea();
    }

    private void DrawResponseVisuals()
    {
        referenceView?.DrawNow();
        tempoGuide?.DrawNow();
    }

    private void DrawPracticeScenePreviewText()
    {
        var titleRect = new Rect(70.0f, 42.0f, Screen.width - 140.0f, 78.0f);
        GUILayout.BeginArea(titleRect);
        GUILayout.Label(
            _practiceIndex > 0
                ? "Practice " + _practiceIndex.ToString(CultureInfo.InvariantCulture) + " / 3"
                : "Practice",
            _titleStyle);
        GUILayout.EndArea();

        var instructionRect = new Rect(130.0f, Screen.height * 0.69f, Screen.width - 260.0f, 174.0f);
        GUILayout.BeginArea(instructionRect);
        GUILayout.Label(_instructionText, _bodyStyle);
        GUILayout.EndArea();

        var footerRect = new Rect(130.0f, Screen.height * 0.88f, Screen.width - 260.0f, 44.0f);
        GUILayout.BeginArea(footerRect);
        GUILayout.Label("Press [Space] to continue.", _selectedStyle);
        GUILayout.EndArea();
    }

    private void DrawBreak()
    {
        var minutes = Mathf.FloorToInt(_breakRemainingSec / 60.0f);
        var seconds = Mathf.FloorToInt(_breakRemainingSec % 60.0f);
        var body = "You may relax your hand for a moment.\n"
            + "Ask the experimenter if you need a longer break.\n\n"
            + string.Format(CultureInfo.InvariantCulture, "Remaining: {0:00}:{1:00}", minutes, seconds);
        var footer = _breakRemainingSec <= 0.001f ? "Press [Space] when you are ready to continue." : string.Empty;
        DrawCenteredInstruction("Short break", body, footer);
    }

    private void DrawStatusLine()
    {
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(18, mutedTextColor);
        GUI.Label(new Rect(18.0f, 12.0f, Screen.width - 36.0f, 28.0f), _statusText, style);
    }

    private void DrawDebugOverlay()
    {
        if (string.IsNullOrEmpty(_debugText))
        {
            return;
        }

        var rect = new Rect(18.0f, Screen.height - 300.0f, 540.0f, 282.0f);
        Experiment1TuningGuiDraw.Rect(rect, new Color(1.0f, 1.0f, 1.0f, 0.78f));
        GUI.Label(new Rect(rect.x + 12.0f, rect.y + 10.0f, rect.width - 24.0f, rect.height - 20.0f), _debugText, _debugStyle);
    }

    private Rect CenterRect(float width, float height, float yOffset)
    {
        return new Rect(
            Screen.width * 0.5f - width * 0.5f,
            Screen.height * 0.5f - height * 0.5f + yOffset,
            width,
            height);
    }

    private bool IsParticipantNumberReady()
    {
        return int.TryParse((participantNumberText ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) &&
            number >= 1 &&
            number <= 20;
    }

    private static string DigitsOnly(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var chars = new char[value.Length];
        var count = 0;
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsDigit(value[i]))
            {
                chars[count++] = value[i];
            }
        }
        return count == value.Length ? value : new string(chars, 0, count);
    }

    private bool ShouldUseScenePracticePreview()
    {
        return _state == Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady &&
            _showVirtualFingerPreview &&
            _practiceIndex == 1;
    }

    private void EnsureVisualReferences()
    {
        if (referenceView == null)
        {
            referenceView = GetComponent<Experiment1CurvatureReferenceView>();
        }

        if (tempoGuide == null)
        {
            tempoGuide = GetComponent<Experiment1CurvatureTempoGuideView>();
        }
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null)
        {
            return;
        }

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 44,
            fontStyle = FontStyle.Bold,
            normal = { textColor = textColor },
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        _bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            normal = { textColor = textColor },
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            normal = { textColor = mutedTextColor },
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        _selectedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            normal = { textColor = selectedColor },
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        _debugStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            normal = { textColor = textColor },
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        _fieldStyle = new GUIStyle(GUI.skin.textField)
        {
            fontSize = 26,
            alignment = TextAnchor.MiddleCenter
        };

        SetTextColorForAllStates(_titleStyle, textColor);
        SetTextColorForAllStates(_bodyStyle, textColor);
        SetTextColorForAllStates(_smallStyle, mutedTextColor);
        SetTextColorForAllStates(_selectedStyle, selectedColor);
        SetTextColorForAllStates(_debugStyle, textColor);
    }

    private static void SetTextColorForAllStates(GUIStyle style, Color color)
    {
        if (style == null)
        {
            return;
        }

        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
    }
}
