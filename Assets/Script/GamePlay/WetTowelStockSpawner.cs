using UnityEngine;
using DG.Tweening;

public class WetTowelStockSpawner : MonoBehaviour
{
    // 数値設定は GameBalance にまとめた（Inspectorには置かない）
    private GameBalance Balance => GameBalance.Instance;

    [SerializeField] private GameObject wetTowelPrefab; // 生成するおしぼりのプレハブ
    [SerializeField] private Transform spawnParent; // 生成先

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    private GameObject _currentDraggedObject;
    private DraggableItem _currentDraggableItem;

    // ストック部分でドラッグが開始された瞬間（GameCursor から呼ぶ。worldPos はカーソルのワールド位置）
    // 生成したおしぼりを返す。プレイ中でなければ生成せず null を返す。
    public DraggableItem BeginDragAt(Vector3 worldPos)
    {
        if (wetTowelPrefab == null)
        {
            if (showDebugLog)
                Debug.LogError($"[{gameObject.name}] WetTowel Prefab が設定されていません。");
            return null;
        }
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            return null;

        // カーソルのワールド位置に、Z軸を手前にずらして生成
        Vector3 spawnPos = new Vector3(worldPos.x, worldPos.y, transform.position.z + Balance.spawnZOffset);

        _currentDraggedObject = Instantiate(wetTowelPrefab, spawnPos, Quaternion.identity, spawnParent);
        _currentDraggableItem = _currentDraggedObject.GetComponent<DraggableItem>();

        if (_currentDraggableItem != null)
        {
            // 出現演出
            _currentDraggedObject.transform.localScale = Vector3.zero;
            _currentDraggedObject.transform.DOScale(0.5f, 0.2f).SetEase(Ease.OutBack);

            _currentDraggableItem.SetSpawnedFromStock(true, transform.position); // ストック生成フラグ・戻り座標を設定

            _currentDraggableItem.BeginDragAt(worldPos); // おしぼり側のドラッグ開始処理

            if (showDebugLog)
                Debug.Log($"<color=cyan>【ストックドラッグ開始】</color> おしぼりを生成し、ドラッグを開始しました。");
        }
        return _currentDraggableItem;
    }

    // ドラッグ終了時に GameCursor から呼ぶ（以降の操作はおしぼり自身が受付）
    public void NotifyDragEnded()
    {
        _currentDraggedObject = null;
        _currentDraggableItem = null;
    }
}