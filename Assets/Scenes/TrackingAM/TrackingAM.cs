using System;

using System.Linq;

using UnityEngine;

using AUTD3Sharp;

using AUTD3Sharp.Gain;

using AUTD3Sharp.Modulation;

using static AUTD3Sharp.Units;



public class TrackingAM: MonoBehaviour

{

    [Header("Touch Frame Settings")]

    // ここにタッチスクリーンの物理的な有効幅(メートル)を入力

    // 以前のコードの計算 (Length / 0.3465f) から、約0.3465mであると想定

    [SerializeField] private float touchFrameWidth = 0.3465f;



    [Header("Focus Position Settings")]

    // 指の高さ（Y軸）。お椀の底(0,0,0)からの高さ

    [SerializeField] private float fixedY = 0.32f;



    // 奥行き（Z軸）。微調整用

    [Range(-0.1f, 0.1f)]

    [SerializeField] private float fixedZ = -0.095f;



    [Header("Debug")]

    public GameObject? FingerVisualizer;



    private Controller<AUTD3Sharp.Link.TwinCAT>? _autd;

    private Vector3 _targetPos;



    void Awake()

    {

        // AUTD初期化

        try

        {

            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)

                            .OrderBy(obj => obj.ID)

                            .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));



            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());

            _autd.Send(new Sine(freq: 150 * Hz, option: new SineOption()));

        }

        catch (Exception e)

        {

            Debug.LogError($"AUTD Init Failed: {e.Message}");

        }

    }



    void Update()

    {

        if (_autd == null) return;



        // 1. 画面上のマウス位置の「割合」を取得 (0.0 〜 1.0)

        // Screen.widthで割ることで、解像度が1920でも4Kでも自動対応します

        float ratioX = Input.mousePosition.x / Screen.width;



        // 2. 中心を0とするために -0.5 する (-0.5 〜 +0.5)

        float centeredRatio = ratioX - 0.5f;



        // 3. 割合に「タッチフレームの物理幅」を掛けて、現実の座標(m)にする

        // 例: 右端(0.5) * 0.3465 = 0.17325m (中心から右に17.3cm)

        float worldX = centeredRatio * touchFrameWidth;



        // 4. ターゲット座標決定

        _targetPos = new Vector3(worldX, fixedY, fixedZ);



        // デバッグ表示

        if (FingerVisualizer != null)

        {

            FingerVisualizer.transform.position = _targetPos;

        }



        // AUTD送信

        _autd.Send(new Focus(pos: _targetPos, option: new FocusOption()));



        // 値の確認用ログ（完成したら消してください）

        // Debug.Log($"MouseX: {Input.mousePosition.x} / Width: {Screen.width} = Ratio: {ratioX:F3} -> WorldX: {worldX:F4}");

    }



    void OnApplicationQuit()

    {

        _autd?.Dispose();

    }

}