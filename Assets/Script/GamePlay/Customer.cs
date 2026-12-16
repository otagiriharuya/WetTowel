using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// おしぼり提供時の評価定義
public enum CustomerEvaluation
{
    // 誤差は難易度により推移
    Perfect, // 誤差 極小
    Great, // 誤差 小
    Good, // 誤差 中
    Miss // 誤差 大 または 失敗作（焦げ・カチコチ）
}

// 客のタイプ（頭の上のマークで見分ける。法被の色も同じ色）
public enum CustomerType
{
    Normal, // ふつう（藍色の法被）
    Hurried, // せっかち（赤い法被）
    Relaxed, // のんびり（緑色の法被）
    Bonus // ボーナスキャラ（金色の法被）
}

public class Customer : MonoBehaviour
{
    // 数値設定は GameBalance にまとめた（Inspectorには置かない）
    private GameBalance Balance => GameBalance.Instance;

    private float targetTemperature = 75f; // 要求温度（0〜100）
    private float maxPatienceTime = 15f; // 我慢できる最大時間（秒）





    [SerializeField] private Image patienceBarImage; // ゲージ表示用のUI
    [SerializeField] private Text tempText; // 要求温度を表示するテキスト（例: "75℃" や "極熱"）
    [SerializeField] private Image tempIconSprite; // 要求温度の吹き出しやアイコンのスプライト

    [SerializeField] private SpriteRenderer bodyRenderer; // 客の絵（MainUnit）
    [SerializeField] private Sprite normalSprite; // 通常の表情
    [SerializeField] private Sprite happySprite; // 笑顔
    [SerializeField] private Sprite angrySprite; // 怒り顔
    [SerializeField] private Sprite sparkleSprite; // PERFECT時のキラキラ

    // 客の見た目バリエーション（見た目だけ。席・動き・仕様は変えない）
    [System.Serializable]
    public class CustomerLook
    {
        public Sprite normal;
        public Sprite happy;
        public Sprite angry;
    }
    [SerializeField] private CustomerLook[] looks;
    [SerializeField] private CustomerLook[] hurriedLooks; // せっかち用の見た目（赤い法被）
    [SerializeField] private CustomerLook[] relaxedLooks; // のんびり用の見た目（緑色の法被）
    [SerializeField] private CustomerLook[] bonusLooks; // ボーナスキャラ用の見た目（金色の法被）
    public int LookIndex { get; private set; } = -1; // 今回の来店で選ばれた見た目
    public int LookCount => looks != null ? looks.Length : 0;
    public CustomerType CurrentType { get; private set; } = CustomerType.Normal; // 今回の客のタイプ
    private float _typeScoreMultiplier = 1.0f; // タイプのスコア倍率

    [SerializeField] private GameObject typeMarkBadge; // タイプマークの台（頭の上）
    [SerializeField] private Text typeMarkText; // タイプマーク（! / ♪ / ★。ふつうはなし）
    [SerializeField] private Text typeMarkOutlineText; // タイプマークのフチ（黒・一回り大きい同じ文字を後ろに重ねる）

    [SerializeField] private Color coldTempColor = Color.cyan; // 極冷（0℃付近）
    [SerializeField] private Color normalTempColor = Color.white; // 常温（50℃付近）
    [SerializeField] private Color hotTempColor = Color.red; // 極熱（100℃付近）

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    private float _currentPatienceTime; // 現在の残り我慢時間
    private Vector3 _bodyBaseLocalPos; // 震え演出の基準位置
    private bool _urgencyActive; // 我慢限界演出中かどうか
    private float _gaugeFullHeight = -1f; // 我慢ゲージの満タン時の高さ（初回にプレハブ値から取得）
    private bool _isServed = false; // すでに提供済みか
    private bool _isMoving = false; // 移動中フラグ

    // 難易度によって調整された動的判定閾値
    private float _appliedPerfectThreshold;
    private float _appliedGreatThreshold;
    private float _appliedGoodThreshold;
    private float _difficultyScoreMultiplier = 1.0f; // 難易度倍率

    public float TargetTemperature => targetTemperature;
    public float PatienceRatio => Mathf.Clamp01(_currentPatienceTime / maxPatienceTime); // 我慢ゲージ割合 (0.0〜1.0)
    public bool IsServed => _isServed;
    public bool IsMoving => _isMoving;

    // 吹き出し（クリーム地・太い紺枠）と我慢ゲージ（角丸・紺枠）に差し替える。
    // 温度の色味とゲージの色変化は従来どおり（吹き出しの色味は薄める）。
    private void RestyleBubbleAndGauge()
    {
        // 中身は白にして、おしぼりと同じ色付けをする（50℃は白）。枠は別画像で色付けしない。
        Sprite bubbleFill = Resources.Load<Sprite>("bubble_fill");
        if (tempIconSprite != null && bubbleFill != null)
        {
            tempIconSprite.sprite = bubbleFill;
            tempIconSprite.type = Image.Type.Simple;
            Sprite bubbleFrame = Resources.Load<Sprite>("bubble_frame");
            if (bubbleFrame != null)
            {
                GameObject frame = new GameObject("BubbleFrame", typeof(RectTransform), typeof(Image));
                frame.transform.SetParent(tempIconSprite.transform, false);
                frame.transform.SetSiblingIndex(0); // 温度文字より後ろ
                Image frameImg = frame.GetComponent<Image>();
                frameImg.sprite = bubbleFrame;
                frameImg.raycastTarget = false;
                RectTransform frameRt = frame.GetComponent<RectTransform>();
                frameRt.anchorMin = Vector2.zero;
                frameRt.anchorMax = Vector2.one;
                frameRt.offsetMin = Vector2.zero;
                frameRt.offsetMax = Vector2.zero;
            }
        }
        if (tempText != null)
            tempText.fontStyle = FontStyle.Bold;

        Sprite gauge = Resources.Load<Sprite>("gauge_rounded");
        if (gauge == null)
            return;
        if (patienceBarImage != null)
        {
            patienceBarImage.sprite = gauge;
            patienceBarImage.type = Image.Type.Sliced;
        }
        Transform track = patienceBarImage != null
            ? patienceBarImage.transform.parent.Find("PatienceBarBackground")
            : null;
        if (track != null)
        {
            Image trackImg = track.GetComponent<Image>();
            if (trackImg != null)
            {
                trackImg.sprite = gauge;
                trackImg.type = Image.Type.Sliced;
                trackImg.color = new Color(0.55f, 0.55f, 0.55f, 1f);
            }
            // ゲージの紺枠（トラックの後ろに一回り大きく）
            RectTransform trackRt = track.GetComponent<RectTransform>();
            GameObject frame = new GameObject("PatienceGaugeFrame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(track.parent, false);
            frame.transform.SetSiblingIndex(track.GetSiblingIndex());
            Image frameImg = frame.GetComponent<Image>();
            frameImg.sprite = gauge;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.18f, 0.29f, 0.42f, 1f);
            frameImg.raycastTarget = false;
            RectTransform frameRt = frame.GetComponent<RectTransform>();
            frameRt.anchorMin = trackRt.anchorMin;
            frameRt.anchorMax = trackRt.anchorMax;
            frameRt.pivot = trackRt.pivot;
            frameRt.anchoredPosition = trackRt.anchoredPosition;
            frameRt.sizeDelta = trackRt.sizeDelta + new Vector2(12f, 12f);
        }
    }

    private void Awake()
    {
        // 吹き出し・ゲージのCanvasは客の絵（MainUnit）の子になっている。
        // 我慢限界で客だけ震わせるため、Canvasをルートへ移す（見た目の位置は維持）。
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas != null && canvas.transform.parent != transform)
            canvas.transform.SetParent(transform, true);
        RestyleBubbleAndGauge(); // 吹き出しと我慢ゲージの見た目（角丸・太枠）
        _currentPatienceTime = maxPatienceTime;
        ApplyDifficultySettings(); // 難易度に応じた判定閾値の調整
        UpdatePatienceUI();
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        if (bodyRenderer != null)
            _bodyBaseLocalPos = bodyRenderer.transform.localPosition;
        if (bodyRenderer != null && normalSprite != null)
            bodyRenderer.sprite = normalSprite;

        // 見た目バリエーション：来店ごとにランダムで1パターンを選ぶ
        if (looks != null && looks.Length > 0)
        {
            LookIndex = Random.Range(0, looks.Length);
            ApplyLookForType();
        }
    }

    private void Update()
    {
        // 提出済み、移動中は我慢ゲージを減らさない
        if (_isServed || _isMoving)
        {
            ResetUrgencyVisual();
            return;
        }

        // プレイ中以外は我慢ゲージを減らさない
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            return;

        // 時間経過で我慢ゲージを減算
        _currentPatienceTime -= Time.deltaTime;
        UpdatePatienceUI();
        UpdateUrgencyVisual();

        // 我慢限界（ゲージ0）になった時の処理
        if (_currentPatienceTime <= 0f)
            OnPatienceTimeout();
    }

    // 難易度設定に応じた判定閾値を動的に変更
    private void ApplyDifficultySettings()
    {
        string diff = GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty : "NORMAL";

        DifficultySettings settings;
        switch (diff)
        {
            case "EASY":
                settings = Balance.easyDifficulty;
                break;
            case "HARD":
                settings = Balance.hardDifficulty;
                break;
            default: // NORMAL
                settings = Balance.normalDifficulty;
                break;
        }
        _appliedPerfectThreshold = Balance.perfectThreshold * settings.perfectMultiplier;
        _appliedGreatThreshold = Balance.greatThreshold * settings.greatMultiplier;
        _appliedGoodThreshold = Balance.goodThreshold * settings.goodMultiplier;
        _difficultyScoreMultiplier = settings.scoreMultiplier;
    }

    // タイプに合った見た目（法被の色）を適用する
    private void ApplyLookForType()
    {
        UpdateTypeMark(); // 頭の上のタイプマークを反映
        CustomerLook[] typeLooks = CurrentType switch
        {
            CustomerType.Hurried => hurriedLooks,
            CustomerType.Relaxed => relaxedLooks,
            CustomerType.Bonus => bonusLooks,
            _ => looks,
        };
        if (typeLooks == null || typeLooks.Length == 0 || LookIndex < 0 || LookIndex >= typeLooks.Length)
            return;
        CustomerLook look = typeLooks[LookIndex];
        if (look.normal != null) normalSprite = look.normal;
        if (look.happy != null) happySprite = look.happy;
        if (look.angry != null) angrySprite = look.angry;
        if (bodyRenderer != null && normalSprite != null)
            bodyRenderer.sprite = normalSprite;
    }

    // 頭の上のタイプマークを更新する（法被がカウンターに隠れるため、マークで見分ける）
    private void UpdateTypeMark()
    {
        if (typeMarkBadge == null || typeMarkText == null)
            return;
        // 音符は他の記号より見かけが小さいため、のんびりだけ一回り大きくする
        int frontSize = CurrentType == CustomerType.Relaxed ? 96 : 78;
        typeMarkText.fontSize = frontSize;
        if (typeMarkOutlineText != null)
            typeMarkOutlineText.fontSize = frontSize + 12;
        switch (CurrentType)
        {
            case CustomerType.Hurried:
                typeMarkBadge.SetActive(true);
                typeMarkText.text = "!";
                if (typeMarkOutlineText != null) typeMarkOutlineText.text = "!";
                typeMarkText.color = new Color(1.0f, 0.42f, 0.37f); // 明るい赤
                break;
            case CustomerType.Relaxed:
                typeMarkBadge.SetActive(true);
                typeMarkText.text = "♪";
                if (typeMarkOutlineText != null) typeMarkOutlineText.text = "♪";
                typeMarkText.color = new Color(0.44f, 0.81f, 0.59f); // 明るい緑
                break;
            case CustomerType.Bonus:
                typeMarkBadge.SetActive(true);
                typeMarkText.text = "★";
                if (typeMarkOutlineText != null) typeMarkOutlineText.text = "★";
                typeMarkText.color = new Color(0.96f, 0.72f, 0.11f); // 金
                break;
            default: // Normal：マークなし
                typeMarkBadge.SetActive(false);
                typeMarkText.text = "";
                if (typeMarkOutlineText != null) typeMarkOutlineText.text = "";
                break;
        }
    }

    // 移動状態の設定
    public void SetMovingState(bool isMoving)
    {
        _isMoving = isMoving;
    }

    // 我慢ゲージが少なくなると震えて赤く光る。少ないほど激しくなる。
    private void UpdateUrgencyVisual()
    {
        const float threshold = 0.35f;
        if (bodyRenderer == null)
            return;
        if (PatienceRatio >= threshold)
        {
            ResetUrgencyVisual();
            return;
        }
        _urgencyActive = true;
        float urgency = 1f - PatienceRatio / threshold; // 0〜1（限界で1）
        float amp = 0.012f + 0.045f * urgency;
        float t = Time.time * (26f + 30f * urgency);
        bodyRenderer.transform.localPosition = _bodyBaseLocalPos + new Vector3(
            Mathf.Sin(t) * amp,
            Mathf.Cos(t * 1.31f) * amp * 0.55f,
            0f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (7f + 9f * urgency));
        float red = urgency * (0.55f + 0.45f * pulse);
        bodyRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.32f, 1f), red);
        if (patienceBarImage != null)
            patienceBarImage.color = Color.Lerp(patienceBarImage.color, new Color(1f, 0.25f, 0.2f, 1f), 0.45f + 0.4f * pulse);
    }

    private void ResetUrgencyVisual()
    {
        if (!_urgencyActive)
            return;
        _urgencyActive = false;
        if (bodyRenderer != null)
        {
            bodyRenderer.transform.localPosition = _bodyBaseLocalPos;
            bodyRenderer.color = Color.white;
        }
    }

    // 我慢ゲージUIの量および色を更新
    // 長さで残り時間を示す。下端を固定して上から減る（fillAmount では減りが表示されなかったため）
    private void UpdatePatienceUI()
    {
        if (patienceBarImage != null)
        {
            RectTransform gaugeRect = patienceBarImage.rectTransform;
            if (_gaugeFullHeight < 0f) _gaugeFullHeight = gaugeRect.sizeDelta.y;
            gaugeRect.sizeDelta = new Vector2(gaugeRect.sizeDelta.x, _gaugeFullHeight * PatienceRatio);

            // ゲージが減るにつれて緑→黄→赤へ色を変化させる（色は柔らかめ）
            Color gaugeGreen = new Color(0.35f, 0.65f, 0.35f, 1f);
            Color gaugeYellow = new Color(0.95f, 0.8f, 0.25f, 1f);
            Color gaugeRed = new Color(0.85f, 0.3f, 0.25f, 1f);
            if (PatienceRatio > 0.5f)
            {
                patienceBarImage.color = Color.Lerp(gaugeYellow, gaugeGreen, (PatienceRatio - 0.5f) * 2f);
            }
            else
            {
                patienceBarImage.color = Color.Lerp(gaugeRed, gaugeYellow, PatienceRatio * 2f);
            }
        }
    }

    // 客の要求パラメータ（要求温度・我慢時間・タイプ）を初期化
    public void InitializeCustomer(float targetTemp, float patienceTime, CustomerType type, float typeScoreMultiplier)
    {
        targetTemperature = Mathf.Clamp(targetTemp, 0f, 100f);
        maxPatienceTime = patienceTime;
        _currentPatienceTime = maxPatienceTime;
        _isServed = false;
        CurrentType = type;
        _typeScoreMultiplier = typeScoreMultiplier;
        ApplyLookForType(); // タイプの法被の色を反映

        ApplyDifficultySettings(); // 難易度再確認・反映
        UpdatePatienceUI();
        UpdateTargetTempVisual(); // 要求温度の見た目を更新

        if (showDebugLog)
            Debug.Log($"<color=cyan>【客登場】</color> タイプ: {type} | 要求温度: {targetTemperature:F1} ℃ | 我慢時間: {maxPatienceTime} 秒");
    }

    // 要求温度のテキストおよびアイコンカラーを更新
    private void UpdateTargetTempVisual()
    {
        // テキスト（数値）の表示更新
        if (tempText != null)
            tempText.text = $"{Mathf.RoundToInt(targetTemperature)}℃";

        // 温度に応じたグラデーションカラーの計算
        Color calculatedColor;
        if (targetTemperature < 50f)
        {
            float t = targetTemperature / 50f;
            calculatedColor = Color.Lerp(coldTempColor, normalTempColor, t);
        }
        else
        {
            float t = (targetTemperature - 50f) / 50f;
            calculatedColor = Color.Lerp(normalTempColor, hotTempColor, t);
        }

        // 吹き出しの色はおしぼりと同じ（50℃は白、冷たいと水色、熱いと赤）
        if (tempIconSprite != null)
            tempIconSprite.color = calculatedColor;
        if (tempText != null)
            tempText.color = new Color(0.18f, 0.29f, 0.42f, 1f);
    }

    // 提供されたおしぼりを受け取り、評価判定・スコア計算
    public void ServeWetTowel(WetTowel wetTowel)
    {
        // 提出済み、移動中は受取らない
        if (_isServed || _isMoving)
            return;

        _isServed = true;

        // おしぼりの消滅演出
        if (wetTowel != null)
        {
            wetTowel.transform.DOKill();
            // 客の位置へ移動しながら縮小
            Sequence towelSeq = DOTween.Sequence();
            towelSeq.Append(wetTowel.transform.DOMove(transform.position, 0.15f).SetEase(Ease.OutQuad))
                    .Join(wetTowel.transform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack))
                    .OnComplete(() =>
                    {
                        if (wetTowel != null)
                            Destroy(wetTowel.gameObject); // ここでおしぼりを削除
                    });
        }

        // 失敗作チェック（焦げ・カチコチ）
        if (wetTowel.CurrentState != WetTowelState.Normal)
        {
            SetExpression(angrySprite);
            ProcessEvaluation(CustomerEvaluation.Miss, 0, 0, Balance.missScore);
            PlayExitAnimation(false);
            return;
        }

        // 温度の誤差計算
        float tempDiff = Mathf.Abs(targetTemperature - wetTowel.CurrentTemperature);
        CustomerEvaluation eval;
        int baseScore = 0;

        if (tempDiff <= _appliedPerfectThreshold)
        {
            eval = CustomerEvaluation.Perfect;
            baseScore = Balance.perfectScore;
        }
        else if (tempDiff <= _appliedGreatThreshold)
        {
            eval = CustomerEvaluation.Great;
            baseScore = Balance.greatScore;
        }
        else if (tempDiff <= _appliedGoodThreshold)
        {
            eval = CustomerEvaluation.Good;
            baseScore = Balance.goodScore;
        }
        else
        {
            eval = CustomerEvaluation.Miss;
            baseScore = 0;
        }

        // 我慢ゲージ残量によるスコア倍率計算
        float timeMultiplier = 1.0f;
        if (PatienceRatio >= Balance.fastServePatienceRatio)
        {
            timeMultiplier = Balance.fastServeMultiplier; // 素早い提供
        }
        else if (PatienceRatio < Balance.slowServePatienceRatio)
        {
            timeMultiplier = Balance.slowServeMultiplier; // ギリギリ提供補正
        }

        // コンボ倍率の計算
        // 現在のコンボ数に応じて倍率を加算
        float comboMultiplier = 1.0f;
        if (GameManager.Instance != null && GameManager.Instance.ComboCount > 0)
        {
            comboMultiplier = Mathf.Min(Balance.comboMultiplierCap, 1.0f + (GameManager.Instance.ComboCount * Balance.comboBonusPerCombo));
        }

        // 総合ボーナス率
        float totalMultiplier = timeMultiplier * _difficultyScoreMultiplier * comboMultiplier * _typeScoreMultiplier;
        int totalBonusPercent = Mathf.RoundToInt(totalMultiplier * 100f);

        int finalScore = Mathf.RoundToInt(baseScore * totalMultiplier);

        // 結果のログ出力＆処理
        SetExpression(eval == CustomerEvaluation.Miss ? angrySprite : happySprite);
        ProcessEvaluation(eval, baseScore, totalBonusPercent, finalScore);
        PlayExitAnimation(eval != CustomerEvaluation.Miss);
    }

    // 評価結果をログ出力し、GameManagerへ通知
    private void ProcessEvaluation(CustomerEvaluation eval, int baseScore, int bonusPercent, int finalScore)
    {
        if (eval == CustomerEvaluation.Perfect)
            SpawnSparkles();
        if (showDebugLog)
        {
            string color = eval == CustomerEvaluation.Perfect ? "yellow" : (eval == CustomerEvaluation.Miss ? "red" : "green");
            Debug.Log($"<color={color}>【提供評価】</color> 判定: {eval} | 基礎点: {baseScore} pt | ボーナス率: {bonusPercent}% | 最終スコア: {finalScore} pt");
        }

        // 画面上のUIへ結果を通知してプレイヤーに見せる
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowEvaluationPopup(transform.position, eval, bonusPercent, finalScore);
        }

        // GameManagerへスコアと判定を通知
        if (GameManager.Instance != null)
        {
            bool isBonusPerfect = eval == CustomerEvaluation.Perfect && CurrentType == CustomerType.Bonus;
            GameManager.Instance.AddScore(finalScore, eval, isBonusPerfect);
        }
    }

    // 表情を切り替える（見た目だけ。仕様は変えない）
    private void SetExpression(Sprite sprite)
    {
        if (bodyRenderer != null && sprite != null)
            bodyRenderer.sprite = sprite;
    }

    // PERFECT時のキラキラ演出（見た目だけ）
    private void SpawnSparkles()
    {
        if (sparkleSprite == null) return;
        for (int i = 0; i < 8; i++)
        {
            GameObject sparkle = new GameObject("Sparkle", typeof(SpriteRenderer));
            sparkle.transform.position = transform.position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.5f, 1.0f), 0f);
            SpriteRenderer sr = sparkle.GetComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            sr.sortingOrder = 10;
            sparkle.transform.localScale = Vector3.zero;
            Vector3 target = sparkle.transform.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.5f, 1.2f), 0f);
            Sequence seq = DOTween.Sequence();
            seq.Append(sparkle.transform.DOScale(Vector3.one * Random.Range(0.25f, 0.45f), 0.15f).SetEase(Ease.OutBack))
               .Join(sparkle.transform.DOMove(target, 0.5f).SetEase(Ease.OutQuad))
               .Append(sparkle.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
               .OnComplete(() => Destroy(sparkle));
        }
    }

    // 我慢限界による退場処理
    private void OnPatienceTimeout()
    {
        if (_isServed)
            return;

        _isServed = true;

        // ボーナスキャラの退場はペナルティなし
        if (CurrentType == CustomerType.Bonus)
        {
            if (showDebugLog)
                Debug.Log("<color=yellow>【ボーナス退場】</color> ボーナスキャラが帰った。ペナルティなし。");
        }
        else
        {
            if (showDebugLog)
                Debug.LogWarning($"<color=red>【怒り退場】</color> 客の我慢限界！ スコア: -500 pt");

            // GameManagerへペナルティ通知
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ApplyAngerPenalty();
            }
        }

        SetExpression(angrySprite);
        PlayExitAnimation(false);
    }

    // 満足・怒りに応じた退場アニメーションを再生
    private void PlayExitAnimation(bool isHappy)
    {
        transform.DOKill();

        if (isHappy)
        {
            // 満足して退場（少し上にジャンプしてから消滅）
            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOJump(transform.position, 0.5f, 1, 0.3f))
               .Append(transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
               .OnComplete(() => Destroy(gameObject));
        }
        else
        {
            // 不満・怒り退場（左右に揺れてから消滅）
            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOShakePosition(0.3f, new Vector3(0.2f, 0, 0), 20, 90, false, true))
               .Append(transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
               .OnComplete(() => Destroy(gameObject));
        }
    }

    private void OnDestroy()
    {
        transform.DOKill();
    }
}