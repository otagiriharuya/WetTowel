using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class TitleManager : MonoBehaviour
{
    [SerializeField] private Button startButton; // ゲームスタートボタン
    [SerializeField] private Button tutorialButton; // チュートリアルボタン
    [SerializeField] private Button exitButton; // ゲーム終了ボタン
    [SerializeField] private GameObject tutorialPanel; // チュートリアル表示用パネル
    [SerializeField] private Button closeTutorialButton; // チュートリアル閉じるボタン
    [SerializeField] private Transform titleLogoTransform; // タイトルロゴのトランスフォーム（演出用）

    [SerializeField] private SceneNavigator sceneNavigator; // シーン遷移コントローラー

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    // Round25: ボタンとパネルの見た目（角丸ボタン・紙テクスチャ）
    private static Sprite _btnCreamSprite;
    private static Sprite _paperSprite;
    private static Sprite _whiteSprite;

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

    private void Start()
    {
        // 仮想マウスはタイトルでも使い続ける（消さない）。設定画面で感度を変えたら
        // その場でカーソルの速さが変わるので、設定した感触をすぐ確かめられる。
        GameCursor.EnsureCreated();

        // タイトル画面の BGM を流す
        AudioManager.Instance?.PlayTitleBgm();

        // チュートリアルパネルは非表示
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }

        // ボタンイベントの登録
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartButtonClicked);
        }
        if (tutorialButton != null)
        {
            tutorialButton.onClick.AddListener(OnTutorialButtonClicked);
        }
        if (exitButton != null)
        {
            exitButton.onClick.AddListener(OnExitButtonClicked);
        }
        if (closeTutorialButton != null)
        {
            closeTutorialButton.onClick.AddListener(OnCloseTutorialButtonClicked);
        }

        // ボタンとロゴの見た目を整える（設定ボタンは遊び方ボタンの複製なので、先に整えておく）
        RestyleTitleButtons();
        RestyleLogo();

        // 設定ボタン（遊び方ボタンを複製して下に置く）と設定パネルを作る
        SetupSettingsButton();

        // クレジットボタン（左下）とバージョン表記（右下）
        SetupCreditsButton();

        // タイトルロゴの登場演出（DOTween）
        if (titleLogoTransform != null)
        {
            titleLogoTransform.localScale = Vector3.zero;
            titleLogoTransform.DOScale(Vector3.one, 0.6f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        if (showDebugLog)
            Debug.Log("<color=cyan>【タイトル画面】</color> 初期化が完了しました。");
    }

    // タイトルの3つのボタンに角丸クリームのスプライトを付ける。
    private void RestyleTitleButtons()
    {
        ApplyCreamButton(startButton);
        ApplyCreamButton(tutorialButton);
        ApplyCreamButton(exitButton);
    }

    // タイトルロゴを居酒屋の暖簾にする。文字はクリーム色で大きく。
    private void RestyleLogo()
    {
        if (titleLogoTransform == null)
            return;
        Image logoImg = titleLogoTransform.GetComponent<Image>();
        if (logoImg == null)
            return;
        Sprite noren = Resources.Load<Sprite>("logo_noren");
        if (noren != null)
        {
            logoImg.sprite = noren;
            logoImg.type = Image.Type.Simple;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;
        }
        RectTransform logoRt = titleLogoTransform as RectTransform;
        if (logoRt != null)
            logoRt.sizeDelta = new Vector2(920f, 390f);
        Text logoText = titleLogoTransform.GetComponentInChildren<Text>();
        if (logoText != null)
        {
            logoText.color = new Color(0.968f, 0.937f, 0.847f, 1f);
            logoText.fontSize = 150;
            logoText.fontStyle = FontStyle.Bold;
            RectTransform textRt = logoText.rectTransform;
            textRt.sizeDelta = new Vector2(920f, 300f);
            textRt.anchoredPosition = new Vector2(0f, 28f);
        }
    }

    // 設定ボタンは遊び方ボタンの見た目をそのまま複製する。シーン変更はしない。
    private void SetupSettingsButton()
    {
        if (tutorialButton == null)
            return;

        Button settingsButton = Instantiate(tutorialButton, tutorialButton.transform.parent);
        settingsButton.name = "SettingsButton";
        // 遊び方ボタンの直後に置く。Canvas の末尾に置くと遊び方パネルより前に出てしまうため。
        settingsButton.transform.SetSiblingIndex(tutorialButton.transform.GetSiblingIndex() + 1);
        settingsButton.onClick.RemoveAllListeners();
        RectTransform srt = settingsButton.GetComponent<RectTransform>();
        if (srt != null)
        {
            // 終了ボタン（EndButton）が (0,-400) にあるため、設定ボタンは左上に小さく置く。
            // 以前は (0,-400) に置いて終了ボタンを完全に覆い、終了できなくなっていた。
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(30f, -30f);
            srt.sizeDelta = new Vector2(220f, 80f);
        }
        Text label = settingsButton.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.text = "\u8a2d\u5b9a"; // Shift-JIS ファイルのため日本語はエスケープする（UTF-8 誤読で文字化けするため）
            label.fontSize = 32;
        }

        // 設定パネルは Canvas 直下に実行時に作る（SettingsPanel が UI を組み立てる）
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;
        GameObject panelGo = new GameObject("SettingsPanel", typeof(SettingsPanel));
        panelGo.transform.SetParent(canvas.transform, false);
        // 遊び方パネルの直前に置く（HowTo表示時に設定UIが前に出ないように）。
        if (tutorialPanel != null)
            panelGo.transform.SetSiblingIndex(tutorialPanel.transform.GetSiblingIndex());
        SettingsPanel settingsPanel = panelGo.GetComponent<SettingsPanel>();
        Font font = label != null ? label.font : null;
        settingsPanel.Setup(font);
        settingsButton.onClick.AddListener(settingsPanel.Open);
    }

    // クレジットボタンは遊び方ボタンの見た目を複製して左下に置く。バージョンは右下。
    private void SetupCreditsButton()
    {
        if (tutorialButton == null)
            return;

        Button creditsButton = Instantiate(tutorialButton, tutorialButton.transform.parent);
        creditsButton.name = "CreditsButton";
        creditsButton.transform.SetSiblingIndex(tutorialButton.transform.GetSiblingIndex() + 1);
        creditsButton.onClick.RemoveAllListeners();
        RectTransform crt = creditsButton.GetComponent<RectTransform>();
        if (crt != null)
        {
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0f, 0f);
            crt.anchoredPosition = new Vector2(30f, 30f);
            crt.sizeDelta = new Vector2(260f, 80f);
        }
        Text label = creditsButton.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.text = "\u30af\u30ec\u30b8\u30c3\u30c8"; // Shift-JIS ファイルのため日本語はエスケープする
            label.fontSize = 32;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;
        GameObject panelGo = new GameObject("CreditsPanel", typeof(CreditsPanel));
        panelGo.transform.SetParent(canvas.transform, false);
        if (tutorialPanel != null)
            panelGo.transform.SetSiblingIndex(tutorialPanel.transform.GetSiblingIndex());
        CreditsPanel creditsPanel = panelGo.GetComponent<CreditsPanel>();
        Font font = label != null ? label.font : null;
        creditsPanel.Setup(font);
        creditsButton.onClick.AddListener(creditsPanel.Open);

        // バージョン表記（右下）。Application.version は Player Settings の Version。
        GameObject versionGo = new GameObject("VersionLabel", typeof(Text));
        versionGo.transform.SetParent(canvas.transform, false);
        if (tutorialPanel != null)
            versionGo.transform.SetSiblingIndex(tutorialPanel.transform.GetSiblingIndex());
        Text versionText = versionGo.GetComponent<Text>();
        versionText.font = font;
        versionText.fontSize = 30;
        versionText.color = new Color(0.18f, 0.29f, 0.42f, 1f);
        versionText.fontStyle = FontStyle.Bold;
        versionText.text = "Ver " + Application.version;
        versionText.alignment = TextAnchor.MiddleRight;
        versionText.raycastTarget = false;
        versionText.horizontalOverflow = HorizontalWrapMode.Overflow;
        versionText.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform vrt = versionGo.GetComponent<RectTransform>();
        vrt.anchorMin = new Vector2(1f, 0f);
        vrt.anchorMax = new Vector2(1f, 0f);
        vrt.pivot = new Vector2(1f, 0f);
        vrt.anchoredPosition = new Vector2(-30f, 30f);
        vrt.sizeDelta = new Vector2(300f, 48f);
    }

    private void OnStartButtonClicked()
    {
        if (showDebugLog)
            Debug.Log("<color=yellow>【タイトル】</color> スタートボタンが押されました。セレクトシーンへ遷移します。");

        // ボタンクリック時のフィードバック演出を挟んでから遷移
        if (startButton != null)
        {
            startButton.transform.DOPunchScale(Vector3.one * 0.1f, 0.15f, 10, 1f);
        }

        AudioManager.Instance?.PlayStart();

        if (sceneNavigator != null)
        {
            // セレクトシーンへ遷移（セレクトを挟まない場合は直接 LoadGameScene() でも可）
            sceneNavigator.LoadSelectScene();
        }
    }

    private void OnTutorialButtonClicked()
    {
        AudioManager.Instance?.PlayClick();
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
            CanvasGroup cg = tutorialPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 0f;
                cg.DOFade(1f, 0.3f);
            }
            if (showDebugLog)
                Debug.Log("<color=cyan>【チュートリアル】</color> パネルを開きました。");
        }
    }

    private void OnExitButtonClicked()
    {
        AudioManager.Instance?.PlayClick();
        if (exitButton != null)
        {
            exitButton.transform.DOPunchScale(Vector3.one * 0.1f, 0.15f, 10, 1f);
        }

        if (showDebugLog)
            Debug.Log("<color=red>【ゲーム終了】</color> アプリケーションを終了します。");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Unityエディター上での再生停止
#else
        Application.Quit(); // 実機（ビルド後）でのアプリ終了
#endif
    }

    private void OnCloseTutorialButtonClicked()
    {
        AudioManager.Instance?.PlayClick();
        if (tutorialPanel != null)
        {
            CanvasGroup cg = tutorialPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOFade(0f, 0.2f).OnComplete(() => tutorialPanel.SetActive(false));
            }
            else
            {
                tutorialPanel.SetActive(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (titleLogoTransform != null)
        {
            titleLogoTransform.DOKill();
        }
    }
}