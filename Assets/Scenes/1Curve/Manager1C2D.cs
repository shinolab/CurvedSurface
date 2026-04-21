using UnityEngine;
using TMPro; // Unity 2022推奨: TextMeshProを使用

public class Manager1C2D : MonoBehaviour
{
    // プロパティ群 (外部からは取得のみ、設定は内部から)
    public float Delay { get; private set; }
    public float HalfCurveLength { get; private set; }
    public float HalfExploreLength { get; private set; }

    // 初期値設定
    public float FingerRadius { get; private set; } = 0.0075f;
    public Vector3 PlaneYZ { get; private set; } = new Vector3(0f, 0.315f, -0.095f); // y=0.115f, z=0.052f

    public float CurveRadius { get; private set; }
    public float CurveHeightDepth { get; private set; }

    // 0:Pos(Convex), 1:Str(Convex), 2:Pos+Str(Convex), 3:Pos(Concave), 4:Str(Concave), 5:Pos+Str(Concave)
    public int FlagLM { get; private set; } = 0;

    public bool FlagConvex { get; private set; } = true; // false -> Concave
    public bool FlagVideoConvex { get; private set; } = true; // For video

    // Unity 2022推奨: TextMeshProUGUIに変更
    // Inspectorで Hierarchy上の TextMeshPro オブジェクトをアサインしてください
    [Header("UI References")]
    [SerializeField]
    public TextMeshProUGUI textRadius;

    // ★追加: Depth表示用のテキスト
    [SerializeField]
    public TextMeshProUGUI textDepth;

    public float Gap { get; private set; } = -0.008f;

    void Start()
    {
        CurveRadius = 0.035f;
        CurveHeightDepth = 0.005f;

        CalcRadiusDelay();
        UpdateRadiusText();
        UpdateDepthText(); // ★追加: 初期表示更新
    }

    void Update()
    {
        // Change Curve Presentation Method (Key: 0)
        if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
        {
            switch (FlagLM)
            {
                case 0: FlagLM = 1; break;
                case 1: FlagLM = 2; break;
                case 2: // Switch to Concave
                    FlagLM = 3;
                    CalcRadiusDelay();
                    FlagConvex = false;
                    VideoConvexReverse();
                    break;
                case 3: FlagLM = 4; break;
                case 4: FlagLM = 5; break;
                case 5: // Switch to Convex
                    FlagLM = 0;
                    CalcRadiusDelay();
                    FlagConvex = true;
                    VideoConvexReverse();
                    break;
            }
            // ★追加: モードが変わったら Height/Depth の表記が変わる可能性があるため更新
            UpdateDepthText();
        }

        // Change Convex and Concave (Key: 1)
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            VideoConvexReverse();
        }

        // Change Depth (Up/Down Arrows)
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            CurveHeightDepth += 0.002f;
            CalcRadiusDelay();
            Debug.Log($"Depth: {(CurveHeightDepth * 1000):F0} mm");
            UpdateDepthText(); // ★追加: 表示更新
        }
        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            if (CurveHeightDepth > 0)
            {
                CurveHeightDepth -= 0.002f;
                CalcRadiusDelay();
                Debug.Log($"Depth: {(CurveHeightDepth * 1000):F0} mm");
                UpdateDepthText(); // ★追加: 表示更新
            }
            else
            {
                Debug.Log("Depth: 0 mm!!");
            }
        }

        // Change Radius (Right/Left Arrows)
        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            CurveRadius += 0.002f;
            CalcRadiusDelay();
            UpdateRadiusText();
        }
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if (CurveRadius > 0)
            {
                CurveRadius -= 0.002f;
                CalcRadiusDelay();
                UpdateRadiusText();
            }
            else
            {
                if (textRadius != null) textRadius.text = "Radius: 0 mm!!";
            }
        }
    }

    // テキスト更新用のヘルパー関数
    private void UpdateRadiusText()
    {
        if (textRadius != null)
        {
            textRadius.text = $"Radius: {(CurveRadius * 1000):F0} mm";
        }
    }

    // ★追加: Depthテキスト更新用のヘルパー関数
    private void UpdateDepthText()
    {
        if (textDepth != null)
        {
            float valMM = CurveHeightDepth * 1000f;
            // 凸(FlagLM 0~2)なら Height、凹(FlagLM 3~5)なら Depth と表示
            if (FlagLM <= 2)
            {
                textDepth.text = $"Height: {valMM:F0} mm";
            }
            else
            {
                textDepth.text = $"Depth: {valMM:F0} mm";
            }
        }
    }

    private void CalcRadiusDelay()
    {
        // 平方根の中身が負にならないようにチェック
        float rootTerm = 2 * CurveRadius * CurveHeightDepth - Mathf.Pow(CurveHeightDepth, 2);
        if (rootTerm > 0)
        {
            HalfCurveLength = Mathf.Sqrt(rootTerm);
        }
        else
        {
            HalfCurveLength = 0;
            // 計算誤差でわずかに負になる場合もあるため、明らかなエラー時のみログを出すなど調整しても良い
            // Debug.Log("halfCurveLength calculation skipped (term <= 0)");
        }

        switch (FlagLM)
        {
            case 0: // Convex
            case 1:
            case 2:
                // FingerRadiusが負でない限りここは基本的に安全
                Delay = CurveRadius / (CurveRadius + FingerRadius);
                break;

            case 3: // Concave (Convene)
            case 4:
            case 5:
                // 【ゼロ除算対策】
                // curveRadius と fingerRadius が等しい場合に無限大になるのを防ぐ
                float denominator = Mathf.Abs(CurveRadius - FingerRadius);
                if (denominator < 0.0001f) denominator = 0.0001f; // 最小値を保証

                Delay = CurveRadius / denominator;
                break;
        }
    }

    private void VideoConvexReverse()
    {
        FlagVideoConvex = !FlagVideoConvex;
    }
}