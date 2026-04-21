using UnityEngine;
using TMPro; // TextMeshProを使う

public class LogMenu : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI m_textUI = null; // TextMeshProに変更

    private string queuedText = "";

    // ★追加: ログの最大文字数（これを超えたら古いログを消す）
    private const int MAX_CHARS = 5000;

    private void Awake()
    {
        Application.logMessageReceived += OnLogMessage;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLogMessage;
    }

    private void Update()
    {
        if (!string.IsNullOrEmpty(queuedText) && m_textUI != null)
        {
            m_textUI.text += queuedText;
            queuedText = "";

            // ★追加: 文字数が多すぎたら古い部分をカット
            if (m_textUI.text.Length > MAX_CHARS)
            {
                m_textUI.text = m_textUI.text.Substring(m_textUI.text.Length - MAX_CHARS);
            }
        }
    }

    private void OnLogMessage(string i_logText, string i_stackTrace, LogType i_type)
    {
        if (string.IsNullOrEmpty(i_logText)) return;

        string color = "black";
        switch (i_type)
        {
            case LogType.Error:
            case LogType.Assert:
            case LogType.Exception:
                color = "red";
                // エラーの時はスタックトレース（発生場所）も出す
                i_logText += "\n" + i_stackTrace;
                break;
            case LogType.Warning:
                color = "yellow";
                break;
            default:
                color = "white"; // 背景が暗いことが多いので白推奨
                break;
        }

        // HTMLタグで色付け
        string formattedMsg = $"<color={color}>{i_logText}</color>\n";

        queuedText += formattedMsg;
    }
}