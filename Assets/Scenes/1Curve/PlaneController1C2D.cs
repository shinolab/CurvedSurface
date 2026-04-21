using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
// [RequireComponent(typeof(MeshCollider))]

public class PlaneController1C2D : MonoBehaviour
{
    // yŒø—¦‰»zInspector‚©‚çİ’è
    [SerializeField] private Manager1C2D _manager;

    // yƒƒ‚ƒŠ‘ÎôzMeshÄ—˜—p
    private Mesh _mesh;

    float delay;
    float previousDelay = 0f;

    float halfCurveLength;
    float previousCurveLength;

    Vector3 planeYZ;

    float width = 0.004f;
    float length = 0.25f;

    Color colorPlane = new Color(0.3176471f, 1f, 0.3058824f, 1f); // RGBA

    void Start()
    {
        // yŒø—¦‰»z•ÛŒ¯‚Ì©“®ŒŸõ
        if (_manager == null)
        {
            GameObject managerObj = GameObject.Find("Manager");
            if (managerObj != null)
                _manager = managerObj.GetComponent<Manager1C2D>();
        }

        if (_manager != null)
        {
            planeYZ = _manager.PlaneYZ;
            delay = _manager.Delay;
            halfCurveLength = _manager.HalfCurveLength;
        }

        // yƒƒ‚ƒŠ‘ÎôzMesh‰Šú‰»
        var mf = GetComponent<MeshFilter>();
        if (mf.sharedMesh == null)
        {
            _mesh = new Mesh();
            _mesh.name = "PlaneMesh";
            _mesh.MarkDynamic();
            mf.sharedMesh = _mesh;
        }
        else
        {
            _mesh = mf.sharedMesh;
            _mesh.MarkDynamic();
        }

        // ‰Šú•`‰æ
        GetComponent<MeshRenderer>().material.color = colorPlane;
    }

    void Update()
    {
        if (_manager == null) return;

        delay = _manager.Delay;
        halfCurveLength = _manager.HalfCurveLength;

        // ’l•ÏX‚Ì‚İÄŒvZ
        if ((previousDelay != delay) || (previousCurveLength != halfCurveLength))
        {
            DetectPlane();
            previousDelay = delay;
            previousCurveLength = halfCurveLength;
        }
    }

    private void DetectPlane()
    {
        // ’¸“_‚Ì”z—ñ
        var vertices = new Vector3[8];
        // OŠpŒ`‚Ì”z—ñ
        var tri = new int[12];

        // -Z(+X) side
        vertices[0] = new Vector3(halfCurveLength, 0, -0.001f) + planeYZ;
        vertices[1] = new Vector3(halfCurveLength + length, 0, -0.001f) + planeYZ;
        vertices[2] = new Vector3(halfCurveLength, -width, -0.001f) + planeYZ;
        vertices[3] = new Vector3(halfCurveLength + length, -width, -0.001f) + planeYZ;

        tri[0] = 0; tri[1] = 1; tri[2] = 2;
        tri[3] = 2; tri[4] = 1; tri[5] = 3;

        // -Z(-X) side
        vertices[4] = new Vector3(-halfCurveLength - length, 0, -0.001f) + planeYZ;
        vertices[5] = new Vector3(-halfCurveLength, 0, -0.001f) + planeYZ;
        vertices[6] = new Vector3(-halfCurveLength - length, -width, -0.001f) + planeYZ;
        vertices[7] = new Vector3(-halfCurveLength, -width, -0.001f) + planeYZ;

        tri[6] = 6; tri[7] = 4; tri[8] = 5;
        tri[9] = 6; tri[10] = 5; tri[11] = 7;

        // yƒƒ‚ƒŠ‘Îôznew Mesh() ‚ğ‚â‚ß‚ÄŠù‘¶ƒƒbƒVƒ…‚ğXV
        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.triangles = tri;

        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        // MeshCollider‚ğXV‚µ‚½‚¢ê‡‚Ì‚İAˆÈ‰º‚ğ—LŒø‚É‚·‚éid‚¢‚Ì‚Å’ˆÓj
        /*
        var mc = GetComponent<MeshCollider>();
        if (mc != null) mc.sharedMesh = _mesh;
        */
    }
}