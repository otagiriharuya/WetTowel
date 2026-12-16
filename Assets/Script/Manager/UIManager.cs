using DG.Tweening;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    // 数値設定は GameBalance にまとめた（Inspectorには置かない）
    private GameBalance Balance => GameBalance.Instance;

    [SerializeField] private Text timeText; // 制限時間テキスト
    [SerializeField] private Text scoreText; // スコアテキスト
    [SerializeField] private Text comboText; // コンボテキスト

    [SerializeField] private GameObject centerPopupPanel; // ポップアップ全体のルートパネル
    [SerializeField] private Text popupEvalText; // 評価テキスト
    [SerializeField] private Text popupBonusText; // ボーナス率テキスト
    [SerializeField] private Text popupScoreText; // 獲得スコアテキスト

    [SerializeField] private GameObject resultPanel; // リザルト全体パネル
    [SerializeField] private Text resultTitleText; // リザルトタイトル
    [SerializeField] private Text detailStatsText; // 詳細集計用テキスト（パーフェクト数、ミス数、コンボ数など）
    [SerializeField] private Text finalScoreText; // 最終スコアテキスト
    [SerializeField] private Text highScoreText; // ハイスコアテキスト
    [SerializeField] private Transform starContainer;  // 星（★）を並べる親トランスフォーム
    [SerializeField] private GameObject starIconPrefab;// 星のUI
    [SerializeField] private Text totalStarsCountText; // 星獲得総数テキスト
    [SerializeField] private Button restartButton; // リスタートボタン
    [SerializeField] private Button titleButton; // タイトルへ戻るボタン

    [SerializeField] private Color normalTimeColor = Color.white; // 通常時のタイマー文字色
    [SerializeField] private Color warningTimeColor = Color.red; // 残り時間わずか（10秒以下）の文字色

    [SerializeField] private SceneNavigator sceneNavigator;

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    private int _lastDisplayedTime = -1; // 不要なテキスト更新を減らすための保持変数
    private Tween _popupTween; // ポップアップアニメーションの重複制御用

    // 一時停止（Round24）
    private bool _isPaused;
    private GameObject _pauseRoot;

    // Round25: ボタンとパネルの見た目（角丸ボタン・紙テクスチャ・青海波）
    private static Sprite _btnNavySprite;
    private static Sprite _paperSprite;
    private static Sprite _waveSprite;

    private static Sprite BtnNavySprite
    {
        get
        {
            if (_btnNavySprite == null)
                _btnNavySprite = Resources.Load<Sprite>("btn_navy");
            return _btnNavySprite;
        }
    }

    private static Sprite PaperSprite
    {
        get
        {
            if (_paperSprite == null)
                _paperSprite = Resources.Load<Sprite>("paper_cream");
            return _paperSprite;
        }
    }

    private static Sprite WaveSprite
    {
        get
        {
            if (_waveSprite == null)
                _waveSprite = Resources.Load<Sprite>("wave_band");
            return _waveSprite;
        }
    }

    // ボタンに角丸紺のスプライトを付ける（9-slice）。文字色は変えない。
    private static void ApplyNavyButton(Button button)
    {
        if (button == null || BtnNavySprite == null)
            return;
        Image img = button.GetComponent<Image>();
        if (img == null)
            return;
        img.sprite = BtnNavySprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
    }

    // パネルの内側に青海波の帯を付ける。枠からはみ出さないよう、端から20px内側に置く。
    private static void AddWaveBand(Transform panel, float panelW, float panelH)
    {
        if (panel == null || WaveSprite == null)
            return;
        float margin = 20f;
        float bandH = 56f;
        GameObject go = new GameObject("WaveBand", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(panel, false);
        Image img = go.GetComponent<Image>();
        img.sprite = WaveSprite;
        img.color = Color.white;
        img.raycastTarget = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(margin, -(panelH - margin - bandH));
        rt.sizeDelta = new Vector2(panelW - margin * 2f, bandH);
    }
    private Text _pauseTimeText;
    private Text _pauseScoreText;
    private Text _pauseComboText;
    private SettingsPanel _pauseSettingsPanel;
    private GameTutorial _tutorial;
    private Font _pauseFont;
    private Sprite _pauseWhiteSprite;
    private Color _pauseNavy = new Color(0.18f, 0.29f, 0.42f, 1f);
    private Color _pauseCream = new Color(0.968f, 0.937f, 0.847f, 1f);
    private Color _pauseInk = new Color(0.2f, 0.2f, 0.2f, 1f);

    // ポーズ中かどうか
    public bool IsPaused => _isPaused;

    public static UIManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        // GameManagerのイベントに登録
        if (GameManager.Instance != null)
        {
            SubscribeEvents();
        }
    }

    private void Start()
    {
        SubscribeEvents(); // OnEnable時点でGameManagerが未準備だった場合のフォールバック登録

        // 初期UI状態のセットアップ
        if (resultPanel != null)
            resultPanel.SetActive(false);

        // 非表示スタート
        if (comboText != null)
            comboText.gameObject.SetActive(false);
        if (centerPopupPanel != null)
            centerPopupPanel.SetActive(false);

        // ボタンのクリックイベント設定
        if (restartButton != null)
            restartButton.onClick.AddListener(OnRestartButtonClicked);
        if (titleButton != null)
            titleButton.onClick.AddListener(OnTitleButtonClicked);

        // リザルトのボタンに角丸紺のスプライトを付ける
        ApplyNavyButton(restartButton);
        ApplyNavyButton(titleButton);

        // リザルト画面をパネル形式に整える（暗い背景＋紙パネル＋見出しバー＋青海波）
        RestyleResultPanel();

        // 初期状態でミス表示・時間表示を即座にUIへ適用
        if (GameManager.Instance != null)
            UpdateMissUI(GameManager.Instance.MissCount);

        // チュートリアルの参照を保持する（ポーズ画面の「遊び方」や重なり順の調整に使う）
        _tutorial = FindObjectOfType<GameTutorial>();

        // ポーズパネルを組み立てる（非表示スタート）
        BuildPausePanel();

        // モード別の HUD 表示を適用する
        ApplyModeHudVisibility();

        // ヒントバーとスロットの文字ラベルを隠す（情報は HowTo・ポーズ画面に残す）
        HideHintBarAndSlotLabels();
    }

    // P キーで一時停止・再開する（ゲーム中のみ）
    private void Update()
    {
        if (GameManager.Instance == null)
            return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.pKey.wasPressedThisFrame)
            return;
        // チュートリアル表示中はポーズしない・再開しない
        if (_tutorial != null && _tutorial.IsShowing)
            return;
        if (_isPaused)
            ResumeGame();
        else if (GameManager.Instance.CurrentState == GameState.Playing)
            PauseGame();
    }

    private void OnDisable()
    {
        // メモリリーク防止のためイベント解除
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTimeChanged -= UpdateTimeUI;
            GameManager.Instance.OnScoreChanged -= UpdateScoreUI;
            GameManager.Instance.OnComboChanged -= UpdateComboUI;
            GameManager.Instance.OnMissChanged -= UpdateMissUI;
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }
    }

    // イベントの登録
    private void SubscribeEvents()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.OnTimeChanged -= UpdateTimeUI;
        GameManager.Instance.OnScoreChanged -= UpdateScoreUI;
        GameManager.Instance.OnComboChanged -= UpdateComboUI;
        GameManager.Instance.OnMissChanged -= UpdateMissUI;
        GameManager.Instance.OnStateChanged -= HandleStateChanged;

        GameManager.Instance.OnTimeChanged += UpdateTimeUI;
        GameManager.Instance.OnScoreChanged += UpdateScoreUI;
        GameManager.Instance.OnComboChanged += UpdateComboUI;
        GameManager.Instance.OnMissChanged += UpdateMissUI;
        GameManager.Instance.OnStateChanged += HandleStateChanged;
    }

    // 制限時間の表示更新
    private void UpdateTimeUI(float timeValue)
    {
        if(GameManager.Instance == null || timeText == null)
            return;

        string currentMode = GameManager.Instance.CurrentMode; // 現在のモードをセット

        // タイムアタック（リアルタイム経過秒数を表示）
        if (currentMode == "TIME ATTACK")
        {
            timeText.text = $"TIME: {timeValue:F1}s";
            timeText.color = normalTimeColor;
            return;
        }

        // エンドレス（ミス表示はUpdateMissUI側で専任制御するためスルー）
        if (currentMode == "ENDLESS")
        {
            return;
        }

        // スタンダード / スコアアタック（残り時間をカウントダウン）
        int displayTime = Mathf.CeilToInt(timeValue);

        if (displayTime != _lastDisplayedTime)
        {
            _lastDisplayedTime = displayTime;
            timeText.text = $"TIME: {displayTime}";

            // 残り時間わずかで赤字化＆拡大アピール（DOTween）
            if (timeValue <= Balance.warningThreshold && timeValue > 0)
            {
                timeText.color = warningTimeColor;
                timeText.transform.DOKill();
                timeText.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f, 5, 1f);
            }
            else
            {
                timeText.color = normalTimeColor;
            }
        }
    }

    // エンドレスモード時のミス数の更新
    private void UpdateMissUI(int missCount)
    {
        if (GameManager.Instance == null || timeText == null)
            return;

        if (GameManager.Instance.CurrentMode == "ENDLESS")
        {
            timeText.text = $"MISS: {missCount} / 3";
            timeText.color = missCount >= 2 ? warningTimeColor : normalTimeColor;

            if (missCount > 0)
            {
                timeText.transform.DOKill();
                timeText.transform.DOPunchScale(Vector3.one * 0.2f, 0.2f, 5, 1f);
            }
        }
    }

    // スコアの表示更新
    private void UpdateScoreUI(int currentScore)
    {
        if (scoreText != null)
        {
            // タイムアタックは目標スコアまでの進み具合が見えるように「現在 / 目標」で表示する
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "TIME ATTACK")
                scoreText.text = $"SCORE: {currentScore:N0} / {GameManager.Instance.TargetScoreForTimeAttack:N0}";
            else
                scoreText.text = $"SCORE: {currentScore:N0}"; // 3桁カンマ区切り表示

            // スコア加算時の演出
            scoreText.transform.DOKill();
            scoreText.transform.localScale = Vector3.one;
            scoreText.transform.DOPunchScale(Vector3.one * 0.15f, 0.15f, 10, 1f);
        }
    }

    // コンボ数の表示更新
    private void UpdateComboUI(int comboCount)
    {
        if (comboText == null)
            return;

        comboText.color = Color.white;

        // STANDARD ではコンボをゲーム中に表示しない（リザルト・ポーズで見る）
        if (GameManager.Instance != null && GameManager.Instance.CurrentMode == "STANDARD")
        {
            comboText.gameObject.SetActive(false);
            return;
        }

        if (comboCount >= 2)
        {
            comboText.gameObject.SetActive(true);
            comboText.text = $"{comboCount} COMBO!";

            // コンボ更新時のポップアップポップ演出
            comboText.transform.DOKill();
            comboText.transform.localScale = Vector3.one;
            comboText.transform.DOPunchScale(Vector3.one * 0.3f, 0.2f, 10, 1f);
        }
        else
        {
            comboText.gameObject.SetActive(false); // 0〜1コンボ時は非表示
        }
    }

    // おしぼり提供時に画面中央へド派手にポップアップを表示する
    public void ShowEvaluationPopup(Vector3 worldPosition, CustomerEvaluation eval, int bonusPercent, int finalScore)
    {
        if (centerPopupPanel == null)
            return;

        // テキストの流し込み
        if (popupEvalText != null)
        {
            switch (eval)
            {
                case CustomerEvaluation.Perfect:
                    popupEvalText.text = "PERFECT!!";
                    popupEvalText.color = Color.yellow;
                    break;
                case CustomerEvaluation.Great:
                    popupEvalText.text = "GREAT!";
                    popupEvalText.color = Color.green;
                    break;
                case CustomerEvaluation.Good:
                    popupEvalText.text = "GOOD";
                    popupEvalText.color = Color.cyan;
                    break;
                case CustomerEvaluation.Miss:
                    popupEvalText.text = "MISS...";
                    popupEvalText.color = Color.red;
                    break;
            }
        }

        if (popupBonusText != null)
        {
            popupBonusText.text = $"BONUS ×{bonusPercent / 100.0:F1}";
        }

        if (popupScoreText != null)
        {
            popupScoreText.text = finalScore >= 0 ? $"+{finalScore:N0} pt" : $"{finalScore:N0} pt";
            popupScoreText.color = finalScore >= 0 ? Color.white : Color.red;
        }

        // 既存のポップアップ演出アニメーションがあればキルして初期化
        _popupTween?.Kill();
        centerPopupPanel.SetActive(true);
        centerPopupPanel.transform.localScale = Vector3.zero;

        // ド派手なポップアップ＆フェードアウト演出（DOTween）
        Sequence popSeq = DOTween.Sequence();
        popSeq.Append(centerPopupPanel.transform.DOScale(Vector3.one * 1.2f, 0.15f).SetEase(Ease.OutBack))
              .Append(centerPopupPanel.transform.DOScale(Vector3.one, 0.1f))
              .AppendInterval(0.6f) // 表示を維持する時間
              .Append(centerPopupPanel.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
              .OnComplete(() => centerPopupPanel.SetActive(false));

        _popupTween = popSeq;

        if (showDebugLog)
            Debug.Log($"<color=magenta>【画面中央演出】</color> 判定: {eval} | ボーナス: {bonusPercent}% | 獲得スコア: {finalScore}pt");
    }

    // タイムアタック達成時の演出：中央に CLEAR! を出し、リザルト表示まで残す
    private void ShowTimeAttackClear()
    {
        if (centerPopupPanel == null || GameManager.Instance == null)
            return;

        float clearTime = GameManager.Instance.ElapsedTimeForTimeAttack;
        int score = GameManager.Instance.CurrentScore;

        if (popupEvalText != null)
        {
            popupEvalText.text = "CLEAR!";
            popupEvalText.color = Color.yellow;
        }
        if (popupBonusText != null)
            popupBonusText.text = $"TIME: {clearTime:F2} 秒";
        if (popupScoreText != null)
        {
            popupScoreText.text = $"SCORE: {score:N0} pt";
            popupScoreText.color = Color.white;
        }

        // 既存のポップアップ演出アニメーションがあればキルして初期化
        _popupTween?.Kill();
        centerPopupPanel.SetActive(true);
        centerPopupPanel.transform.localScale = Vector3.zero;

        Sequence clearSeq = DOTween.Sequence().SetUpdate(true);
        clearSeq.Append(centerPopupPanel.transform.DOScale(Vector3.one * 1.2f, 0.15f).SetEase(Ease.OutBack))
                .Append(centerPopupPanel.transform.DOScale(Vector3.one, 0.1f))
                .AppendInterval(1.2f)
                .Append(centerPopupPanel.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
                .OnComplete(() => centerPopupPanel.SetActive(false));

        _popupTween = clearSeq;

        if (showDebugLog)
            Debug.Log($"<color=yellow>【タイムアタック達成】</color> TIME: {clearTime:F2} 秒 | SCORE: {score:N0} pt");
    }

    // ゲーム状態変更（GameOver画面表示）のポップアップ制御
    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.GameOver || state == GameState.GameClear)
        {
            // タイムアタックのクリアは達成感のため、達成演出を見せてからリザルトを表示する
            if (state == GameState.GameClear && GameManager.Instance != null &&
                GameManager.Instance.CurrentMode == "TIME ATTACK")
            {
                ShowTimeAttackClear();
                StartCoroutine(ShowResultAfterDelay(1.8f, true));
            }
            else
            {
                ShowResultPanel(state == GameState.GameClear);
            }
        }
    }

    private IEnumerator ShowResultAfterDelay(float delay, bool isClear)
    {
        yield return new WaitForSecondsRealtime(delay);
        ShowResultPanel(isClear);
    }

    // モード別専用リザルト画面の組み立てと表示
    // リザルト画面の見た目：居酒屋の背景を暗くして、紙パネルに見出しバーと青海波を付ける。
    // 星は中央上、内訳は左、スコアは右、ボタンは横並び。表示内容は変えない。
    private void RestyleResultPanel()
    {
        if (resultPanel == null)
            return;
        Transform bg = null;
        foreach (Transform child in resultPanel.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Background")
            {
                bg = child;
                break;
            }
        }
        if (bg == null)
            return;
        Transform parent = bg.parent;

        // 背景は暗く透かす（居酒屋が見える）
        Image bgImg = bg.GetComponent<Image>();
        if (bgImg != null)
        {
            bgImg.sprite = PauseWhiteSprite;
            bgImg.color = new Color(0f, 0f, 0f, 0.55f);
        }

        int insertAt = bg.GetSiblingIndex() + 1;

        // 紺の枠（太め：小さい画面でも消えないように）
        GameObject frame = new GameObject("ResultFrame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(parent, false);
        frame.transform.SetSiblingIndex(insertAt++);
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = new Vector2(0.5f, 0.5f);
        frameRt.anchorMax = new Vector2(0.5f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.anchoredPosition = Vector2.zero;
        frameRt.sizeDelta = new Vector2(1428f, 988f);
        Image frameImg = frame.GetComponent<Image>();
        if (BtnNavySprite != null)
        {
            frameImg.sprite = BtnNavySprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;
        }
        else
        {
            frameImg.sprite = PauseWhiteSprite;
            frameImg.color = _pauseNavy;
        }
        frameImg.raycastTarget = false;

        // 紙のパネル
        GameObject panel = new GameObject("ResultPanelBg", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.transform.SetSiblingIndex(insertAt++);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(1400f, 960f);
        Image panelImg = panel.GetComponent<Image>();
        if (PaperSprite != null)
        {
            panelImg.sprite = PaperSprite;
            panelImg.type = Image.Type.Tiled;
            panelImg.color = Color.white;
        }
        else
        {
            panelImg.sprite = PauseWhiteSprite;
            panelImg.color = _pauseCream;
        }
        panelImg.raycastTarget = false;

        // 紺の見出しバー（パネル上部）
        GameObject header = new GameObject("ResultHeaderBar", typeof(RectTransform), typeof(Image));
        header.transform.SetParent(parent, false);
        header.transform.SetSiblingIndex(insertAt++);
        RectTransform headerRt = header.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0.5f, 0.5f);
        headerRt.anchorMax = new Vector2(0.5f, 0.5f);
        headerRt.pivot = new Vector2(0.5f, 0.5f);
        headerRt.anchoredPosition = new Vector2(0f, 425f);
        headerRt.sizeDelta = new Vector2(1400f, 110f);
        Image headerImg = header.GetComponent<Image>();
        headerImg.sprite = PauseWhiteSprite;
        headerImg.color = _pauseNavy;
        headerImg.raycastTarget = false;

        // 青海波の帯（枠の内側）
        if (WaveSprite != null)
        {
            GameObject wave = new GameObject("ResultWaveBand", typeof(RectTransform), typeof(Image));
            wave.transform.SetParent(parent, false);
            wave.transform.SetSiblingIndex(insertAt++);
            RectTransform waveRt = wave.GetComponent<RectTransform>();
            waveRt.anchorMin = new Vector2(0.5f, 0.5f);
            waveRt.anchorMax = new Vector2(0.5f, 0.5f);
            waveRt.pivot = new Vector2(0.5f, 0.5f);
            waveRt.anchoredPosition = new Vector2(0f, -424f);
            waveRt.sizeDelta = new Vector2(1360f, 56f);
            Image waveImg = wave.GetComponent<Image>();
            waveImg.sprite = WaveSprite;
            waveImg.color = Color.white;
            waveImg.raycastTarget = false;
        }

        // タイトルを見出しバーの中へ（クリーム色）
        if (resultTitleText != null)
        {
            RectTransform rt = resultTitleText.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 425f);
            rt.sizeDelta = new Vector2(1300f, 110f);
            resultTitleText.color = _pauseCream;
            resultTitleText.alignment = TextAnchor.MiddleCenter;
            resultTitleText.fontSize = 64;
            resultTitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            resultTitleText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // 星は中央上、合計数はその右
        if (starContainer != null)
        {
            RectTransform rt = starContainer.GetComponent<RectTransform>();
            if (rt != null)
                rt.anchoredPosition = new Vector2(-35f, 270f);
        }
        if (totalStarsCountText != null)
        {
            RectTransform rt = totalStarsCountText.rectTransform;
            rt.anchoredPosition = new Vector2(360f, 270f);
            rt.sizeDelta = new Vector2(220f, 100f);
            totalStarsCountText.color = _pauseNavy;
        }

        // 内訳は左（左揃えの塊を中央に置く）
        if (detailStatsText != null)
        {
            RectTransform rt = detailStatsText.rectTransform;
            rt.anchoredPosition = new Vector2(-350f, -40f);
            rt.sizeDelta = new Vector2(560f, 440f);
            detailStatsText.fontSize = 68;
            detailStatsText.alignment = TextAnchor.MiddleLeft;
            detailStatsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            detailStatsText.verticalOverflow = VerticalWrapMode.Overflow;
            detailStatsText.color = _pauseInk;
        }

        // スコアは右（TOTALは紺、HIGHは赤）
        if (finalScoreText != null)
        {
            RectTransform rt = finalScoreText.rectTransform;
            rt.anchoredPosition = new Vector2(350f, 90f);
            rt.sizeDelta = new Vector2(560f, 200f);
            finalScoreText.color = _pauseNavy;
            finalScoreText.alignment = TextAnchor.MiddleCenter;
            finalScoreText.fontSize = 72;
            finalScoreText.horizontalOverflow = HorizontalWrapMode.Overflow;
            finalScoreText.verticalOverflow = VerticalWrapMode.Overflow;
        }
        if (highScoreText != null)
        {
            RectTransform rt = highScoreText.rectTransform;
            rt.anchoredPosition = new Vector2(350f, -110f);
            rt.sizeDelta = new Vector2(560f, 200f);
            highScoreText.color = new Color(0.75f, 0.25f, 0.2f, 1f);
            highScoreText.alignment = TextAnchor.MiddleCenter;
            highScoreText.fontSize = 72;
            highScoreText.horizontalOverflow = HorizontalWrapMode.Overflow;
            highScoreText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // ボタンは横並び（波帯の上）
        if (restartButton != null)
        {
            RectTransform rt = restartButton.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-270f, -330f);
            rt.sizeDelta = new Vector2(500f, 130f);
        }
        if (titleButton != null)
        {
            RectTransform rt = titleButton.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(270f, -330f);
            rt.sizeDelta = new Vector2(500f, 130f);
        }
    }

    private void ShowResultPanel(bool isClear)
    {
        if (resultPanel == null || GameManager.Instance == null)
            return;

        // リザルト表示時は HUD を隠す（情報はパネル内に全部ある）
        if (timeText != null) timeText.gameObject.SetActive(false);
        if (scoreText != null) scoreText.gameObject.SetActive(false);
        if (comboText != null) comboText.gameObject.SetActive(false);

        resultPanel.SetActive(true);

        string mode = GameManager.Instance.CurrentMode;
        string diff = GameManager.Instance.CurrentDifficulty;
        string saveKey = $"HighScore_{mode}_{diff}";

        // リザルトタイトルの設定
        if (resultTitleText != null)
            resultTitleText.text = $"{mode} RESULT";

        // 星コンテナや合計スターテキストの初期化
        if (starContainer != null)
            starContainer.gameObject.SetActive(false);
        if (totalStarsCountText != null)
            totalStarsCountText.gameObject.SetActive(false);

        // モードごとの表示分岐
        if (mode == "TIME ATTACK")
        {
            float finalTime = GameManager.Instance.ElapsedTimeForTimeAttack;
            float bestTime = PlayerPrefs.GetFloat(saveKey, 9999f);

            if (finalScoreText != null)
                finalScoreText.text = $"CLEAR TIME\n{finalTime:F2} 秒";
            if (highScoreText != null)
                highScoreText.text = bestTime <= 9999f ? $"BEST TIME\n{bestTime:F2} 秒" : "BEST TIME\n--.-- 秒";
        }
        else if (mode == "STANDARD")
        {
            int pCount = GameManager.Instance.PerfectCount;
            int gCount = GameManager.Instance.GreatCount;
            int gdCount = GameManager.Instance.GoodCount;
            int mCount = GameManager.Instance.StandardMissCount;
            int maxCombo = GameManager.Instance.MaxComboCount;
            int score = GameManager.Instance.CurrentScore;

            // 詳細な接客結果テキスト
            if (detailStatsText != null)
            {
                detailStatsText.text =
                    $"PERFECT : {pCount} 人\n" +
                    $"GREAT     : {gCount} 人\n" +
                    $"GOOD      : {gdCount} 人\n" +
                    $"MISS        : {mCount} 人\n" +
                    $"COMBO   : {maxCombo} コンボ";
            }

            if (finalScoreText != null)
                finalScoreText.text = $"TOTAL SCORE\n{score:N0} pt";

            int highScore = PlayerPrefs.GetInt(saveKey, 0);
            if (highScoreText != null)
                highScoreText.text = $"HIGH SCORE\n{highScore:N0} pt";

            // スタンダードモード特有の星評価演出を表示
            if (starContainer != null)
                starContainer.gameObject.SetActive(true);
            if (totalStarsCountText != null)
                totalStarsCountText.gameObject.SetActive(true);

            GenerateRatingStars(pCount, gCount, maxCombo, mCount);
        }
        else // SCORE ATTACK / ENDLESS など
        {
            int finalScore = GameManager.Instance.CurrentScore;
            int highScore = PlayerPrefs.GetInt(saveKey, 0);

            if (finalScoreText != null)
                finalScoreText.text = $"FINAL SCORE\n{finalScore:N0} pt";
            if (highScoreText != null)
                highScoreText.text = $"HIGH SCORE\n{highScore:N0} pt";
        }

        // 配置：STANDARDは内訳左・スコア右、それ以外はスコア中央
        bool isStandard = mode == "STANDARD";
        if (detailStatsText != null)
            detailStatsText.gameObject.SetActive(isStandard);
        if (finalScoreText != null)
            finalScoreText.rectTransform.anchoredPosition = new Vector2(isStandard ? 350f : 0f, 90f);
        if (highScoreText != null)
            highScoreText.rectTransform.anchoredPosition = new Vector2(isStandard ? 350f : 0f, -110f);

        CanvasGroup cg = resultPanel.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 0f;
            cg.DOFade(1f, 0.4f).SetUpdate(true);
        }

        resultPanel.transform.localScale = Vector3.one * 0.8f;
        resultPanel.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    // 星の数に合わせてグリッドの列数と星の大きさを決め、枠（650x190）内に全部収める
    private void FitStarGrid(int totalStars)
    {
        if (starContainer == null)
            return;
        GridLayoutGroup grid = starContainer.GetComponent<GridLayoutGroup>();
        RectTransform rt = starContainer.GetComponent<RectTransform>();
        if (grid == null || rt == null)
            return;
        const float areaW = 650f;
        const float areaH = 170f;
        int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(totalStars * areaW / areaH)));
        int rows = Mathf.CeilToInt((float)totalStars / cols);
        float cell = Mathf.Min(areaW / cols, areaH / rows);
        cell = Mathf.Min(cell, 90f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.cellSize = new Vector2(cell, cell);
        rt.sizeDelta = new Vector2(cols * cell, rows * cell);
        rt.anchoredPosition = new Vector2(-35f, 280f);
    }

    // 星の個数算出と「×個数」の表示、グリッドレイアウトへの動的生成
    private void GenerateRatingStars(int perfects, int greats, int maxCombo, int misses)
    {
        if (starContainer == null || starIconPrefab == null)
            return;

        // 既存の星をクリア
        foreach (Transform child in starContainer)
        {
            Destroy(child.gameObject);
        }

        // パーフェクト数、グッド数、最大コンボ数に応じて星が増殖！ミスで少し減点
        int totalStars = Mathf.Max(1, (perfects * 2) + greats + (maxCombo / 2) - (misses * 2));

        // 星の上や近くに「⭐ × 〇〇」として合計個数を表示
        if (totalStarsCountText != null)
        {
            totalStarsCountText.text = $"× {totalStars}";

            // カウントアップするようなポップ演出
            totalStarsCountText.transform.localScale = Vector3.zero;
            totalStarsCountText.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        // 星は全部表示する（当初の仕様）。多いときは星を小さくして枠内に収める
        FitStarGrid(totalStars);
        for (int i = 0; i < totalStars; i++)
        {
            GameObject starObj = Instantiate(starIconPrefab, starContainer);
            starObj.SetActive(true);

            // ポコポコと時間差で飛び出してくる気持ちいいアニメーション
            starObj.transform.localScale = Vector3.zero;
            starObj.transform.DOScale(Vector3.one, 0.25f)
                   .SetDelay(0.1f + (i * 0.03f))
                   .SetEase(Ease.OutBack)
                   .SetUpdate(true);
        }
    }

    // リスタートボタンのアクション
    private void OnRestartButtonClicked()
    {       
        DOTween.KillAll(); // アニメーション等のキル

        Time.timeScale = 1.0f; // ポーズ解除（時間の流れを戻す）
        AudioManager.Instance?.PlayStart();

        if (showDebugLog)
            Debug.Log("<color=yellow>【リトライ】</color> シーンを再読み込みします。");

        // シーンを最初から再読み込み
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // タイトルボタンのアクション
    private void OnTitleButtonClicked()
    {
        DOTween.KillAll();
        Time.timeScale = 1.0f;
        AudioManager.Instance?.PlayClick();
        if (sceneNavigator != null)
        {
            sceneNavigator.LoadTitleScene();
        }
        else
        {
            SceneManager.LoadScene("Title_Windows");
        }
    }

    // モード別の HUD 表示切替（ゲーム開始時に呼ぶ）
    private void ApplyModeHudVisibility()
    {
        if (GameManager.Instance == null)
            return;
        string mode = GameManager.Instance.CurrentMode;
        // TIME は全モードで表示する。ENDLESS では時間ではなく MISS 表示として使う。
        if (timeText != null)
            timeText.gameObject.SetActive(true);
        // SCORE は STANDARD ではゲーム中に隠す（リザルト・ポーズで見る）
        if (scoreText != null)
            scoreText.gameObject.SetActive(mode != "STANDARD");
        // COMBO は開始時は非表示（UpdateComboUI が必要時に出す）
        if (comboText != null)
            comboText.gameObject.SetActive(false);
    }

    // HUD の表示を全部戻す（リザルト表示時・ポーズ表示時に呼ぶ）
    private void RestoreHudVisibility()
    {
        if (timeText != null)
            timeText.gameObject.SetActive(true);
        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(true);
            if (GameManager.Instance != null)
                UpdateScoreUI(GameManager.Instance.CurrentScore);
        }
        if (comboText != null && GameManager.Instance != null)
            UpdateComboUI(GameManager.Instance.ComboCount);
    }

    // 一時停止する（P キーから呼ぶ）
    private void PauseGame()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
            return;
        // ドラッグ中のタオルがあれば、提供せず元の場所へ戻す
        if (GameCursor.Instance != null)
            GameCursor.Instance.CancelDrag();
        _isPaused = true;
        GameManager.Instance.SetPaused(true);
        Time.timeScale = 0f;
        ShowPausePanel();
        AudioManager.Instance?.PlayClick();
    }

    // 一時停止を解除して再開する（P キー・「再開」ボタンから呼ぶ）
    private void ResumeGame()
    {
        if (!_isPaused)
            return;
        _isPaused = false;
        bool settingsWasOpen = _pauseSettingsPanel != null && _pauseSettingsPanel.IsOpen;
        HidePausePanel();
        if (GameManager.Instance != null)
            GameManager.Instance.SetPaused(false);
        Time.timeScale = 1f;
        if (!settingsWasOpen)
            AudioManager.Instance?.PlayClick();
    }

    // ポーズ画面を表示する
    private void ShowPausePanel()
    {
        if (_pauseRoot == null)
            BuildPausePanel();
        RefreshPauseInfo();
        // ポーズ中は HUD を隠す（TIME・SCORE・COMBO はパネルの中に表示する。
        // パネルの後ろで HUD が切れて見えるのを避ける。再開時は HidePausePanel が戻す）
        if (timeText != null)
            timeText.gameObject.SetActive(false);
        if (scoreText != null)
            scoreText.gameObject.SetActive(false);
        if (comboText != null)
            comboText.gameObject.SetActive(false);
        _pauseRoot.SetActive(true);
    }

    // ポーズ画面を隠す（設定パネルが開いていれば一緒に閉じる）
    private void HidePausePanel()
    {
        if (_pauseSettingsPanel != null && _pauseSettingsPanel.IsOpen)
            _pauseSettingsPanel.Close();
        if (_pauseRoot != null)
            _pauseRoot.SetActive(false);
        // ポーズを閉じたらモード別 HUD に戻す
        ApplyModeHudVisibility();
    }

    // ポーズ画面の情報表示を今の状態に合わせる（リザルト・ポーズ中は全部表示）
    private void RefreshPauseInfo()
    {
        if (GameManager.Instance == null)
            return;
        string mode = GameManager.Instance.CurrentMode;
        if (_pauseTimeText != null)
        {
            if (mode == "TIME ATTACK")
                _pauseTimeText.text = $"TIME: {GameManager.Instance.ElapsedTimeForTimeAttack:F1}s";
            else if (mode == "ENDLESS")
                _pauseTimeText.text = $"MISS: {GameManager.Instance.MissCount} / 3";
            else
                _pauseTimeText.text = $"TIME: {Mathf.CeilToInt(GameManager.Instance.CurrentTime)}";
        }
        if (_pauseScoreText != null)
        {
            if (mode == "TIME ATTACK")
                _pauseScoreText.text = $"SCORE: {GameManager.Instance.CurrentScore:N0} / {GameManager.Instance.TargetScoreForTimeAttack:N0}";
            else
                _pauseScoreText.text = $"SCORE: {GameManager.Instance.CurrentScore:N0}";
        }
        if (_pauseComboText != null)
            _pauseComboText.text = $"COMBO: {GameManager.Instance.ComboCount}";
    }

    // ポーズ画面の「タイトルへ」ボタン
    private void OnPauseTitleButtonClicked()
    {
        _isPaused = false;
        HidePausePanel();
        OnTitleButtonClicked();
    }

    // ポーズ画面の「設定」ボタン
    private void OnPauseSettingsButtonClicked()
    {
        if (_pauseSettingsPanel == null)
        {
            GameObject panelGo = new GameObject("SettingsPanel", typeof(SettingsPanel));
            panelGo.transform.SetParent(transform, false);
            // チュートリアルパネルの直前に置く（遊び方表示時に設定UIが前に出ないように）
            if (_tutorial != null)
                panelGo.transform.SetSiblingIndex(_tutorial.transform.GetSiblingIndex());
            _pauseSettingsPanel = panelGo.GetComponent<SettingsPanel>();
            Font font = timeText != null ? timeText.font : null;
            _pauseSettingsPanel.Setup(font);
        }
        _pauseSettingsPanel.Open();
    }

    // ポーズ画面の「遊び方」ボタン
    private void OnPauseHowToButtonClicked()
    {
        if (_tutorial != null)
            _tutorial.ShowTutorial();
    }

    // ヒントバーとスロットの文字ラベルを隠す（情報は HowTo・ポーズ画面に残す）
    private void HideHintBarAndSlotLabels()
    {
        GameObject hintBar = GameObject.Find("HintBar");
        if (hintBar != null)
            hintBar.SetActive(false);

        // スロットラベルは4つとも同じ名前（SlotLabel）のため全件探して隠す
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go == null || !go.scene.IsValid())
                continue;
            if (go.name == "SlotLabel")
                go.SetActive(false);
        }
    }

    // ポーズ画面をランタイムで組み立てる（SettingsPanel と同じ方式。シーンは変更しない）
    private void BuildPausePanel()
    {
        if (_pauseRoot != null)
            return;

        _pauseFont = timeText != null ? timeText.font : null;
        if (_pauseFont == null)
            _pauseFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 暗い背景（画面全体）
        _pauseRoot = new GameObject("PausePanelRoot", typeof(RectTransform), typeof(Image));
        _pauseRoot.transform.SetParent(transform, false);
        RectTransform rootRt = _pauseRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.anchoredPosition = Vector2.zero;
        rootRt.sizeDelta = Vector2.zero;
        Image dim = _pauseRoot.GetComponent<Image>();
        dim.sprite = PauseWhiteSprite;
        dim.color = new Color(0f, 0f, 0f, 0.55f);

        // 紺の枠（クリームのパネルより少し大きくして縁にする）
        GameObject frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(_pauseRoot.transform, false);
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = new Vector2(0.5f, 0.5f);
        frameRt.anchorMax = new Vector2(0.5f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.anchoredPosition = Vector2.zero;
        frameRt.sizeDelta = new Vector2(1216f, 916f);
        Image frameImg = frame.GetComponent<Image>();
        frameImg.sprite = PauseWhiteSprite;
        frameImg.color = _pauseNavy;

        // クリームのパネル（ゲームの色）
        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(_pauseRoot.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(1200f, 900f);
        Image panelImg = panel.GetComponent<Image>();
        if (PaperSprite != null)
        {
            panelImg.sprite = PaperSprite;
            panelImg.type = Image.Type.Tiled;
            panelImg.color = Color.white;
        }
        else
        {
            panelImg.sprite = PauseWhiteSprite;
            panelImg.color = _pauseCream;
        }
        // 青海波の帯（枠の内側に収める）
        AddWaveBand(panel.transform, 1200f, 900f);

        // 紺の見出しバー（HowTo の表の見出しと同じ色）
        GameObject headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
        headerBar.transform.SetParent(panel.transform, false);
        RectTransform headerRt = headerBar.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 110f);
        Image headerImg = headerBar.GetComponent<Image>();
        headerImg.sprite = PauseWhiteSprite;
        headerImg.color = _pauseNavy;

        Transform parent = panel.transform;
        MakePauseLabel(headerBar.transform, "PauseTitle", "一時停止", 0f, 0f, 1200f, 110f, 56, TextAnchor.MiddleCenter, _pauseCream, true);

        _pauseTimeText = MakePauseLabel(parent, "PauseTimeText", "TIME: 0", 140f, 150f, 920f, 56f, 36, TextAnchor.MiddleLeft, _pauseNavy, true);
        _pauseScoreText = MakePauseLabel(parent, "PauseScoreText", "SCORE: 0", 140f, 220f, 920f, 56f, 36, TextAnchor.MiddleLeft, _pauseNavy, true);
        _pauseComboText = MakePauseLabel(parent, "PauseComboText", "COMBO: 0", 140f, 290f, 920f, 56f, 36, TextAnchor.MiddleLeft, _pauseNavy, true);

        Button resumeButton = MakePauseButton(parent, "PauseResumeButton", "再開", 340f, 410f, 520f, 72f, 36);
        resumeButton.onClick.AddListener(ResumeGame);
        Button titleButton = MakePauseButton(parent, "PauseTitleButton", "タイトルへ", 340f, 500f, 520f, 72f, 36);
        titleButton.onClick.AddListener(OnPauseTitleButtonClicked);
        Button settingsButton = MakePauseButton(parent, "PauseSettingsButton", "設定", 340f, 590f, 520f, 72f, 36);
        settingsButton.onClick.AddListener(OnPauseSettingsButtonClicked);
        Button howToButton = MakePauseButton(parent, "PauseHowToButton", "遊び方", 340f, 680f, 520f, 72f, 36);
        howToButton.onClick.AddListener(OnPauseHowToButtonClicked);

        // チュートリアルパネルの直前に置く（遊び方表示時にポーズUIが前に出ないように）
        if (_tutorial != null)
            _pauseRoot.transform.SetSiblingIndex(_tutorial.transform.GetSiblingIndex());

        _pauseRoot.SetActive(false);
    }

    private Sprite PauseWhiteSprite
    {
        get
        {
            if (_pauseWhiteSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _pauseWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            }
            return _pauseWhiteSprite;
        }
    }

    private Text MakePauseLabel(Transform parent, string name, string text, float x, float yTop, float w, float h, int fontSize, TextAnchor align, Color color, bool bold)
    {
        GameObject go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = _pauseFont;
        t.fontSize = fontSize;
        t.color = color;
        t.text = text;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -yTop);
        rt.sizeDelta = new Vector2(w, h);
        return t;
    }

    private Button MakePauseButton(Transform parent, string name, string label, float x, float yTop, float w, float h, int fontSize)
    {
        GameObject go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        if (BtnNavySprite != null)
        {
            img.sprite = BtnNavySprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.sprite = PauseWhiteSprite;
            img.color = _pauseNavy;
        }
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -yTop);
        rt.sizeDelta = new Vector2(w, h);
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject tgo = new GameObject("Text", typeof(Text));
        tgo.transform.SetParent(go.transform, false);
        Text t = tgo.GetComponent<Text>();
        t.font = _pauseFont;
        t.fontSize = fontSize;
        t.color = _pauseCream;
        t.text = label;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = FontStyle.Bold;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
        trt.anchoredPosition = Vector2.zero;
        return btn;
    }

    private void OnDestroy()
    {
        if (timeText != null)
            timeText.transform.DOKill();
        if (scoreText != null)
            scoreText.transform.DOKill();
        if (comboText != null)
            comboText.transform.DOKill();
        if (resultPanel != null)
            resultPanel.transform.DOKill();
    }
}