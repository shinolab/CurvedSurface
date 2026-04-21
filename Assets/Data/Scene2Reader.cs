// "Scene2Reader.cs" (または Scene2Manager.cs)
using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor; // Editor専用の機能を使うために追加
#endif

public class Scene2Reader : MonoBehaviour
{
    // Inspectorでシーン1と同じ ScriptableObject (MyObjectPositions) をアタッチ
    public ObjectPositionsData positionsData;

    // Inspectorでシーン2のオブジェクト12個をアタッチ
    public List<Transform> objectsToUpdate;

    // Play Mode で再生した時にも（念のため）実行されるように Start() は残しておきます
    void Start()
    {
        LoadPositions();
    }

    // ↓↓↓ この [ContextMenu] を追加 ↓↓↓
    [ContextMenu("!!! 今すぐ位置を反映 !!!")]
    public void LoadPositions()
    {
        if (positionsData == null || positionsData.positions.Count == 0)
        {
            Debug.LogWarning("ScriptableObjectにデータがありません。先にScene1で保存してください。");
            return;
        }

        if (objectsToUpdate == null || objectsToUpdate.Count == 0)
        {
            Debug.LogWarning("objectsToUpdate のリストが空です。Inspectorで設定してください。");
            return;
        }

        if (positionsData.positions.Count != objectsToUpdate.Count)
        {
            Debug.LogError($"Data count mismatch! データ({positionsData.positions.Count}) と オブジェクト({objectsToUpdate.Count}) の数が一致しません。");
            return;
        }

        Debug.Log($"Loading {positionsData.positions.Count} positions...");

        // --- ↓↓↓ 変更をUndo(取り消し)できるように登録するおまじない (重要) ↓↓↓ ---
#if UNITY_EDITOR
        // (List<Transform> を Transform[] (配列) に変換して渡します)
        Undo.RecordObjects(objectsToUpdate.ToArray(), "Apply Positions from Data");
#endif
        // --- ↑↑↑ ---

        for (int i = 0; i < objectsToUpdate.Count; i++)
        {
            if (objectsToUpdate[i] != null) // オブジェクトがNullでないか確認
            {
                objectsToUpdate[i].position = positionsData.positions[i];
            }
            else
            {
                Debug.LogWarning($"objectsToUpdate の {i} 番目がNullです。");
            }
        }

        Debug.Log("Positions loaded and applied.");
    }
}