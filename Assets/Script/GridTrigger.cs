// GridTrigger.cs の修正

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

public class GridTrigger : UdonSharpBehaviour
{
    [HideInInspector] public GridManager gridManager;
    [HideInInspector] public int gridIndex;

    // OnInteract() は削除します。

    // ミニチュア（コライダー）がこのグリッドマスに衝突したときに呼ばれる
    public void OnTriggerEnter(Collider other)
    {
        // 衝突したGameObjectに MiniatureBuilding スクリプトがアタッチされているかチェック
        MiniatureBuilding miniScript = other.GetComponent<MiniatureBuilding>();

        // MiniatureBuildingスクリプトがあり、かつグリッドマネージャーが有効な場合
        if (miniScript != null && gridManager != null)
        {
            int selectedType = miniScript.buildingType;

            // 建設リクエストを GridManager に送信
            gridManager.RequestBuild(gridIndex, selectedType);

            Debug.Log($"[GridTrigger] 建設リクエスト: Index {gridIndex}, Type {selectedType}");

            // 建設に使われたミニチュアを削除（必須ではありませんが、ワールドをクリーンに保つため）
            VRC.SDKBase.VRC_ObjectApi.Destroy(other.gameObject);
        }
    }
}