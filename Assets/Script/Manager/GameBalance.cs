using UnityEngine;

// 難易度ごとの判定倍率・スコア倍率
[System.Serializable]
public class DifficultySettings
{
    public float perfectMultiplier = 1f; // PERFECT判定の倍率
    public float greatMultiplier = 1f; // GREAT判定の倍率
    public float goodMultiplier = 1f; // GOOD判定の倍率
    public float scoreMultiplier = 1f; // スコア倍率
}

// 客タイプごとの出現率・我慢時間・スコア倍率
[System.Serializable]
public class CustomerTypeSettings
{
    public float spawnWeight = 25f; // 出現率の重み
    public float patienceMultiplier = 1f; // 我慢時間倍率
    public float scoreMultiplier = 1f; // スコア倍率
}

// ゲームの数値設定は全部ここ（Assets/Resources/GameBalance.asset）。
// 各スクリプトのInspectorには数値を置かない。値を変える時はこのアセットを編集する。
// 遊び方・Ruleの説明もここを読むので、説明とゲームが食い違わない。
[CreateAssetMenu(fileName = "GameBalance", menuName = "WetTowel/Game Balance")]
public class GameBalance : ScriptableObject
{
    [Header("制限時間")]
    public float initialTime = 60f; // STANDARD（NORMAL）の制限時間（秒）
    public float maxTime = 99f; // 制限時間の最大値
    public float easyStartTimeBonus = 20f; // EASYの初期時間ボーナス
    public float hardStartTimeBonus = -15f; // HARDの初期時間ペナルティ（SCORE ATTACKは initialTime + これ）
    public float endlessInitialTime = 999f; // ENDLESSの初期時間（時間制限なしの代わり）
    public float endlessRampSeconds = 120f; // ENDLESSがHARD相当まで上がる時間

    [Header("時間の増減")]
    public float perfectTimeBonus = 2f; // PERFECT時の時間回復（秒）
    public float bonusPerfectTimeBonus = 3f; // ボーナスキャラPERFECT時の追加時間回復（秒、STANDARDのみ）
    public float missTimePenalty = -2f; // ミス時の時間減少（秒）
    public float angerTimePenalty = 5f; // 客が帰った時の時間減少（秒）

    [Header("スコア")]
    public int angerScorePenalty = 500; // 客が帰った時のスコア減少
    public int targetScoreForTimeAttack = 5000; // TIME ATTACKの目標スコア
    public int coolerUnlockScore = 4000; // 保冷庫が増えるスコア
    public int warmerUnlockScore = 7000; // 保温庫が増えるスコア
    public int perfectScore = 1000; // PERFECTの基礎点
    public int greatScore = 600; // GREATの基礎点
    public int goodScore = 300; // GOODの基礎点
    public int missScore = -200; // 焦げ・カチコチ提供のスコア
    public float fastServePatienceRatio = 0.7f; // この我慢残量以上なら早い提供
    public float fastServeMultiplier = 2.0f; // 早い提供のスコア倍率
    public float slowServePatienceRatio = 0.3f; // この我慢残量未満ならギリギリ提供
    public float slowServeMultiplier = 0.8f; // ギリギリ提供のスコア倍率
    public float comboBonusPerCombo = 0.2f; // 1コンボあたりの倍率加算（+20%）
    public float comboMultiplierCap = 20.0f; // コンボ倍率の上限

    [Header("判定（温度差）")]
    public float perfectThreshold = 5f; // ±5以内
    public float greatThreshold = 15f; // ±15以内
    public float goodThreshold = 30f; // ±30以内
    public DifficultySettings easyDifficulty = new DifficultySettings { perfectMultiplier = 1.6f, greatMultiplier = 1.5f, goodMultiplier = 1.3f, scoreMultiplier = 0.8f };
    public DifficultySettings normalDifficulty = new DifficultySettings { perfectMultiplier = 1f, greatMultiplier = 1f, goodMultiplier = 1f, scoreMultiplier = 1f };
    public DifficultySettings hardDifficulty = new DifficultySettings { perfectMultiplier = 0.6f, greatMultiplier = 0.7f, goodMultiplier = 0.8f, scoreMultiplier = 1.5f };

    [Header("客の出現")]
    public float baseMinSpawnInterval = 3f; // 出現間隔の最小（秒）
    public float baseMaxSpawnInterval = 6f; // 出現間隔の最大（秒）
    public float baseMoveDuration = 1.2f; // 客が席に着くまでの時間（秒）
    public float minTargetTemp = 20f; // 要求温度の最小
    public float maxTargetTemp = 85f; // 要求温度の最大
    public float minPatienceTime = 10f; // 我慢時間の最小（秒）
    public float maxPatienceTime = 20f; // 我慢時間の最大（秒）
    public float patiencePerDegree = 0.2f; // 室温から1℃離れるごとに増える我慢時間
    public float roomTemperature = 50f; // 室温
    public float easySpawnIntervalMultiplier = 1.3f; // EASYの出現間隔倍率
    public float hardSpawnIntervalMultiplier = 0.7f; // HARDの出現間隔倍率
    public float easyMoveDurationMultiplier = 1.2f; // EASYの移動時間倍率
    public float hardMoveDurationMultiplier = 0.75f; // HARDの移動時間倍率
    public float firstSpawnMinWait = 0.2f; // 最初の客までの待ち時間（最小）
    public float firstSpawnMaxWait = 0.5f; // 最初の客までの待ち時間（最大）
    public float endlessMinIntervalFactor = 0.5f; // ENDLESS終盤の出現間隔倍率（最小側）
    public float endlessMaxIntervalFactor = 0.6f; // ENDLESS終盤の出現間隔倍率（最大側）
    public float endlessMinPatienceFactor = 0.7f; // ENDLESS終盤の我慢時間倍率
    public int guaranteedServableCount = 2; // この人数以下なら早く次の客を出す
    public float quickMinWait = 1.5f; // 早出しの待ち時間（最小）
    public float quickMaxWait = 2.5f; // 早出しの待ち時間（最大）
    public int crowdedServableCount = 4; // この人数以上なら出現間隔を伸ばす
    public float crowdedIntervalMultiplier = 1.5f; // 混雑時の出現間隔倍率
    public CustomerTypeSettings hurriedType = new CustomerTypeSettings { spawnWeight = 25f, patienceMultiplier = 0.65f, scoreMultiplier = 1.5f }; // せっかち
    public CustomerTypeSettings normalType = new CustomerTypeSettings { spawnWeight = 50f, patienceMultiplier = 1f, scoreMultiplier = 1f }; // ふつう
    public CustomerTypeSettings relaxedType = new CustomerTypeSettings { spawnWeight = 25f, patienceMultiplier = 1.5f, scoreMultiplier = 0.8f }; // のんびり
    public CustomerTypeSettings bonusType = new CustomerTypeSettings { spawnWeight = 5f, patienceMultiplier = 0.5f, scoreMultiplier = 3f }; // ボーナス

    [Header("温度・ドラッグ")]
    public float burntTemperature = 100f; // この温度以上で焦げる
    public float frozenTemperature = 0f; // この温度以下でカチコチになる
    public float temperatureChangeRate = 5f; // 保温庫・保冷庫での温度変化（℃/秒）
    public float snapDuration = 0.15f; // スロットに吸い付く時間（秒）
    public float returnDuration = 0.25f; // おしぼりが元の場所に戻る時間（秒）
    public float dropDetectRadius = 0.5f; // ドロップ判定の半径
    public float spawnZOffset = -0.1f; // 山から取るおしぼりのZ位置のずれ

    [Header("終了条件")]
    public int endlessMissLimit = 3; // ENDLESSの終了ミス回数

    [Header("表示・音")]
    public float warningThreshold = 10f; // 残り時間がこの秒数以下で赤く表示
    public float fadeDuration = 0.3f; // ローディング画面のフェード時間（秒）
    public float defaultBgmVolume = 0.35f; // BGM音量の初期値（0〜1）
    public float defaultSeVolume = 0.8f; // SE音量の初期値（0〜1）

    [Header("デバッグ")]
    public bool showDebugLog = false; // 全体のデバッグログ。切り替えると全スクリプトの個別設定も連動する（エディタのみ）

    private static GameBalance _instance;

    public static GameBalance Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<GameBalance>("GameBalance");
                if (_instance == null)
                    _instance = CreateInstance<GameBalance>(); // アセットが無くても既定値で動く
            }
            return _instance;
        }
    }
}
