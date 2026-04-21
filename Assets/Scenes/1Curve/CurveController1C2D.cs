using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
// [RequireComponent(typeof(MeshCollider))] // 必要であれば外してください（動的にMeshColliderを更新するのは負荷が高いため注意）

public class CurveController1C2D : MonoBehaviour
{
    // 【効率化】Inspectorから設定できるようにする
    [SerializeField] private Manager1C2D _manager;

    // 【メモリ対策】Meshを使い回すためのメンバ変数
    private Mesh _mesh;

    Vector3 planeYZ;

    float delay;
    float halfCurveLength;
    float curveHeightDepth;
    float curveRadius;

    // flag
    int flagLM = 0;   // 0 -> Position(pink), 1 -> Strength(blue), 2 ->Position+Strength(purple)
    bool flagVideoConvex = true;

    // Width of Curve
    float width = 0.004f;

    // for discover change
    float previousDelay = 0f;
    float previousCurveHeightDepth = 0f;
    bool previousFlagVideoConvex = true;

    // Mesh Data
    private Vector3[] vertices;
    private int[] triangles;
    Vector3 pos;

    // Drawing parameters
    int reverseAngle = 0;
    int startAngle = 0;
    int areaAngle = 0;
    int quality = 100;

    void Start()
    {
        // 【効率化】もしInspectorで設定し忘れていたら自動検索（保険）
        if (_manager == null)
        {
            GameObject managerObj = GameObject.Find("Manager");
            if (managerObj != null)
                _manager = managerObj.GetComponent<Manager1C2D>();
        }

        // 初期値取得
        if (_manager != null)
        {
            planeYZ = _manager.PlaneYZ;
            delay = _manager.Delay;
            halfCurveLength = _manager.HalfCurveLength;
            curveHeightDepth = _manager.CurveHeightDepth;
            curveRadius = _manager.CurveRadius;
        }

        // 【メモリ対策】Meshの初期化（ここでは作成のみ、中身は空）
        var mf = GetComponent<MeshFilter>();
        if (mf.sharedMesh == null)
        {
            _mesh = new Mesh();
            _mesh.name = "CurveMesh";
            // 動的に書き換えるためMarkDynamicを推奨
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;
        }
        else
        {
            _mesh = mf.sharedMesh;
            _mesh.MarkDynamic();
        }
    }

    void Update()
    {
        if (_manager == null) return;

        // プロパティ経由で取得
        delay = _manager.Delay;
        halfCurveLength = _manager.HalfCurveLength;
        curveHeightDepth = _manager.CurveHeightDepth;
        curveRadius = _manager.CurveRadius;
        flagLM = _manager.FlagLM;
        flagVideoConvex = _manager.FlagVideoConvex;

        // 値が変わった時だけメッシュ更新
        if ((previousDelay != delay) || (previousCurveHeightDepth != curveHeightDepth) || (previousFlagVideoConvex != flagVideoConvex))
        {
            if (flagVideoConvex)
            {
                CreateConvex();
            }
            else
            {
                CreateConvene();
            }

            previousDelay = delay;
            previousCurveHeightDepth = curveHeightDepth;
            previousFlagVideoConvex = flagVideoConvex;
        }

        ChangeColors();
    }

    private void ChangeColors()
    {
        var renderer = GetComponent<MeshRenderer>();
        switch (flagLM)
        {
            case 0: // Position
            case 3:
                renderer.material.color = new Color32(255, 162, 162, 255); // pink
                break;
            case 1: // Strength
            case 4:
                renderer.material.color = new Color32(162, 190, 255, 255); // blue
                break;
            case 2: // Position+Strength
            case 5:
                renderer.material.color = new Color32(205, 134, 255, 255); // purple
                break;
        }
    }

    private void CreateConvex()
    {
        // 安全策: ゼロ除算等の回避
        if (halfCurveLength <= 0) return;

        startAngle = (int)(Mathf.Atan2(Mathf.Abs(curveRadius - curveHeightDepth), halfCurveLength) * Mathf.Rad2Deg);
        areaAngle = 180 - 2 * startAngle;

        // Make Parameters
        List<Vector3> vertList = new List<Vector3>();
        List<int> triList = new List<int>();

        // Cylinder
        float th, v1, v2;
        int max = quality * areaAngle / 180;
        if (max < 1) max = 1; // 安全策

        for (int i = 0; i <= max; i++)
        {
            th = i * areaAngle / (float)max + startAngle;
            v1 = Mathf.Sin(th * Mathf.Deg2Rad);
            v2 = Mathf.Cos(th * Mathf.Deg2Rad);
            vertList.Add(new Vector3(v2 * (curveRadius - width), v1 * (curveRadius - width), 0) + planeYZ);
            vertList.Add(new Vector3(v2 * curveRadius, v1 * curveRadius, 0) + planeYZ);

            if (i <= max - 1)
            {
                int baseIdx = 2 * i;
                triList.Add(baseIdx); triList.Add(baseIdx + 3); triList.Add(baseIdx + 1);
                triList.Add(baseIdx); triList.Add(baseIdx + 2); triList.Add(baseIdx + 3);
            }
        }

        vertices = vertList.ToArray();
        triangles = triList.ToArray();

        // 【メモリ対策】new Mesh() をやめて Clear() して再利用
        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.triangles = triangles;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        // Position adjustment
        pos = this.transform.position;
        pos.y = curveHeightDepth - curveRadius;
        this.transform.position = pos;
    }

    private void CreateConvene()
    {
        // 安全策
        if (halfCurveLength <= 0) return;

        reverseAngle = (int)(Mathf.Atan2(Mathf.Abs(curveRadius - curveHeightDepth), halfCurveLength) * Mathf.Rad2Deg);
        startAngle = 180 + reverseAngle;
        areaAngle = 180 - 2 * reverseAngle;

        List<Vector3> vertList = new List<Vector3>();
        List<int> triList = new List<int>();

        float th, v1, v2;
        int max = quality * areaAngle / 180;
        if (max < 1) max = 1;

        for (int i = 0; i <= max; i++)
        {
            th = i * areaAngle / (float)max + startAngle;
            v1 = Mathf.Sin(th * Mathf.Deg2Rad);
            v2 = Mathf.Cos(th * Mathf.Deg2Rad);
            vertList.Add(new Vector3(v2 * curveRadius, v1 * curveRadius, 0) + planeYZ);
            vertList.Add(new Vector3(v2 * (curveRadius + width), v1 * (curveRadius + width), 0) + planeYZ);

            if (i <= max - 1)
            {
                int baseIdx = 2 * i;
                triList.Add(baseIdx + 3); triList.Add(baseIdx + 1); triList.Add(baseIdx);
                triList.Add(baseIdx + 3); triList.Add(baseIdx); triList.Add(baseIdx + 2);
            }
        }

        vertices = vertList.ToArray();
        triangles = triList.ToArray();

        // 【メモリ対策】再利用
        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.triangles = triangles;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        // Position adjustment
        pos = this.transform.position;
        pos.y = curveRadius - curveHeightDepth;
        this.transform.position = pos;
    }
}