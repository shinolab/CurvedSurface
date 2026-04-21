using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using UnityEngine;
using TMPro;

using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;
using static AUTD3Sharp.Units;

using Debug = UnityEngine.Debug;

public class AUTDController1C2D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod; // Method (凸/凹) 表示用
    [SerializeField] private GameObject focusVisualizer;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;

    [Header("Haptic Settings (STM)")]
    [Tooltip("振動周波数 (Hz)")]
    [Range(1, 100)] public int Frequency = 5;//15

    [Tooltip("1周あたりの点数 (滑らかさ)")]
    [Range(10, 100)] public int PointsPerCycle = 150;//50

    [Tooltip("Z軸方向の振動幅 (メートル)")]
    [Range(0.001f, 0.01f)] public float LMRadius = 0.004f;

    // --- 内部変数 ---
    private volatile float _currentFingerX;
    private volatile float _delay;
    private volatile float _halfCurveLength;
    private volatile float _curveRadius;
    private volatile float _curveHeightDepth; // 計算用として残す
    private volatile float _fingerRadius;
    private volatile float _gap;
    private volatile int _flagLM;
    private Vector3 _planeYZ;

    private float _displayStrength = 0f;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;

    public Vector3 CurrentTargetPosition { get; private set; }
    public float CurrentFingerX => _currentFingerX;

    void Awake()
    {
        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                            .OrderBy(obj => obj.ID)
                            .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            _autd.Send(new Static(255));
            Debug.Log("AUTD TwinCAT Initialized.");
        }
        catch (Exception e)
        {
            Debug.LogError($"AUTD Init Failed: {e.Message}");
        }
    }

    void Start()
    {
        if (_manager == null)
        {
            var managerObj = GameObject.Find("Manager");
            if (managerObj != null) _manager = managerObj.GetComponent<Manager1C2D>();
        }

        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));
    }

    void Update()
    {
        if (_manager == null) return;

        // パラメータ取得
        _delay = _manager.Delay;
        _halfCurveLength = _manager.HalfCurveLength;
        _curveRadius = _manager.CurveRadius;
        _fingerRadius = _manager.FingerRadius;
        _planeYZ = _manager.PlaneYZ;
        _flagLM = _manager.FlagLM;
        _gap = _manager.Gap;
        _curveHeightDepth = _manager.CurveHeightDepth;

        // 指位置更新
        float ratioX = Input.mousePosition.x / Screen.width;
        float centeredRatio = ratioX - 0.5f;
        float rawFingerX = centeredRatio * touchFrameWidth;

        _currentFingerX = rawFingerX + _gap;

        UpdateDisplayText();
    }

    private void HapticLoop(CancellationToken token)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        double nextUpdateTime = 0.0;

        while (!token.IsCancellationRequested && _autd != null)
        {
            int freq = (Frequency > 0) ? Frequency : 1;
            int points = (PointsPerCycle > 0) ? PointsPerCycle : 10;
            double updateIntervalMs = 1000.0 / (freq * points);

            double currentTimeMs = stopwatch.Elapsed.TotalMilliseconds;
            if (currentTimeMs < nextUpdateTime)
            {
                Thread.SpinWait(100);
                continue;
            }
            nextUpdateTime += updateIntervalMs;
            if (currentTimeMs > nextUpdateTime + 20) nextUpdateTime = currentTimeMs + updateIntervalMs;

            float fX = _currentFingerX;

            double t = currentTimeMs / 1000.0;
            float theta = (float)(2.0 * Math.PI * freq * t);
            float lmOffsetZ = LMRadius * Mathf.Sin(theta);

            Vector3 targetPos = Vector3.zero;
            float amp = 1.0f;

            float delay = _delay;
            float halfLen = _halfCurveLength;
            float fRad = _fingerRadius;
            float cRad = _curveRadius;
            Vector3 planeYZ = _planeYZ;
            int mode = _flagLM;

            if (Mathf.Abs(fX * delay) <= halfLen)
            {
                float fXLoop = fX;
                float focusX = delay * fXLoop;

                float term = Mathf.Pow(fXLoop * Mathf.Abs(delay - 1.0f), 2);
                float root = Mathf.Sqrt(Mathf.Pow(fRad, 2) - term);
                if (float.IsNaN(root)) root = 0;
                float focusY = fRad - root;

                targetPos = new Vector3(focusX, focusY, 0) + planeYZ;
                CurrentTargetPosition = targetPos;

                if (mode == 1 || mode == 2 || mode == 4 || mode == 5)
                {
                    float strengthVal = CalculateStrength(mode, fXLoop, delay, cRad, halfLen, focusX);
                    amp = strengthVal;
                    _displayStrength = strengthVal;
                }
                else
                {
                    amp = 1.0f;
                    _displayStrength = 0f;
                }
            }
            else
            {
                targetPos = new Vector3(fX, planeYZ.y + fRad, 0) + new Vector3(0, 0, planeYZ.z);
                CurrentTargetPosition = targetPos;
                amp = 0.0f;
                _displayStrength = 0f;
            }

            Vector3 finalPos = targetPos + new Vector3(0, 0, lmOffsetZ);

            if (amp > 0)
            {
                _autd.Send(new Static(255));
                var option = new FocusOption { Intensity = new EmitIntensity((byte)(amp * 255)) };
                _autd.Send(new Focus(finalPos, option));
            }
            else
            {
                _autd.Send(new Static(0));
            }
        }
    }

    private float CalculateStrength(int mode, float fingerX, float delay, float curveRad, float halfLen, float focusX)
    {
        bool isConvex = (mode == 1 || mode == 2);
        float sqVal = Mathf.Pow(curveRad, 2) - Mathf.Pow(focusX, 2);
        if (sqVal < 0) sqVal = 0;
        float phiRad = Mathf.Atan2(Mathf.Sqrt(sqVal), focusX);

        float phiPlane = 0f;
        if (Mathf.Pow(curveRad, 2) > Mathf.Pow(halfLen, 2))
        {
            phiPlane = Mathf.Atan2(Mathf.Sqrt(Mathf.Pow(curveRad, 2) - Mathf.Pow(halfLen, 2)), halfLen);
        }

        float denominator = (Mathf.PI / 2.0f) - phiPlane;
        if (denominator == 0) denominator = 0.0001f;
        float phiNew = (phiRad - phiPlane) * (Mathf.PI / 2.0f) / denominator;

        float phiNewNormalized = 0f;

        if (isConvex)
        {
            if (phiNew <= (Mathf.PI / 2.0f))
                phiNewNormalized = 2 * phiNew / Mathf.PI;
            else
                phiNewNormalized = -(2 * phiNew / Mathf.PI) + 2;
        }
        else
        {
            if (phiNew <= (Mathf.PI / 2.0f))
                phiNewNormalized = -(2 * phiNew / Mathf.PI) + 1;
            else
                phiNewNormalized = 2 * phiNew / Mathf.PI - 1;
        }
        return Mathf.Pow(Mathf.Abs(phiNewNormalized), 0.5f);
    }

    private void UpdateDisplayText()
    {
        // Method 表示 (英語)
        if (textMethod != null)
        {
            string strVal = (_displayStrength * 100).ToString("F0");
            switch (_flagLM)
            {
                case 0: textMethod.text = "Position (Convex)"; break;
                case 1: textMethod.text = $"Strength (Convex): {strVal}%"; break;
                case 2: textMethod.text = $"Pos + Str (Convex): {strVal}%"; break;
                case 3: textMethod.text = "Position (Concave)"; break;
                case 4: textMethod.text = $"Strength (Concave): {strVal}%"; break;
                case 5: textMethod.text = $"Pos + Str (Concave): {strVal}%"; break;
            }
        }

        if (focusVisualizer != null)
        {
            focusVisualizer.transform.position = CurrentTargetPosition;
        }
    }

    private void OnApplicationQuit()
    {
        _cts?.Cancel();
        _autd?.Dispose();
    }
}