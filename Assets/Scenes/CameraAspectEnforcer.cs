using UnityEngine;

[ExecuteInEditMode] // エディタ上でも動作確認できるようにする
public class CameraAspectEnforcer : MonoBehaviour
{
    // 目標とするアスペクト比（16:9 = 1.7777...）
    public Vector2 targetAspect = new Vector2(16.0f, 9.0f);

    void Update()
    {
        Camera cam = GetComponent<Camera>();
        if (cam == null) return;

        float targetRatio = targetAspect.x / targetAspect.y;
        float screenRatio = (float)Screen.width / (float)Screen.height;
        float scaleHeight = screenRatio / targetRatio;

        Rect rect = cam.rect;

        if (scaleHeight < 1.0f)
        {
            // 画面が縦長すぎる場合（上下に黒帯）
            rect.width = 1.0f;
            rect.height = scaleHeight;
            rect.x = 0;
            rect.y = (1.0f - scaleHeight) / 2.0f;
        }
        else
        {
            // 画面が横長すぎる場合（左右に黒帯）← 今回のウルトラワイドはこっちになります
            float scaleWidth = 1.0f / scaleHeight;
            rect.width = scaleWidth;
            rect.height = 1.0f;
            rect.x = (1.0f - scaleWidth) / 2.0f;
            rect.y = 0;
        }

        cam.rect = rect;
    }
}