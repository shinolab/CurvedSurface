using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics; // Stopwatch用
using UnityEngine;
using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;
using static AUTD3Sharp.Units;

// Debugの曖昧さ回避
using Debug = UnityEngine.Debug;

public class FixedLM : MonoBehaviour
{
    [Header("Hardware Settings")]
    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;

    [Header("Haptic Settings")]
    // ★変更: ご指定のデフォルト値 (y=0.32)
    public Vector3 TargetPosition = new Vector3(0f, 0.32f, 0.0f);

    // 撫でる幅（半径/片振幅）
    [Range(0.001f, 0.02f)]
    public float LMRadius = 0.006f;

    [Header("LM Frequency & Quality")]
    [Tooltip("周波数 (Hz)")]
    [Range(1, 100)]
    public int LMFreq = 15;

    // ★追加: 1周あたり何点で描画するか
    // TwinCATが2ms(500Hz)設定の場合、15Hzなら 500/15 = 33点が上限の目安です。
    // 1ms(1000Hz)設定なら 66点までいけます。
    [Tooltip("1周を何個の点で構成するか (滑らかさ)")]
    [Range(10, 100)]
    public int PointsPerCycle = 50;

    [Header("Visualizer")]
    public GameObject LMPlane = null;

    // 内部フラグ
    private bool _isLinear = true; // true=Linear(Z軸), false=Circular

    // 角度調整
    private float _phiRad = 0f;
    private int _phiAngle = 0;

    // スレッド制御
    private Task _hapticTask;
    private CancellationTokenSource _cts;

    void Awake()
    {
        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                            .OrderBy(obj => obj.ID)
                            .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            _autd.Send(new Static()); // 出力常時ON

            Debug.Log("AUTD TwinCAT Initialized (High Precision Mode).");
        }
        catch (Exception e)
        {
            Debug.LogError($"AUTD Init Failed: {e.Message}");
        }
    }

    void Start()
    {
        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoopHighPrecision(_cts.Token));
    }

    void Update()
    {
        // キー操作
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Keypad4))
        {
            _phiAngle = (_phiAngle + 5) % 180;
            UpdateAngle();
        }
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Keypad6))
        {
            _phiAngle -= 5;
            if (_phiAngle < 0) _phiAngle = 180;
            UpdateAngle();
        }

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            _isLinear = true;
            Debug.Log("Mode: Linear LM (Z-Axis Vibration)");
        }
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            _isLinear = false;
            Debug.Log("Mode: Circular LM");
        }

        if (LMPlane != null)
        {
            LMPlane.transform.rotation = Quaternion.Euler(0.0f, 0.0f, _phiAngle - 90);
            LMPlane.transform.localScale = new Vector3(LMRadius * 2, 0.001f, LMRadius * 2);
        }
    }

    private void UpdateAngle()
    {
        _phiRad = _phiAngle * Mathf.Deg2Rad;
    }

    // --- 高精度触覚ループ ---
    private async Task HapticLoopHighPrecision(CancellationToken token)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        double nextUpdateTime = 0.0;

        while (!token.IsCancellationRequested && _autd != null)
        {
            // パラメータの安全な取得
            float freq = (LMFreq > 0) ? LMFreq : 1;
            int points = (PointsPerCycle > 0) ? PointsPerCycle : 10;

            // ★ここで「1点の更新に必要な時間(ms)」を逆算します
            // 例: 15Hz, 50点 -> 1周66.6ms -> 1点あたり 1.33ms
            double updateIntervalMs = 1000.0 / (freq * points);

            // 現在時間
            double currentTimeMs = stopwatch.Elapsed.TotalMilliseconds;

            // まだ更新時間でなければ待つ
            if (currentTimeMs < nextUpdateTime)
            {
                // ここが SpinWait(100) = 「100回だけ足踏みしてまた時計を見る」
                // 時間調整ではなく、CPU負荷軽減のためのおまじないです。
                Thread.SpinWait(100);
                continue;
            }

            // 次の更新時間を設定
            nextUpdateTime += updateIntervalMs;

            // 遅れ補正
            if (currentTimeMs > nextUpdateTime + 20)
                nextUpdateTime = currentTimeMs + updateIntervalMs;


            // --- 座標計算 ---

            // 位相計算: 現在時間から計算することで、点数が変わっても速度（周波数）は一定に保たれます
            double t = currentTimeMs / 1000.0;
            float theta = (float)(2.0 * Math.PI * freq * t);

            Vector3 offsetPos = Vector3.zero;

            if (_isLinear)
            {
                // Z軸振動
                float z = Mathf.Sin(theta) * LMRadius;
                offsetPos = new Vector3(0.0f, 0.0f, z);
            }
            else
            {
                // 円運動
                offsetPos = new Vector3(LMRadius, 0.0f, 0.0f) * Mathf.Cos(theta) * Mathf.Sin(_phiRad) +
                            new Vector3(0.0f, -LMRadius, 0.0f) * Mathf.Cos(theta) * Mathf.Cos(_phiRad) +
                            new Vector3(0.0f, 0.0f, LMRadius) * Mathf.Sin(theta);
            }

            Vector3 finalPos = TargetPosition + offsetPos;

            // 送信
            _autd.Send(new Focus(pos: finalPos, option: new FocusOption()));
        }
    }

    private void OnApplicationQuit()
    {
        _cts?.Cancel();
        _autd?.Dispose();
    }
}