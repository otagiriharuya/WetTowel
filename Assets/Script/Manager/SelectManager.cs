using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class SelectManager : MonoBehaviour
{
    [SerializeField] private Text difficultyText;
    [SerializeField] private Button diffPrevButton; // 左の三角形ボタン
    [SerializeField] private Button diffNextButton; // 右の三角形ボタン

    [SerializeField] private Text modeText;
    [SerializeField] private Button modePrevButton; // 左の三角形ボタン
    [SerializeField] private Button modeNextButton; // 右の三角形ボタン

    [SerializeField] private Button startButton; // 本編ゲーム開始
    [SerializeField] private Button miniGameButton; // ミニゲーム開始（未実装用）
    [SerializeField] private Button backButton; // タイトルへ戻る

    [SerializeField] private Button ruleButton; // ルール（仕様）確認ボタン
    [SerializeField] private GameObject rulePanel; // ルール説明パネル
    [SerializeField] private Button closeRuleButton; // ルールパネル閉じるボタン

    [SerializeField] private SceneNavigator sceneNavigator;

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    // Round25: ボタンとパネルの見た目（角丸ボタン・紙テクスチャ）
    private static Sprite _btnCreamSprite;
    private static Sprite _paperSprite;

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

    // 矢印ボタン（モード・難易度の左右）：クリームのボタンの上に紺の三角を重ねる。
    // 元は三角のスプライトだけだったので、ボタンの見た目に差し替える際に矢印を子として足す。
    private static void ApplyArrowButton(Button button, bool right)
    {
        if (button == null)
            return;
        ApplyCreamButton(button);
        // 表示パネルとくっついて見えるので、外側へずらして隙間を作る
        RectTransform buttonRt = button.GetComponent<RectTransform>();
        if (buttonRt != null)
        {
            Vector2 pos = buttonRt.anchoredPosition;
            pos.x += right ? 24f : -24f;
            buttonRt.anchoredPosition = pos;
        }
        Sprite arrow = Resources.Load<Sprite>(right ? "arrow_right_navy" : "arrow_left_navy");
        if (arrow == null)
            return;
        GameObject go = new GameObject("Arrow", typeof(Image));
        go.transform.SetParent(button.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        RectTransform btnRt = button.GetComponent<RectTransform>();
        float size = btnRt != null ? Mathf.Min(btnRt.rect.width, btnRt.rect.height) * 0.55f : 44f;
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.GetComponent<Image>();
        img.sprite = arrow;
        img.color = Color.white;
        img.raycastTarget = false;
    }

    // 矢印ボタン本体と三角の両方を有効／無効の見た目にする。
    // 三角は子Imageなので、ボタンの無効化だけではグレーにならない。
    private static void SetArrowButtonEnabled(Button button, bool enabled)
    {
        if (button == null)
            return;
        button.interactable = enabled;
        Transform arrow = button.transform.Find("Arrow");
        if (arrow != null)
        {
            Image img = arrow.GetComponent<Image>();
            if (img != null)
                img.color = enabled ? Color.white : button.colors.disabledColor;
        }
    }

    // モード・難易度の表示欄に、ボタンと同じ角丸クリーム＋紺の縁を付ける。
    // 表示欄は表示文字の兄弟（親の下にある Image）なので、兄弟から探す。
    private static void ApplyPaperPanel(Text labelText)
    {
        if (labelText == null || BtnCreamSprite == null)
            return;
        Transform parent = labelText.transform.parent;
        if (parent == null)
            return;
        foreach (Transform child in parent)
        {
            if (child == labelText.transform)
                continue;
            Image img = child.GetComponent<Image>();
            if (img == null)
                continue;
            img.sprite = BtnCreamSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return;
        }
    }

    // 選択肢の定義
    private string[] _difficulties = { "EASY", "NORMAL", "HARD" };
    private int _currentDiffIndex = 1; // デフォルトはNORMAL

    private string[] _modes = { "STANDARD", "TIME ATTACK", "SCORE ATTACK", "ENDLESS" };
    private int _currentModeIndex = 0; // デフォルトはSTANDARD

    private void Start()
    {
        // ボタンと表示パネルの見た目を整える
        RestyleSelectButtons();

        // ボタンイベントの登録
        // 難易度切替
        if (diffPrevButton != null)
            diffPrevButton.onClick.AddListener(() => ChangeDifficulty(-1));
        if (diffNextButton != null)
            diffNextButton.onClick.AddListener(() => ChangeDifficulty(1));

        // モード切替
        if (modePrevButton != null)
            modePrevButton.onClick.AddListener(() => ChangeMode(-1));
        if (modeNextButton != null)
            modeNextButton.onClick.AddListener(() => ChangeMode(1));

        // ゲーム開始
        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonClicked);
        // ミニゲーム
        if (miniGameButton != null)
            miniGameButton.onClick.AddListener(OnMiniGameButtonClicked);
        // タイトルへ戻る
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);

        // ルール確認
        if (ruleButton != null)
            ruleButton.onClick.AddListener(ToggleRulePanel);
        if (closeRuleButton != null)
            closeRuleButton.onClick.AddListener(ToggleRulePanel);

        // セレクト画面の BGM を流す
        AudioManager.Instance?.PlaySelectBgm();

        // 初期UIの反映
        UpdateUI();

        if (showDebugLog)
            Debug.Log("<color=cyan>【セレクト画面】</color> 初期化が完了しました。");
    }

    // セレクトのボタンに角丸クリームのスプライトを付ける。
    // ミニゲームボタン（鍵付き・無効）と閉じるボタン（×）は今のまま。
    private void RestyleSelectButtons()
    {
        ApplyCreamButton(startButton);
        ApplyCreamButton(backButton);
        ApplyCreamButton(ruleButton);
        ApplyArrowButton(modePrevButton, false);
        ApplyArrowButton(modeNextButton, true);
        ApplyArrowButton(diffPrevButton, false);
        ApplyArrowButton(diffNextButton, true);
        ApplyPaperPanel(modeText);
        ApplyPaperPanel(difficultyText);
    }

    // 難易度の切り替え
    private void ChangeDifficulty(int direction)
    {
        _currentDiffIndex += direction;
        if (_currentDiffIndex < 0)
            _currentDiffIndex = _difficulties.Length - 1;
        else if (_currentDiffIndex >= _difficulties.Length)
            _currentDiffIndex = 0;

        UpdateUI();
        AudioManager.Instance?.PlayClick();

        // 変更時の演出
        if (difficultyText != null)
        {
            difficultyText.transform.DOKill();
            difficultyText.transform.localScale = Vector3.one;
            difficultyText.transform.DOPunchScale(Vector3.one * 0.2f, 0.15f, 5, 1f);
        }

        if (showDebugLog)
            Debug.Log($"<color=yellow>【難易度変更】</color> {_difficulties[_currentDiffIndex]}");
    }

    // モードの切り替え
    private void ChangeMode(int direction)
    {
        _currentModeIndex += direction;
        if (_currentModeIndex < 0)
            _currentModeIndex = _modes.Length - 1;
        else if (_currentModeIndex >= _modes.Length)
            _currentModeIndex = 0;

        UpdateUI();
        AudioManager.Instance?.PlayClick();

        if (modeText != null)
        {
            modeText.transform.DOKill();
            modeText.transform.localScale = Vector3.one;
            modeText.transform.DOPunchScale(Vector3.one * 0.2f, 0.15f, 5, 1f);
        }

        // TIME ATTACK と SCORE ATTACK は難易度HARD固定になる旨の自動調整・表示制御
        string selectedMode = _modes[_currentModeIndex];
        if (selectedMode == "TIME ATTACK" || selectedMode == "SCORE ATTACK")
        {
            _currentDiffIndex = 2; // HARD固定
            UpdateUI();
        }

        if (showDebugLog)
            Debug.Log($"<color=yellow>【モード変更】</color> {_modes[_currentModeIndex]}");
    }

    // UIテキストの更新
    private void UpdateUI()
    {
        string selectedMode = _modes[_currentModeIndex];

        if (difficultyText != null)
        {
            // タイム・スコアアタックはハード固定表示
            if (selectedMode == "TIME ATTACK" || selectedMode == "SCORE ATTACK")
            {
                difficultyText.text = "HARD (FIXED)";
            }
            else if (selectedMode == "ENDLESS")
            {
                difficultyText.text = "EASY → HARD";
            }
            else
            {
                difficultyText.text = _difficulties[_currentDiffIndex];
            }
        }

        if (modeText != null)
            modeText.text = _modes[_currentModeIndex];

        // TIME / SCORE ATTACK は難易度HARD固定のため、難易度ボタンを無効化する
        bool diffLocked = selectedMode == "TIME ATTACK" || selectedMode == "SCORE ATTACK";
        SetArrowButtonEnabled(diffPrevButton, !diffLocked);
        SetArrowButtonEnabled(diffNextButton, !diffLocked);
    }

    // ルール確認パネルの開閉
    private void ToggleRulePanel()
    {
        if (rulePanel == null)
            return;

        AudioManager.Instance?.PlayClick();

        bool isActive = !rulePanel.activeSelf;
        rulePanel.SetActive(isActive);

        if (isActive)
        {
            CanvasGroup cg = rulePanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 0f;
                cg.DOFade(1f, 0.25f).SetUpdate(true);
            }
            rulePanel.transform.localScale = Vector3.one * 0.9f;
            rulePanel.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    // ゲーム開始ボタン
    private void OnStartButtonClicked()
    {
        string finalDiff = _difficulties[_currentDiffIndex];
        string finalMode = _modes[_currentModeIndex];

        // 仕様上の強制固定を適用
        if (finalMode == "TIME ATTACK" || finalMode == "SCORE ATTACK")
        {
            finalDiff = "HARD";
        }

        if (showDebugLog)
            Debug.Log($"<color=green>【ゲーム開始】</color> モード: {finalMode} / 難易度: {finalDiff} で開始します。");

        // 正しい難易度(finalDiff)とモード(finalMode)を保存
        PlayerPrefs.SetString("SelectedDifficulty", finalDiff);
        PlayerPrefs.SetString("SelectedMode", finalMode);
        PlayerPrefs.Save();

        AudioManager.Instance?.PlayStart();

        if (startButton != null)
        {
            startButton.transform.DOPunchScale(Vector3.one * 0.1f, 0.15f, 10, 1f);
        }

        if (sceneNavigator != null)
        {
            sceneNavigator.LoadGameScene();
        }
    }

    // ミニゲームボタン（未実装用）
    private void OnMiniGameButtonClicked()
    {
        AudioManager.Instance?.PlayClick();
        if (showDebugLog)
            Debug.Log("<color=orange>【ミニゲーム】</color> ミニゲームは現在未実装です。今後のアップデートをお楽しみに！");

        if (miniGameButton != null)
        {
            Text label = miniGameButton.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = "準備中です";
                StartCoroutine(RevertMiniGameLabel(label));
            }
            miniGameButton.transform.DOKill();
            miniGameButton.transform.DOShakePosition(0.2f, new Vector3(10f, 0, 0), 20, 90, false, true);
        }
    }

    // ミニゲームボタンの表示を2秒後に「ミニゲーム」へ戻す
    private IEnumerator RevertMiniGameLabel(Text label)
    {
        yield return new WaitForSecondsRealtime(2f);
        if (label != null)
            label.text = "ミニゲーム";
    }

    // タイトルへ戻るボタン
    private void OnBackButtonClicked()
    {
        AudioManager.Instance?.PlayClick();
        if (sceneNavigator != null)
        {
            sceneNavigator.LoadTitleScene();
        }
    }

    private void OnDestroy()
    {
        if (difficultyText != null)
            difficultyText.transform.DOKill();
        if (modeText != null)
            modeText.transform.DOKill();
    }
}