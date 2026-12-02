using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class CustomerSpawner : MonoBehaviour
{
    [SerializeField] private GameObject customerPrefab;  // 客のプレハブ
    [SerializeField] private Transform spawnPoint; // 客が生成される初期位置
    [SerializeField] private Transform[] counterSeats; // 客が着席するカウンター位置

    [SerializeField] private float baseMinSpawnInterval = 3f; // 次の客が来る最小時間
    [SerializeField] private float baseMaxSpawnInterval = 6f; // 次の客が来る最大時間
    [SerializeField] private float baseMoveDuration = 1.2f; // 移動時間

    [SerializeField] private float minTargetTemp = 20f; // 最低要求温度
    [SerializeField] private float maxTargetTemp = 85f; // 最高要求温度
    [SerializeField] private float minPatienceTime = 10f; // 最短我慢時間
    [SerializeField] private float maxPatienceTime = 20f; // 最長我慢時間
    [SerializeField] private float patiencePerDegree = 0.2f; // 要求温度が常温から1℃離れるごとに増える我慢時間
    [SerializeField] private float roomTemperature = 50f; // 常温
    [SerializeField] private float easySpawnIntervalMultiplier = 1.3f; // EASYの客生成間隔の倍率（ゆっくり）
    [SerializeField] private float hardSpawnIntervalMultiplier = 0.7f; // HARDの客生成間隔の倍率（ハイペース）
    [SerializeField] private float easyMoveDurationMultiplier = 1.2f; // EASYの移動時間の倍率
    [SerializeField] private float hardMoveDurationMultiplier = 0.75f; // HARDの移動時間の倍率
    [SerializeField] private float firstSpawnMinWait = 0.2f; // 最初の客までの最短待ち時間
    [SerializeField] private float firstSpawnMaxWait = 0.5f; // 最初の客までの最長待ち時間
    [SerializeField] private float endlessMinIntervalFactor = 0.5f; // エンドレス進行MAX時の生成間隔（最小）の倍率
    [SerializeField] private float endlessMaxIntervalFactor = 0.6f; // エンドレス進行MAX時の生成間隔（最大）の倍率
    [SerializeField] private float endlessMinPatienceFactor = 0.7f; // エンドレス進行MAX時の我慢時間の下限倍率

    // 客タイプごとの出現率・我慢時間倍率・スコア倍率（Inspectorで調整可）
    [System.Serializable]
    public class CustomerTypeSettings
    {
        public float spawnWeight = 25f; // 出現率の重み
        public float patienceMultiplier = 1f; // 我慢時間倍率
        public float scoreMultiplier = 1f; // スコア倍率
    }
    [SerializeField] private CustomerTypeSettings hurriedType = new CustomerTypeSettings { spawnWeight = 25f, patienceMultiplier = 0.65f, scoreMultiplier = 1.5f };
    [SerializeField] private CustomerTypeSettings normalType = new CustomerTypeSettings { spawnWeight = 50f, patienceMultiplier = 1f, scoreMultiplier = 1f };
    [SerializeField] private CustomerTypeSettings relaxedType = new CustomerTypeSettings { spawnWeight = 25f, patienceMultiplier = 1.5f, scoreMultiplier = 0.8f };
    [SerializeField] private CustomerTypeSettings bonusType = new CustomerTypeSettings { spawnWeight = 5f, patienceMultiplier = 0.5f, scoreMultiplier = 3f };

    // スポーン制御：提供可能な客の人数で次の客までの間隔を変える
    [SerializeField] private int guaranteedServableCount = 2; // この人数未満なら次の客がすぐ来る
    [SerializeField] private float quickMinWait = 1.5f; // 即来店の最短待ち時間（秒）
    [SerializeField] private float quickMaxWait = 2.5f; // 即来店の最長待ち時間（秒）
    [SerializeField] private int crowdedServableCount = 4; // この人数以上で間隔を伸ばす
    [SerializeField] private float crowdedIntervalMultiplier = 1.5f; // 混雑時の間隔倍率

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
                waitTime = Random.Range(firstSpawnMinWait, firstSpawnMaxWait);
                _isFirstSpawn = false;
            }
            else
            {
                // 提供可能な客が少ないときは次の客がすぐ来る（待たせない）
                int servableCount = CountServableCustomers();
                if (servableCount < guaranteedServableCount)
                {
                    waitTime = Random.Range(quickMinWait, quickMaxWait);
                }
                else
                {
                    // 難易度やモードに応じた動的なスポーン間隔の調整
                    float intervalMultiplier = GetDifficultyIntervalMultiplier();
                    float currentMinInterval = baseMinSpawnInterval * intervalMultiplier;
                    float currentMaxInterval = baseMaxSpawnInterval * intervalMultiplier;

                    // エンドレスモードの追加補正
                    if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "ENDLESS")
                    {
                        float progress = GameManager.Instance.GetEndlessDifficultyProgress(); // 0.0 -> 1.0
                        currentMinInterval = Mathf.Lerp(currentMinInterval, currentMinInterval * endlessMinIntervalFactor, progress);
                        currentMaxInterval = Mathf.Lerp(currentMaxInterval, currentMaxInterval * endlessMaxIntervalFactor, progress);
                    }

                    // 提供可能な客が多いときは間隔を伸ばす（増えすぎ・帰宅を抑える）
                    if (servableCount >= crowdedServableCount)
                    {
                        currentMinInterval *= crowdedIntervalMultiplier;
                        currentMaxInterval *= crowdedIntervalMultiplier;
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
            return easySpawnIntervalMultiplier; // 生成間隔を少し広げる（ゆっくり）
        if (diff == "HARD")
            return hardSpawnIntervalMultiplier; // 生成間隔を短くする（ハイペース）
        return 1.0f; // NORMAL
    }

    // 難易度に応じた移動時間の倍率を取得（HARDほど移動速度が速い＝時間が短い）
    private float GetDifficultyMoveDuration()
    {
        if (GameManager.Instance == null)
            return baseMoveDuration;

        string diff = GameManager.Instance.CurrentDifficulty;
        if (diff == "EASY")
            return baseMoveDuration * easyMoveDurationMultiplier;
        if (diff == "HARD")
            return baseMoveDuration * hardMoveDurationMultiplier;
        return baseMoveDuration;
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
        float total = hurriedType.spawnWeight + normalType.spawnWeight + relaxedType.spawnWeight + bonusType.spawnWeight;
        float roll = Random.Range(0f, total);
        if ((roll -= hurriedType.spawnWeight) < 0f) { settings = hurriedType; return CustomerType.Hurried; }
        if ((roll -= normalType.spawnWeight) < 0f) { settings = normalType; return CustomerType.Normal; }
        if ((roll -= relaxedType.spawnWeight) < 0f) { settings = relaxedType; return CustomerType.Relaxed; }
        settings = bonusType; return CustomerType.Bonus;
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
            float randomTemp = Random.Range(minTargetTemp, maxTargetTemp);
            float patience = Random.Range(minPatienceTime, maxPatienceTime);

            // エンドレスモードの場合は進捗に応じて我慢時間を短縮（EASY -> HARD）
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "ENDLESS")
            {
                float progress = GameManager.Instance.GetEndlessDifficultyProgress();
                patience = Mathf.Lerp(maxPatienceTime, minPatienceTime * endlessMinPatienceFactor, progress);
            }

            // 要求温度が常温から離れるほど、温度調整に時間がかかる分だけ我慢時間を延ばす
            patience += Mathf.Abs(randomTemp - roomTemperature) * patiencePerDegree;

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