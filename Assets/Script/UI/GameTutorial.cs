using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameTutorial : MonoBehaviour
{
    public const string TutorialDoneKey = "WetTowel_TutorialDone";

    [SerializeField] private GameObject panel; // チュートリアル表示用パネル全体
    [SerializeField] private Text stepText; // 手順文を表示するText
    [SerializeField] private Button nextButton; // 「次へ」ボタン
    [SerializeField] private Button skipButton; // 「スキップ」ボタン
    [SerializeField] private Text stepLabel; // 「1 / 5」などの進行表示
    [SerializeField] private Button helpButton; // ゲーム画面の「？」ボタン（再表示用）

    // おしぼり提供の一連の流れ（既存ルールの説明のみ）
    // Round7：カウンターの下にスロットが並ぶ新しい配置に合わせた短い事実文
    private static readonly string[] Steps =
    {
"おしぼりを取る\nカウンターの下、左端のタオルの山からドラッグする。",
"温度を整える\n保温庫で温める。保冷庫で冷やす。\n100℃で焦げる。0℃でカチコチになる。",
"要求温度を見る\n客の頭上の吹き出しの温度に合わせる。\n温度が近いほど評価が高い。",
"客に渡す\n客へドラッグする。\nPERFECTだと残り時間が2秒増える。\nSTANDARDとSCORE ATTACKのみ。",
"我慢ゲージに気をつける\n客の頭の横の我慢ゲージが0になると客は帰る。\n焦げ・カチコチのおしぼりはゴミ箱へ。",
"客のタイプ\n頭の上のマークでタイプがわかる。\n！はせっかち、マークなしはふつう、♪はのんびり。\n★はボーナスキャラ。点が3倍。PERFECTで+3秒。"
};

    private int _currentStep;
    private bool _isShowing;

    // Round25: ボタンとパネルの見た目（角丸ボタン・紙テクスチャ）
    private static Sprite _btnCreamSprite;
    private static Sprite _paperSprite;
    private static Sprite _whiteSprite;
    private bool _restyled;

    private static Sprite BtnCreamSprite
    {
        get
        {
            if (_btnCreamSprite == null)
                _btnCreamSprite = Resources.Load<Sprite>("btn_cream");
            return _btnCreamSprite;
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

    private static Sprite WhiteSprite
    {
        get
        {
            if (_whiteSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            }
            return _whiteSprite;
        }
    }

    // ボタンに角丸クリームのスプライトを付ける（9-slice）。文字色は変えない。
    private static void ApplyCreamButton(Button button)
    {
        if (button == null || BtnCreamSprite == null)
            return;
        Image img = button.GetComponent<Image>();
        if (img == null)
            return;
        img.sprite = BtnCreamSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
    }

    // チュートリアル表示中かどうか
    public bool IsShowing => _isShowing;

    private void Start()
    {
        RestylePanel();

        if (nextButton != null)
            nextButton.onClick.AddListener(OnNextButtonClicked);
        if (skipButton != null)
            skipButton.onClick.AddListener(FinishTutorial);
        if (helpButton != null)
            helpButton.onClick.AddListener(ShowTutorial);

        SetPanelVisible(false);

        // 初回プレイ時のみチュートリアルを表示する
        if (PlayerPrefs.GetInt(TutorialDoneKey, 0) == 0)
            StartCoroutine(ShowAfterFirstFrame());
    }

    private IEnumerator ShowAfterFirstFrame()
    {
        // GameManager.Start() などの初期化が終わってから表示する
        yield return null;
        ShowTutorial();
    }

    // チュートリアルの箱を紙テクスチャ＋紺の枠に、次へ／スキップボタンに角丸クリームを付ける。
    // 「？」ボタンは今のまま。
    private void RestylePanel()
    {
        if (_restyled)
            return;
        _restyled = true;

        ApplyCreamButton(nextButton);
        ApplyCreamButton(skipButton);

        if (panel == null)
            return;
        Transform boxTf = panel.transform.Find("TutorialBox");
        if (boxTf == null)
            return;
        Image boxImg = boxTf.GetComponent<Image>();
        if (boxImg != null && PaperSprite != null)
        {
            boxImg.sprite = PaperSprite;
            boxImg.type = Image.Type.Tiled;
            boxImg.color = Color.white;
        }
        RectTransform boxRt = boxTf as RectTransform;
        if (boxRt == null)
            return;
        GameObject frame = new GameObject("TutorialBoxFrame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(panel.transform, false);
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = boxRt.anchorMin;
        frameRt.anchorMax = boxRt.anchorMax;
        frameRt.pivot = boxRt.pivot;
        frameRt.anchoredPosition = boxRt.anchoredPosition;
        frameRt.sizeDelta = boxRt.sizeDelta + new Vector2(16f, 16f);
        Image frameImg = frame.GetComponent<Image>();
        frameImg.sprite = WhiteSprite;
        frameImg.color = new Color(0.18f, 0.29f, 0.42f, 1f);
        frame.transform.SetSiblingIndex(boxTf.GetSiblingIndex());
    }

    // チュートリアルを表示する（「？」ボタンからも呼ぶ）
    public void ShowTutorial()
    {
        // プレイ中・ポーズ中でなければ開かない（結果画面などで時間を戻してしまわないため）
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing
            && GameManager.Instance.CurrentState != GameState.Paused)
            return;

        _isShowing = true;
        _currentStep = 0;
        ShowStep(_currentStep);
        Time.timeScale = 0f;
    }

    // 指定したページを表示
    private void ShowStep(int stepIndex)
    {
        _currentStep = Mathf.Clamp(stepIndex, 0, Steps.Length - 1);

        SetPanelVisible(true);

        if (stepText != null)
            stepText.text = Steps[_currentStep];

        if (stepLabel != null)
            stepLabel.text = $"{_currentStep + 1} / {Steps.Length}";

        if (nextButton != null)
        {
            Text label = nextButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = _currentStep >= Steps.Length - 1 ? "はじめる" : "次へ";
        }
    }

    // 次へボタンが押されたときの処理
    private void OnNextButtonClicked()
    {
        if (_currentStep >= Steps.Length - 1)
        {
            FinishTutorial();
            return;
        }
        ShowStep(_currentStep + 1);
    }

    // チュートリアルを閉じてプレイを再開
    public void FinishTutorial()
    {
        _isShowing = false;

        SetPanelVisible(false);

        // プレイ中なら時間を再開する
        if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            Time.timeScale = 1f;

        PlayerPrefs.SetInt(TutorialDoneKey, 1);
        PlayerPrefs.Save();
    }

    // パネルの表示・非表示の切替
    private void SetPanelVisible(bool visible)
    {
        if (panel == null)
            return;
        if (panel != gameObject)
        {
            panel.SetActive(visible);
            return;
        }
        Image dim = GetComponent<Image>();
        if (dim != null)
            dim.enabled = visible;
        foreach (Transform child in panel.transform)
            child.gameObject.SetActive(visible);
    }
}