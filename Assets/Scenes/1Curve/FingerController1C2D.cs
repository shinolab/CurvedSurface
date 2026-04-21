using UnityEngine;

public class FingerController1C2D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private AUTDController1C2D _autdController;

    [Header("Finger Objects")]
    public GameObject FingerVirtual = null;
    public GameObject FingerReal = null;

    [Header("Visual Settings")]
    // ★追加: 指モデルの表示用Z座標（触覚計算上のZとは別）
    [SerializeField] private float VisualZ = -0.125f;

    // 内部計算用
    private Vector3 _planeYZ;
    private float _fingerRadius;
    private float _delay;
    private float _halfCurveLength;
    private float _curveRadius;
    private float _curveHeightDepth;
    private bool _flagVideoConvex;

    private float _fingerPosX;

    void Start()
    {
        if (_manager == null) _manager = FindObjectOfType<Manager1C2D>();
        if (_autdController == null) _autdController = FindObjectOfType<AUTDController1C2D>();
    }

    void Update()
    {
        if (_manager == null || _autdController == null) return;

        // 1. Managerからパラメータ更新
        _planeYZ = _manager.PlaneYZ;
        _fingerRadius = _manager.FingerRadius;
        _delay = _manager.Delay;
        _halfCurveLength = _manager.HalfCurveLength;
        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _flagVideoConvex = _manager.FlagVideoConvex;

        // 2. AUTDControllerから「現在の指のX位置」だけをもらう
        _fingerPosX = _autdController.CurrentFingerX;

        // 3. 計算と表示
        if (_flagVideoConvex)
        {
            DisplayConvexFingers();
        }
        else
        {
            DisplayConcaveFingers();
        }
    }

    void DisplayConvexFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        Vector3 posCurve = FingerVirtual.transform.position;
        Vector3 posReal = FingerReal.transform.position;

        posCurve.x = _fingerPosX;
        posReal.x = _fingerPosX;

        // Real指のY: 平面+半径
        posReal.y = _planeYZ.y + _fingerRadius;
        // ★修正: Z座標をVisualZに固定
        posReal.z = VisualZ;

        // Virtual指のY: カーブ計算
        if (Mathf.Abs(_fingerPosX * _delay) <= _halfCurveLength)
        {
            float dist = Mathf.Sqrt(Mathf.Pow(_curveRadius + _fingerRadius, 2) - Mathf.Pow(_fingerPosX, 2));
            posCurve.y = _planeYZ.y - _curveRadius + _curveHeightDepth + dist;
        }
        else
        {
            posCurve.y = _planeYZ.y + _fingerRadius;
        }

        // ★修正: Z座標をVisualZに固定
        posCurve.z = VisualZ;

        FingerVirtual.transform.position = posCurve;
        FingerReal.transform.position = posReal;
    }

    void DisplayConcaveFingers()
    {
        if (FingerVirtual == null || FingerReal == null) return;

        Vector3 posCurve = FingerVirtual.transform.position;
        Vector3 posReal = FingerReal.transform.position;

        posCurve.x = _fingerPosX;
        posReal.x = _fingerPosX;

        posReal.y = _planeYZ.y + _fingerRadius;
        // ★修正
        posReal.z = VisualZ;

        if (Mathf.Abs(_fingerPosX * _delay) <= _halfCurveLength)
        {
            if (_curveRadius >= _fingerRadius)
            {
                float term = Mathf.Pow(_curveRadius - _fingerRadius, 2) - Mathf.Pow(_fingerPosX, 2);
                if (term > 0)
                    posCurve.y = _planeYZ.y + _curveRadius - _curveHeightDepth - Mathf.Sqrt(term);
                else
                    posCurve.y = _planeYZ.y + _curveRadius - _curveHeightDepth;
            }
            else
            {
                posCurve.y = _planeYZ.y + _curveRadius - _curveHeightDepth + Mathf.Sqrt(Mathf.Pow(_fingerRadius - _curveRadius, 2) - Mathf.Pow(_fingerPosX, 2));
            }
        }
        else
        {
            posCurve.y = _planeYZ.y + _fingerRadius;
        }

        // ★修正
        posCurve.z = VisualZ;

        FingerVirtual.transform.position = posCurve;
        FingerReal.transform.position = posReal;
    }
}