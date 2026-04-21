// "Scene1Writer.cs" (または Scene1Manager.cs)
using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR 
using UnityEditor; // Editor専用の機能を使うために追加
#endif

public class Scene1Writer : MonoBehaviour
{
    // Inspectorで ScriptableObject (MyObjectPositions) をアタッチ
    public ObjectPositionsData positionsData;

    // Inspectorでシーン1のオブジェクト12個をアタッチ
    public List<Transform> objectsToRead;

    // ↓↓↓ この1行を追加 ↓↓↓
    [ContextMenu("!!! 今すぐ位置を保存 !!!")]
    public void SavePositions()
    {
        // 念のためリストをクリア
        positionsData.ClearData();

        Debug.Log($"Saving {objectsToRead.Count} positions...");
        foreach (Transform objTransform in objectsToRead)
        {
            if (objTransform != null) // オブジェクトがnullでないか確認
            {
                positionsData.positions.Add(objTransform.position);
            }
            else
            {
                Debug.LogWarning("リスト内のオブジェクトがNullです。");
            }
        }
        Debug.Log("Positions saved.");

        // --- ↓↓↓ 以下のブロックを追加 ↓↓↓ ---
        // (エディタモードで ScriptableObject の変更を即座にファイルに保存するおまじない)
#if UNITY_EDITOR
        EditorUtility.SetDirty(positionsData);
        AssetDatabase.SaveAssets();
        Debug.Log("ScriptableObject アセットファイルに保存完了！");
#endif
        // --- ↑↑↑ 追加ここまで ---
    }

    // OnDestroy() は再生時にしか呼ばれないので、今回は使いません
    // private void OnDestroy()
    // {
    //     SavePositions();
    // }
}