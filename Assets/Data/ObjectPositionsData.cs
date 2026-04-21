using UnityEngine;
using System.Collections.Generic;

// "Assets" メニューから "Create > Data > Object Positions Data" でアセットを作成できるようにする
[CreateAssetMenu(fileName = "ObjectPositionsData", menuName = "Data/Object Positions Data")]
public class ObjectPositionsData : ScriptableObject
{
    // 12個のオブジェクトの位置を保存するリスト
    public List<Vector3> positions = new List<Vector3>();

    // データをリセットするメソッド（任意）
    public void ClearData()
    {
        positions.Clear();
    }
}
