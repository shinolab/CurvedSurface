using System;
using System.Linq;
using System.Net;
using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;
using UnityEngine;
using static AUTD3Sharp.Units;

#nullable enable

public class Simple12AUTDs_GainSTM : MonoBehaviour
{
    private AUTD3Sharp.Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    public GameObject? Target = null;

    private void Awake()
    {
        try
        {
            _autd = Controller.Open(
                    FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID).Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation)),
                    new AUTD3Sharp.Link.TwinCAT()
                );
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError(ex);
            UnityEngine.Debug.LogError("Failed to open TwinCAT link. Ensure TwinCAT is running in Run/Config mode and the network adapter is configured.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_STANDALONE
            UnityEngine.Application.Quit();
#endif
            return;
        }

        if (Target == null) return;

        var center = Target.transform.position;
        const int pointNum = 200;

        // --- 修正点 1: mm をやめてメートル単位 0.03f に修正 ---
        const float radius = 0.03f; // 30mm

        var gains = Enumerable.Range(0, pointNum).Select(i =>
        {
            var theta = 2.0f * MathF.PI * i / pointNum;

            var circleOffset = new UnityEngine.Vector3(MathF.Cos(theta),0 , MathF.Sin(theta));
            var focusPos = center + radius * circleOffset;

            // --- 修正点 2: (Gain) という不要なキャストを削除 ---
            // Focus は Gain の一種なので、そのまま返せばOK
            return new Focus(
                pos: focusPos,
                option: new FocusOption()
            );
        });

        var stm = new GainSTM(
            gains: gains,
            config: 1.0f * Hz,
            option: new GainSTMOption
            {
                Mode = GainSTMMode.PhaseIntensityFull
            }
        );

        _autd!.Send(stm);
    }

    private void Update()
    {
        // GainSTMが動作中は、Updateでの処理は不要
    }

    private void OnApplicationQuit()
    {
        _autd?.Dispose();
    }
}

#nullable restore