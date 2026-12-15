using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class CustomerSpawner : MonoBehaviour
{
    // 数値設定は GameBalance にまとめた（Inspectorには置かない）
    private GameBalance Balance => GameBalance.Instance;

    [SerializeField] private GameObject customerPrefab;  // 客のプレハブ
    [SerializeField] private Transform spawnPoint; // 客が生成される初期位置
    [SerializeField] private Transform[] counterSeats; // 客が着席するカウンター位置




    // スポーン制御：提供可能な客の人数で次の客までの間隔を変える

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    private Customer[] _seatOccupants; // 各席に現在並んでいる客を管理
    private bool _isFirstSpawn = true; // 最初の生成かどうかを管理するフラグ

    private void Start()
    {
        if (counterSeats != null && counterSeats.Length > 0)
        {
            _seatOccupants = new Customer[counterSeats.Length];
        }

        StartCoroutine(SpawnLoop()); // スポーンループを開始
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            float waitTime;

            // 最初の生成時は待ち時間をほぼゼロ（0.2秒〜0.5秒程度）にしてすぐに客を呼び出す
            if (_isFirstSpawn)
            {
                waitTime = Random.Range(Balance.firstSpawnMinWait, Balance.firstSpawnMaxWait);
                _isFirstSpawn = false;
            }
            else
            {
                // 提供可能な客が少ないときは次の客がすぐ来る（待たせない）
                int servableCount = CountServableCustomers();
                if (servableCount < Balance.guaranteedServableCount)
                {
                    waitTime = Random.Range(Balance.quickMinWait, Balance.quickMaxWait);
                }
                else
                {
                    // 難易度やモードに応じた動的なスポーン間隔の調整
                    float intervalMultiplier = GetDifficultyIntervalMultiplier();
                    float currentMinInterval = Balance.baseMinSpawnInterval * intervalMultiplier;
                    float currentMaxInterval = Balance.baseMaxSpawnInterval * intervalMultiplier;

                    // エンドレスモードの追加補正
                    if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "ENDLESS")
                    {
                        float progress = GameManager.Instance.GetEndlessDifficultyProgress(); // 0.0 -> 1.0
                        currentMinInterval = Mathf.Lerp(currentMinInterval, currentMinInterval * Balance.endlessMinIntervalFactor, progress);
                        currentMaxInterval = Mathf.Lerp(currentMaxInterval, currentMaxInterval * Balance.endlessMaxIntervalFactor, progress);
                    }

                    // 提供可能な客が多いときは間隔を伸ばす（増えすぎ・帰宅を抑える）
                    if (servableCount >= Balance.crowdedServableCount)
                    {
                        currentMinInterval *= Balance.crowdedIntervalMultiplier;
                        currentMaxInterval *= Balance.crowdedIntervalMultiplier;
                    }

                    waitTime = Random.Range(currentMinInterval, currentMaxInterval);
                }
            }

            yield return new WaitForSeconds(waitTime);

            // プレイ中以外は生成を中断
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                continue;
            }

            // 空いている席を探す
            int emptySeatIndex = GetRandomEmptySeatIndex();
            if (emptySeatIndex != -1)
            {
                SpawnCustomer(emptySeatIndex);
            }
            else if (showDebugLog)
            {
                Debug.Log("<color=gray>[スポナー]</color> 席が満席のため客の生成をスキップしました。");
            }
        }
    }

    // 難易度に応じた生成間隔の倍率を取得
    private float GetDifficultyIntervalMultiplier()
    {
        if (GameManager.Instance == null)
            return 1.0f;

        string diff = GameManager.Instance.CurrentDifficulty;
        if (diff == "EASY")
            return Balance.easySpawnIntervalMultiplier; // 生成間隔を少し広げる（ゆっくり）
        if (diff == "HARD")
            return Balance.hardSpawnIntervalMultiplier; // 生成間隔を短くする（ハイペース）
        return 1.0f; // NORMAL
    }

    // 難易度に応じた移動時間の倍率を取得（HARDほど移動速度が速い＝時間が短い）
    private float GetDifficultyMoveDuration()
    {
        if (GameManager.Instance == null)
            return Balance.baseMoveDuration;

        string diff = GameManager.Instance.CurrentDifficulty;
        if (diff == "EASY")
            return Balance.baseMoveDuration * Balance.easyMoveDurationMultiplier;
        if (diff == "HARD")
            return Balance.baseMoveDuration * Balance.hardMoveDurationMultiplier;
        return Balance.baseMoveDuration;
    }

    // 提供可能な客（着席済み・未提供）の人数を数える
    private int CountServableCustomers()
    {
        if (_seatOccupants == null)
            return 0;
        int count = 0;
        foreach (Customer c in _seatOccupants)
        {
            if (c != null && !c.IsMoving && !c.IsServed)
                count++;
        }
        return count;
    }

    // 客タイプを重み付きランダムで決める
    private CustomerType PickCustomerType(out CustomerTypeSettings settings)
    {
        float total = Balance.hurriedType.spawnWeight + Balance.normalType.spawnWeight + Balance.relaxedType.spawnWeight + Balance.bonusType.spawnWeight;
        float roll = Random.Range(0f, total);
        if ((roll -= Balance.hurriedType.spawnWeight) < 0f) { settings = Balance.hurriedType; return CustomerType.Hurried; }
        if ((roll -= Balance.normalType.spawnWeight) < 0f) { settings = Balance.normalType; return CustomerType.Normal; }
        if ((roll -= Balance.relaxedType.spawnWeight) < 0f) { settings = Balance.relaxedType; return CustomerType.Relaxed; }
        settings = Balance.bonusType; return CustomerType.Bonus;
    }

    // ランダムに空き席のインデックスを取得
    private int GetRandomEmptySeatIndex()
    {
        List<int> emptyIndices = new List<int>();

        for (int i = 0; i < counterSeats.Length; i++)
        {
            // 参照がNull、またはDestroy済みの場合は空き席と判定
            if (_seatOccupants[i] == null)
            {
                emptyIndices.Add(i);
            }
        }

        if (emptyIndices.Count == 0)
            return -1;

        return emptyIndices[Random.Range(0, emptyIndices.Count)];
    }

    // 客の生成と移動
    private void SpawnCustomer(int seatIndex)
    {
        if (customerPrefab == null || spawnPoint == null)
            return;

        Vector3 spawnPos = spawnPoint.position;
        Transform targetSeat = counterSeats[seatIndex];

        // 客インスタンスを生成
        GameObject customerObj = Instantiate(customerPrefab, spawnPos, Quaternion.identity);
        Customer customer = customerObj.GetComponent<Customer>();

        if (customer != null)
        {
            _seatOccupants[seatIndex] = customer;

            // パラメーターのランダム設定
            float randomTemp = Random.Range(Balance.minTargetTemp, Balance.maxTargetTemp);
            float patience = Random.Range(Balance.minPatienceTime, Balance.maxPatienceTime);

            // エンドレスモードの場合は進捗に応じて我慢時間を短縮（EASY -> HARD）
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "ENDLESS")
            {
                float progress = GameManager.Instance.GetEndlessDifficultyProgress();
                patience = Mathf.Lerp(Balance.maxPatienceTime, Balance.minPatienceTime * Balance.endlessMinPatienceFactor, progress);
            }

            // 要求温度が常温から離れるほど、温度調整に時間がかかる分だけ我慢時間を延ばす
            patience += Mathf.Abs(randomTemp - Balance.roomTemperature) * Balance.patiencePerDegree;

            // 客タイプを決めて、我慢時間・スコアにタイプ倍率を掛ける
            CustomerTypeSettings typeSettings;
            CustomerType customerType = PickCustomerType(out typeSettings);
            patience *= typeSettings.patienceMultiplier;

            customer.InitializeCustomer(randomTemp, patience, customerType, typeSettings.scoreMultiplier);

            customer.SetMovingState(true); // 移動開始：移動中フラグをTrueにしてゲージ減少をストップ

            float moveDuration = GetDifficultyMoveDuration(); // 難易度に応じた移動速度（duration）を適用

            // DOTweenでカウンター位置へ移動
            customer.transform.DOMove(targetSeat.position, moveDuration)
                .SetEase(Ease.OutCubic)
                .OnComplete(() =>
                {
                    // 着席完了：移動中フラグをFalseにしてゲージ減少＆提供受付をスタート
                    if (customer != null)
                    {
                        customer.SetMovingState(false);
                    }
                });

            if (showDebugLog)
                Debug.Log($"<color=cyan>【客の来店】</color> 席[{seatIndex}] に移動開始（移動時間: {moveDuration}秒）");
        }
    }
}