using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;
using UnityEngine;

public sealed class AcousticFieldMeasurementStaticFocusController : MonoBehaviour
{
    private const string SceneLabel = "AcousticFieldMeasurement_StaticFocus";
    private const string StimulusType = "static_focus_no_am_no_lm";
    private const byte CarrierOnIntensity = 255;

    [Header("Focus (Unity world axes, mm)")]
    [SerializeField] private float focusXmm = 0.0f;
    [SerializeField] private float focusYmm = 0.0f;
    [SerializeField] private float focusZmm = 150.0f;

    [Header("Amplitude")]
    [Range(0.0f, 100.0f)]
    [SerializeField] private float amplitudePercent = 10.0f;

    [Header("AUTD")]
    [SerializeField] private int expectedDeviceCount = 12;
    [SerializeField] private bool requireExpectedDeviceCount = true;
    [SerializeField] private GameObject focusMarker;

    [Header("Logging")]
    [SerializeField] private string outputFolder = "_outputs/AcousticFieldMeasurement/day1/summary";
    [SerializeField] private string logFileName = "unity_static_focus_events.csv";

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private StreamWriter _logWriter;
    private GUIStyle _statusStyle;
    private GUIStyle _outputStyle;
    private readonly object _autdSendLock = new object();

    private bool _outputOn;
    private bool _shutdownRequested;
    private bool _staticGateOn;
    private int _detectedDeviceCount;
    private string _connectionStatus = "Not opened";
    private string _lastAutdError = string.Empty;
    private string _lastCommandTimestamp = "none";
    private string _lastCommand = "none";
    private string _lastCommandNotes = string.Empty;
    private string _logPath = string.Empty;
    private string _logStatus = "not opened";

    private float _observedFocusXmm;
    private float _observedFocusYmm;
    private float _observedFocusZmm;
    private float _observedAmplitudePercent;

    private float AmplitudeInternal => Mathf.Clamp01(amplitudePercent / 100.0f);
    private byte FocusIntensityByte => (byte)(AmplitudeInternal * 255.0f);
    private Vector3 FocusPositionMeters => new Vector3(focusXmm, focusYmm, focusZmm) * 0.001f;

    private void Awake()
    {
        ClampInspectorValues();
        ObserveCurrentInspectorValues();
        InitializeLog();
        TryOpenAutd();
        SendStaticOff();
        _outputOn = false;
        UpdateFocusMarker();
        LogEvent("scene_started", $"connection={_connectionStatus}");
    }

    private void Update()
    {
        ClampInspectorValues();
        HandleInspectorRuntimeChanges();
        HandleKeyboardInput();
        UpdateFocusMarker();
    }

    private void OnValidate()
    {
        ClampInspectorValues();
    }

    private void OnDisable()
    {
        Shutdown("scene_disabled");
    }

    private void OnApplicationQuit()
    {
        Shutdown("application_quit");
    }

    private void TryOpenAutd()
    {
        try
        {
            var deviceObjects = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .ToArray();

            _detectedDeviceCount = deviceObjects.Length;
            if (_detectedDeviceCount == 0)
            {
                _connectionStatus = "Error: no AUTD3Device objects found";
                LogEvent("autd_connection_failed", "no AUTD3Device objects found");
                return;
            }

            if (requireExpectedDeviceCount && _detectedDeviceCount != expectedDeviceCount)
            {
                _connectionStatus = $"Error: detected {_detectedDeviceCount}/{expectedDeviceCount} AUTD3Device objects";
                LogEvent("autd_connection_failed", _connectionStatus);
                return;
            }

            var devices = deviceObjects.Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));
            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            var staticOffSent = SendStaticOff();
            _connectionStatus = staticOffSent
                ? $"Connected ({_detectedDeviceCount}/{expectedDeviceCount} devices)"
                : $"Connected ({_detectedDeviceCount}/{expectedDeviceCount} devices), Static(0) warning";
            if (staticOffSent)
            {
                _lastAutdError = string.Empty;
            }
            Debug.Log($"{SceneLabel}: AUTD TwinCAT opened. devices={_detectedDeviceCount}");
            LogEvent("autd_connected", staticOffSent ? $"devices={_detectedDeviceCount}" : $"devices={_detectedDeviceCount}; static_off_warning={_lastAutdError}");
        }
        catch (Exception e)
        {
            _autd = null;
            _outputOn = false;
            _staticGateOn = false;
            _lastAutdError = e.Message;
            _connectionStatus = $"Error: {e.Message}";
            Debug.LogWarning($"{SceneLabel}: AUTD open failed: {e.Message}");
            LogEvent("autd_connection_failed", e.Message);
        }
    }

    private void HandleKeyboardInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetOutputOff("output_off", "Esc");
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (_outputOn)
            {
                SetOutputOff("output_off", "Space");
            }
            else
            {
                SetOutputOn("Space");
            }
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SetAmplitudePreset(10.0f, "key_1");
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetAmplitudePreset(20.0f, "key_2");
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetAmplitudePreset(40.0f, "key_3");
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SetAmplitudePreset(60.0f, "key_4");
        if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) SetAmplitudePreset(80.0f, "key_5");
        if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) SetAmplitudePreset(100.0f, "key_6");

        if (Input.GetKeyDown(KeyCode.LeftArrow)) AdjustFocusX(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -10.0f : -1.0f);
        if (Input.GetKeyDown(KeyCode.RightArrow)) AdjustFocusX(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 10.0f : 1.0f);
    }

    private void SetOutputOn(string notes)
    {
        if (_autd == null)
        {
            _outputOn = false;
            LogEvent("output_on_failed", $"{notes}; AUTD not connected");
            return;
        }

        if (SendFocusWithCarrier())
        {
            _outputOn = true;
            LogEvent("output_on", notes);
        }
        else
        {
            _outputOn = false;
            LogEvent("output_on_failed", $"{notes}; {_lastAutdError}");
        }
    }

    private void SetOutputOff(string eventName, string notes)
    {
        var hadAutd = _autd != null;
        var offSent = SendStaticOff();
        _outputOn = false;
        if (!hadAutd)
        {
            LogEvent(eventName, $"{notes}; AUTD not connected");
        }
        else
        {
            LogEvent(eventName, offSent ? notes : $"{notes}; static_off_failed={_lastAutdError}");
        }
    }

    private void SetAmplitudePreset(float percent, string notes)
    {
        amplitudePercent = Mathf.Clamp(percent, 0.0f, 100.0f);
        var eventNotes = $"{notes}; preset_percent={amplitudePercent.ToString("0.###", CultureInfo.InvariantCulture)}";
        if (_outputOn && !SendFocusWithCarrier())
        {
            _outputOn = false;
            eventNotes += $"; output_disabled_after_send_failure={_lastAutdError}";
        }

        ObserveCurrentInspectorValues();
        LogEvent("amplitude_changed", eventNotes);
    }

    private void AdjustFocusX(float deltaMm)
    {
        focusXmm += deltaMm;
        var eventNotes = $"keyboard_x_delta_mm={deltaMm.ToString("0.###", CultureInfo.InvariantCulture)}";
        if (_outputOn && !SendFocusWithCarrier())
        {
            _outputOn = false;
            eventNotes += $"; output_disabled_after_send_failure={_lastAutdError}";
        }

        ObserveCurrentInspectorValues();
        LogEvent("focus_changed", eventNotes);
    }

    private void HandleInspectorRuntimeChanges()
    {
        var focusChanged = !Mathf.Approximately(focusXmm, _observedFocusXmm)
            || !Mathf.Approximately(focusYmm, _observedFocusYmm)
            || !Mathf.Approximately(focusZmm, _observedFocusZmm);
        var amplitudeChanged = !Mathf.Approximately(amplitudePercent, _observedAmplitudePercent);

        if (!focusChanged && !amplitudeChanged)
        {
            return;
        }

        var eventNotes = "Inspector";
        if (_outputOn && !SendFocusWithCarrier())
        {
            _outputOn = false;
            eventNotes += $"; output_disabled_after_send_failure={_lastAutdError}";
        }

        ObserveCurrentInspectorValues();
        if (focusChanged && amplitudeChanged)
        {
            LogEvent("focus_amplitude_changed", eventNotes);
        }
        else if (focusChanged)
        {
            LogEvent("focus_changed", eventNotes);
        }
        else
        {
            LogEvent("amplitude_changed", eventNotes);
        }
    }

    private bool SendFocusWithCarrier()
    {
        if (_autd == null)
        {
            _staticGateOn = false;
            return false;
        }

        try
        {
            var option = new FocusOption { Intensity = new EmitIntensity(FocusIntensityByte) };
            var focus = new Focus(FocusPositionMeters, option);

            lock (_autdSendLock)
            {
                _autd.Send(new Static(CarrierOnIntensity));
                _autd.Send(focus);
            }

            _staticGateOn = true;
            _lastAutdError = string.Empty;
            return true;
        }
        catch (Exception e)
        {
            _lastAutdError = e.Message;
            _connectionStatus = $"Send error: {e.Message}";
            Debug.LogWarning($"{SceneLabel}: focus send failed: {e.Message}");
            SendStaticOff();
            return false;
        }
    }

    private bool SendStaticOff()
    {
        if (_autd == null)
        {
            _staticGateOn = false;
            return false;
        }

        try
        {
            lock (_autdSendLock)
            {
                _autd.Send(new Static(0));
            }

            _staticGateOn = false;
            _lastAutdError = string.Empty;
            return true;
        }
        catch (Exception e)
        {
            _lastAutdError = e.Message;
            _connectionStatus = $"Static off send error: {e.Message}";
            Debug.LogWarning($"{SceneLabel}: Static(0) send failed: {e.Message}");
            return false;
        }
    }

    private void Shutdown(string eventName)
    {
        if (_shutdownRequested)
        {
            return;
        }

        _shutdownRequested = true;
        SetOutputOff(eventName, "shutdown");

        try
        {
            lock (_autdSendLock)
            {
                _autd?.Dispose();
                _autd = null;
            }
        }
        catch (Exception e)
        {
            _lastAutdError = e.Message;
            Debug.LogWarning($"{SceneLabel}: AUTD dispose failed: {e.Message}");
        }

        CloseLog();
    }

    private void InitializeLog()
    {
        try
        {
            var outputDir = Path.IsPathRooted(outputFolder)
                ? outputFolder
                : Path.Combine(GetProjectRootPath(), outputFolder);
            Directory.CreateDirectory(outputDir);

            _logPath = Path.Combine(outputDir, logFileName);
            var writeHeader = !File.Exists(_logPath) || new FileInfo(_logPath).Length == 0;
            _logWriter = new StreamWriter(_logPath, true, new UTF8Encoding(false));
            if (writeHeader)
            {
                _logWriter.WriteLine("timestamp,event,output_on,focus_x_mm,focus_y_mm,focus_z_mm,amplitude_percent,amplitude_internal,stimulus_type,notes");
            }

            _logWriter.Flush();
            _logStatus = $"open: {_logPath}";
        }
        catch (Exception e)
        {
            _logStatus = $"error: {e.Message}";
            Debug.LogWarning($"{SceneLabel}: log open failed: {e.Message}");
        }
    }

    private void LogEvent(string eventName, string notes)
    {
        var timestamp = TimestampForCsv();
        _lastCommandTimestamp = timestamp;
        _lastCommand = eventName;
        _lastCommandNotes = notes ?? string.Empty;

        if (_logWriter == null)
        {
            return;
        }

        try
        {
            _logWriter.WriteLine(string.Join(",",
                timestamp,
                eventName,
                _outputOn ? "true" : "false",
                FormatFloat(focusXmm),
                FormatFloat(focusYmm),
                FormatFloat(focusZmm),
                FormatFloat(amplitudePercent),
                FormatFloat(AmplitudeInternal),
                StimulusType,
                Csv(notes)));
            _logWriter.Flush();
        }
        catch (Exception e)
        {
            _logStatus = $"write error: {e.Message}";
            Debug.LogWarning($"{SceneLabel}: log write failed: {e.Message}");
        }
    }

    private void CloseLog()
    {
        try
        {
            _logWriter?.Flush();
            _logWriter?.Dispose();
            _logWriter = null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"{SceneLabel}: log close failed: {e.Message}");
        }
    }

    private void UpdateFocusMarker()
    {
        if (focusMarker != null)
        {
            focusMarker.transform.position = FocusPositionMeters;
        }
    }

    private void ClampInspectorValues()
    {
        amplitudePercent = Mathf.Clamp(amplitudePercent, 0.0f, 100.0f);
        expectedDeviceCount = Mathf.Max(1, expectedDeviceCount);
    }

    private void ObserveCurrentInspectorValues()
    {
        _observedFocusXmm = focusXmm;
        _observedFocusYmm = focusYmm;
        _observedFocusZmm = focusZmm;
        _observedAmplitudePercent = amplitudePercent;
    }

    private void OnGUI()
    {
        _statusStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            richText = true,
            wordWrap = true
        };
        _outputStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            richText = true,
            fontStyle = FontStyle.Bold
        };

        GUI.Box(new Rect(12, 12, 760, 310), GUIContent.none);
        GUI.Label(new Rect(24, 22, 736, 28), $"Output: {(_outputOn ? "<color=#ff4040>ON</color>" : "<color=#00aa00>OFF</color>")}", _outputStyle);
        GUI.Label(new Rect(24, 58, 736, 252), BuildStatusText(), _statusStyle);
    }

    private string BuildStatusText()
    {
        var builder = new StringBuilder(768);
        builder.AppendLine($"Scene: {SceneLabel}");
        builder.AppendLine($"AUTD connection status: {_connectionStatus}");
        builder.AppendLine($"Detected AUTD devices: {_detectedDeviceCount} / expected {expectedDeviceCount}");
        builder.AppendLine($"Focus x_mm, y_mm, z_mm: {FormatFloat(focusXmm)}, {FormatFloat(focusYmm)}, {FormatFloat(focusZmm)}");
        builder.AppendLine($"Amplitude: {FormatFloat(amplitudePercent)}%  internal={FormatFloat(AmplitudeInternal)}  intensity_byte={FocusIntensityByte}");
        builder.AppendLine("Stimulus: Static focus / no AM / no LM / carrier only");
        builder.AppendLine($"Carrier gate: {(_staticGateOn ? "Static(255)" : "Static(0)")}");
        builder.AppendLine($"Last command timestamp: {_lastCommandTimestamp}");
        builder.AppendLine($"Last command: {_lastCommand}  notes: {_lastCommandNotes}");
        builder.AppendLine("Safety: Space = toggle output, Esc = stop output, 1-6 = amplitude preset");
        builder.AppendLine("Focus adjust: Left/Right = x -/+1 mm, Shift+Left/Right = x -/+10 mm");
        builder.AppendLine($"Log: {_logStatus}");
        return builder.ToString();
    }

    private static string GetProjectRootPath()
    {
        var parent = Directory.GetParent(Application.dataPath);
        return parent != null ? parent.FullName : Application.dataPath;
    }

    private static string TimestampForCsv()
    {
        return DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string Csv(string value)
    {
        var safe = value ?? string.Empty;
        return $"\"{safe.Replace("\"", "\"\"")}\"";
    }
}
