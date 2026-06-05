using UnityEngine;

public class Experiment2ToHRetestUIController : MonoBehaviour
{
    [SerializeField] private Experiment2ToHViewMode viewMode = Experiment2ToHViewMode.Experimenter;
    [SerializeField] private KeyCode toggleViewModeKey = KeyCode.T;

    [Header("Setup Defaults")]
    [SerializeField] private string participantIdInput = "1";
    [SerializeField] private string sessionIdInput = "S001";
    [SerializeField] private string retestIdInput = "R001";
    [SerializeField] private int methodIndex;
    [SerializeField] private int thetaIndex;
    [SerializeField] private int startTypeIndex;
    [SerializeField] private int reasonIndex;

    private Experiment2ToHRetestState _state = Experiment2ToHRetestState.RetestRegistration;
    private Experiment2ToHRetestSetup _setup;
    private Experiment2ToHResponse _selectedResponse = Experiment2ToHResponse.None;
    private string _statusText = string.Empty;
    private string _debugText = string.Empty;
    private string _setupError = string.Empty;
    private int _reversalCount;
    private int _targetReversals = Experiment2ToHStaircaseDefaults.TargetReversals;
    private Vector2 _debugScroll;

    private GUIStyle _titleStyle;
    private GUIStyle _bodyStyle;
    private GUIStyle _choiceStyle;
    private GUIStyle _smallStyle;
    private GUIStyle _debugStyle;

    public Experiment2ToHViewMode ViewMode => viewMode;

    public void SetInitialSetup(Experiment2ToHRetestSetup setup)
    {
        setup = Experiment2ToHRetestCondition.NormalizeSetup(setup);
        _setup = setup;
        participantIdInput = setup.ParticipantId;
        sessionIdInput = setup.SessionId;
        retestIdInput = setup.RetestId;
        methodIndex = setup.Method == Experiment2ToHMethod.Strength ? 1 : 0;
        thetaIndex = Mathf.Clamp((int)setup.ThetaChoice, 0, Experiment2ToHRetestCondition.ThetaLabels.Length - 1);
        startTypeIndex = setup.StartType == Experiment2ToHStartType.HighStart ? 1 : 0;
        reasonIndex = Mathf.Clamp((int)setup.RetestReason, 0, Experiment2ToHRetestCondition.ReasonLabels.Length - 1);
    }

    public void SetRuntimeState(
        Experiment2ToHRetestState state,
        Experiment2ToHRetestSetup setup,
        Experiment2ToHResponse selectedResponse,
        int reversalCount,
        int targetReversals,
        string statusText,
        string debugText)
    {
        _state = state;
        _setup = setup;
        _selectedResponse = selectedResponse;
        _reversalCount = Mathf.Max(0, reversalCount);
        _targetReversals = Mathf.Max(1, targetReversals);
        _statusText = statusText ?? string.Empty;
        _debugText = debugText ?? string.Empty;
    }

    public bool TryGetSetup(out Experiment2ToHRetestSetup setup, out string errorMessage)
    {
        setup = new Experiment2ToHRetestSetup
        {
            ParticipantId = participantIdInput,
            SessionId = sessionIdInput,
            RetestId = retestIdInput,
            Method = methodIndex == 1 ? Experiment2ToHMethod.Strength : Experiment2ToHMethod.Position,
            ThetaChoice = (Experiment2ToHRetestThetaChoice)Mathf.Clamp(thetaIndex, 0, 3),
            StartType = startTypeIndex == 1 ? Experiment2ToHStartType.HighStart : Experiment2ToHStartType.LowStart,
            RetestReason = (Experiment2ToHRetestReason)Mathf.Clamp(reasonIndex, 0, 2),
        };

        setup = Experiment2ToHRetestCondition.NormalizeSetup(setup);
        if (string.IsNullOrWhiteSpace(setup.ParticipantId))
        {
            errorMessage = "Enter Participant ID.";
            _setupError = errorMessage;
            return false;
        }

        errorMessage = string.Empty;
        _setupError = string.Empty;
        return true;
    }

    public void SetSetupError(string message)
    {
        _setupError = message ?? string.Empty;
    }

    public bool HandleViewModeToggleInput()
    {
        if (toggleViewModeKey == KeyCode.None || !Input.GetKeyDown(toggleViewModeKey))
        {
            return false;
        }

        viewMode = viewMode == Experiment2ToHViewMode.Participant
            ? Experiment2ToHViewMode.Experimenter
            : Experiment2ToHViewMode.Participant;
        return true;
    }

    public void SetViewMode(Experiment2ToHViewMode nextViewMode)
    {
        viewMode = nextViewMode;
    }

    private void OnGUI()
    {
        EnsureStyles();

        if (viewMode == Experiment2ToHViewMode.Experimenter)
        {
            DrawExperimenterView();
            return;
        }

        DrawParticipantView();
    }

    private void DrawExperimenterView()
    {
        var margin = 18.0f;
        var width = Screen.width;
        var height = Screen.height;
        var leftWidth = Mathf.Max(360.0f, width * 0.42f);

        GUILayout.BeginArea(new Rect(margin, margin, leftWidth - margin * 1.5f, height - margin * 2.0f), GUI.skin.box);
        if (_state == Experiment2ToHRetestState.RetestRegistration)
        {
            DrawSetupPanel();
        }
        else
        {
            DrawParticipantPreview();
        }
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(leftWidth + margin * 0.5f, margin, width - leftWidth - margin * 1.5f, height - margin * 2.0f), GUI.skin.box);
        GUILayout.Label("Retest mode", _titleStyle);
        GUILayout.Label(_statusText, _bodyStyle);
        GUILayout.Space(8.0f);
        _debugScroll = GUILayout.BeginScrollView(_debugScroll);
        GUILayout.Label(_debugText, _debugStyle);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawSetupPanel()
    {
        GUILayout.Label("Experiment2_ToH Retest Setup", _titleStyle);
        GUILayout.Label("Retest mode\nThis session measures only the selected condition.\nPress [Space] to continue.", _bodyStyle);
        GUILayout.Space(10.0f);

        participantIdInput = DrawTextField("Participant ID", participantIdInput);
        sessionIdInput = DrawTextField("Session ID", sessionIdInput);
        retestIdInput = DrawTextField("Retest ID", retestIdInput);

        methodIndex = DrawToolbar("Method", methodIndex, Experiment2ToHRetestCondition.MethodLabels);
        thetaIndex = DrawToolbar("Theta", thetaIndex, Experiment2ToHRetestCondition.ThetaLabels);
        startTypeIndex = DrawToolbar("StartType", startTypeIndex, Experiment2ToHRetestCondition.StartTypeLabels);
        reasonIndex = DrawToolbar("Retest reason", reasonIndex, Experiment2ToHRetestCondition.ReasonLabels);

        if (!string.IsNullOrEmpty(_setupError))
        {
            GUILayout.Space(8.0f);
            GUILayout.Label(_setupError, _smallStyle);
        }
    }

    private string DrawTextField(string label, string value)
    {
        GUILayout.Label(label, _smallStyle);
        return GUILayout.TextField(value ?? string.Empty, GUILayout.Height(30.0f));
    }

    private int DrawToolbar(string label, int selected, string[] labels)
    {
        GUILayout.Label(label, _smallStyle);
        return GUILayout.Toolbar(Mathf.Clamp(selected, 0, labels.Length - 1), labels, GUILayout.Height(32.0f));
    }

    private void DrawParticipantView()
    {
        var rect = new Rect(Screen.width * 0.12f, Screen.height * 0.18f, Screen.width * 0.76f, Screen.height * 0.64f);
        GUILayout.BeginArea(rect);
        DrawParticipantText();
        GUILayout.EndArea();
    }

    private void DrawParticipantPreview()
    {
        GUILayout.Label("Participant preview", _smallStyle);
        GUILayout.Space(10.0f);
        DrawParticipantText();
    }

    private void DrawParticipantText()
    {
        switch (_state)
        {
            case Experiment2ToHRetestState.RetestRegistration:
                GUILayout.Label("Retest mode\n\nThis session measures only the selected condition.\n\nPlease wait for the experimenter.", _bodyStyle);
                break;
            case Experiment2ToHRetestState.RetestReady:
                GUILayout.Label("Press [S] to begin", _titleStyle);
                break;
            case Experiment2ToHRetestState.StimulusActive:
                GUILayout.Label("Move your finger left and right about 3 strokes.", _bodyStyle);
                GUILayout.Space(18.0f);
                GUILayout.Label("If it feels like one, press [1].\nIf it feels like two, press [2].", _choiceStyle);
                GUILayout.Space(24.0f);
                GUILayout.Label($"Selected: {FormatSelectedResponse()}", _choiceStyle);
                GUILayout.Space(18.0f);
                GUILayout.Label("Press [Enter] to confirm.", _titleStyle);
                break;
            case Experiment2ToHRetestState.Aborted:
                GUILayout.Label("Retest stopped.\n\nPlease call the experimenter.", _titleStyle);
                break;
            case Experiment2ToHRetestState.Finished:
                GUILayout.Label("Retest finished.\n\nPlease call the experimenter.", _titleStyle);
                break;
        }

        if (_state == Experiment2ToHRetestState.RetestReady || _state == Experiment2ToHRetestState.StimulusActive)
        {
            GUILayout.Space(18.0f);
            GUILayout.Label($"Retest progress: {_reversalCount} / {_targetReversals} reversals", _smallStyle);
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

    private void EnsureStyles()
    {
        if (_titleStyle != null)
        {
            return;
        }

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 38,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = true,
        };
        _titleStyle.normal.textColor = Color.black;

        _bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 28,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
        };
        _bodyStyle.normal.textColor = Color.black;

        _choiceStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 32,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontStyle = FontStyle.Bold,
        };
        _choiceStyle.normal.textColor = Color.black;

        _smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            wordWrap = true,
        };
        _smallStyle.normal.textColor = Color.black;

        _debugStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
        };
        _debugStyle.normal.textColor = Color.black;
    }
}
