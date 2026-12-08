using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// タイトル画面の設定パネル。UIは実行時に作る（シーン変更なし）。
// 音量は AudioManager、感度は DraggableItem、画面は Screen、チュートリアルは PlayerPrefs が持つ。
public class SettingsPanel : MonoBehaviour
{
    private const string KeyBgm = "Setting_BgmVolume";
    private const string KeySe = "Setting_SeVolume";
    private const string KeySensitivity = "Setting_DragSensitivity";
    private const string KeyFullscreen = "Setting_Fullscreen";
    private const string KeyResW = "Setting_ResolutionW";
    private const string KeyResH = "Setting_ResolutionH";

    private GameObject _root;
    private Font _font;
    private Sprite _whiteSprite;
    private Color _navy = new Color(0.18f, 0.29f, 0.42f, 1f);
    private Color _cream = new Color(0.968f, 0.937f, 0.847f, 1f);
    private Color _ink = new Color(0.2f, 0.2f, 0.2f, 1f);

    private Slider _bgmSlider;
    private Text _bgmValue;
    private Slider _seSlider;
    private Text _seValue;
    private Slider _sensSlider;
    private Text _sensValue;
    private Text _screenButtonText;
    private Text _resValue;
    private Text _tutorialButtonText;

    private List<Vector2Int> _resolutions = new List<Vector2Int>();
    private int _resIndex = -1;

    // TitleManager から呼ぶ。font は設定ボタンのラベルの書体（M PLUS Rounded 1c）。
    public void Setup(Font font)
    {
        if (_root != null)
            return;
        _font = font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        BuildUI();
        _root.SetActive(false);
    }

    public void Open()
    {
        Refresh();
        _root.SetActive(true);
        AudioManager.Instance?.PlayClick();
    }

    public void Close()
    {
        AudioManager.Instance?.PlayClick();
        _root.SetActive(false);
    }

    // パネルを開く時と画面設定を変えた時に、全コントロールを今の状態に合わせる。
    private void Refresh()
    {
        AudioManager am = AudioManager.Instance;
        float bgm = am != null ? am.BgmVolume : PlayerPrefs.GetFloat(KeyBgm, 0.35f);
        float se = am != null ? am.SeVolume : PlayerPrefs.GetFloat(KeySe, 0.8f);
        _bgmSlider.SetValueWithoutNotify(bgm * 100f);
        _bgmValue.text = Mathf.RoundToInt(bgm * 100f) + "%";
        _seSlider.SetValueWithoutNotify(se * 100f);
        _seValue.text = Mathf.RoundToInt(se * 100f) + "%";

        float sens = DraggableItem.DragSensitivity;
        _sensSlider.SetValueWithoutNotify(sens);
        _sensValue.text = "×" + sens.ToString("F1");

        _screenButtonText.text = Screen.fullScreen ? "フルスクリーン" : "ウィンドウ";
        RefreshResolutionList();
        RefreshTutorialButton();
    }

    private void RefreshTutorialButton()
    {
        bool willShow = PlayerPrefs.GetInt(GameTutorial.TutorialDoneKey, 0) == 0;
        _tutorialButtonText.text = willShow ? "次回表示する" : "表示しない";
    }

    private void RefreshResolutionList()
    {
        _resolutions.Clear();
        foreach (Resolution r in Screen.resolutions)
        {
            if (r.width * 9 != r.height * 16)
                continue;
            Vector2Int v = new Vector2Int(r.width, r.height);
            if (!_resolutions.Contains(v))
                _resolutions.Add(v);
        }
        _resolutions.Sort((a, b) => a.x.CompareTo(b.x));
        if (_resolutions.Count == 0)
            _resolutions.Add(new Vector2Int(Screen.width, Screen.height));
        _resIndex = _resolutions.FindIndex(v => v.x == Screen.width && v.y == Screen.height);
        if (_resIndex < 0)
            _resIndex = _resolutions.Count - 1;
        _resValue.text = _resolutions[_resIndex].x + "×" + _resolutions[_resIndex].y;
    }

    private void BuildUI()
    {
        // 暗い背景（後ろのタイトルボタンへの誤タップを防ぐ）
        _root = new GameObject("PanelRoot", typeof(RectTransform), typeof(Image));
        _root.transform.SetParent(transform, false);
        RectTransform rootRt = _root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.anchoredPosition = Vector2.zero;
        rootRt.sizeDelta = Vector2.zero;
        Image dim = _root.GetComponent<Image>();
        dim.sprite = WhiteSprite;
        dim.color = new Color(0f, 0f, 0f, 0.4f);

        // 白いパネル（中央 1400×820）
        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(_root.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(1400f, 960f); // タイトル画面の設定ボタン（y=-400）まで隠れる高さにする
        Image panelImg = panel.GetComponent<Image>();
        panelImg.sprite = WhiteSprite;
        panelImg.color = Color.white;

        Transform parent = panel.transform;
        MakeLabel(parent, "Title", "設定", 0f, 20f, 1400f, 80f, 56, TextAnchor.MiddleCenter, _ink, true);

        float rowY = 120f;
        float rowH = 100f;

        // BGM音量
        MakeLabel(parent, "BgmLabel", "BGM音量", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        _bgmSlider = MakeSlider(parent, "BgmSlider", 520f, rowY + 10f, 620f, 44f, 0f, 100f, 35f);
        _bgmSlider.wholeNumbers = true;
        _bgmSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetBgmVolume(v / 100f);
            _bgmValue.text = Mathf.RoundToInt(v) + "%";
        });
        _bgmValue = MakeLabel(parent, "BgmValue", "35%", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _ink, false);

        // SE音量
        rowY += rowH;
        MakeLabel(parent, "SeLabel", "SE音量", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        _seSlider = MakeSlider(parent, "SeSlider", 520f, rowY + 10f, 620f, 44f, 0f, 100f, 80f);
        _seSlider.wholeNumbers = true;
        _seSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetSeVolume(v / 100f);
            _seValue.text = Mathf.RoundToInt(v) + "%";
        });
        _seValue = MakeLabel(parent, "SeValue", "80%", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _ink, false);

        // ドラッグ感度
        rowY += rowH;
        MakeLabel(parent, "SensLabel", "ドラッグ感度", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        _sensSlider = MakeSlider(parent, "SensSlider", 520f, rowY + 10f, 620f, 44f, 0.5f, 2.0f, 1.0f);
        _sensSlider.onValueChanged.AddListener(v =>
        {
            float s = Mathf.Round(v * 10f) / 10f;
            DraggableItem.DragSensitivity = s;
            PlayerPrefs.SetFloat(KeySensitivity, s);
            PlayerPrefs.Save();
            _sensValue.text = "×" + s.ToString("F1");
            if (Mathf.Abs(_sensSlider.value - s) > 0.001f)
                _sensSlider.SetValueWithoutNotify(s);
        });
        _sensValue = MakeLabel(parent, "SensValue", "×1.0", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _ink, false);

        // 画面
        rowY += rowH;
        MakeLabel(parent, "ScreenLabel", "画面", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        Button screenButton = MakeButton(parent, "SettingsScreenButton", "ウィンドウ", 520f, rowY, 620f, 64f, 36);
        _screenButtonText = screenButton.GetComponentInChildren<Text>();
        screenButton.onClick.AddListener(() =>
        {
            bool full = !Screen.fullScreen;
            Screen.SetResolution(Screen.width, Screen.height, full);
            PlayerPrefs.SetInt(KeyFullscreen, full ? 1 : 0);
            PlayerPrefs.Save();
            Refresh();
        });

        // 解像度
        rowY += rowH;
        MakeLabel(parent, "ResLabel", "解像度", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        Button resPrev = MakeButton(parent, "SettingsResPrevButton", "<", 520f, rowY, 90f, 64f, 40);
        resPrev.onClick.AddListener(() => CycleResolution(-1));
        _resValue = MakeLabel(parent, "ResValue", "1920×1080", 630f, rowY, 420f, 64f, 40, TextAnchor.MiddleCenter, _ink, false);
        Button resNext = MakeButton(parent, "SettingsResNextButton", ">", 1070f, rowY, 90f, 64f, 40);
        resNext.onClick.AddListener(() => CycleResolution(1));

        // チュートリアル
        rowY += rowH;
        MakeLabel(parent, "TutorialLabel", "チュートリアル", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        Button tutorialButton = MakeButton(parent, "SettingsTutorialButton", "次回表示する", 520f, rowY, 620f, 64f, 36);
        _tutorialButtonText = tutorialButton.GetComponentInChildren<Text>();
        tutorialButton.onClick.AddListener(() =>
        {
            int done = PlayerPrefs.GetInt(GameTutorial.TutorialDoneKey, 0);
            PlayerPrefs.SetInt(GameTutorial.TutorialDoneKey, done == 0 ? 1 : 0);
            PlayerPrefs.Save();
            RefreshTutorialButton();
        });

        // 閉じる
        Button closeButton = MakeButton(parent, "SettingsCloseButton", "閉じる", 450f, 800f, 500f, 70f, 36);
        closeButton.onClick.AddListener(Close);
    }

    private void CycleResolution(int dir)
    {
        if (_resolutions.Count == 0)
            return;
        _resIndex = (_resIndex + dir + _resolutions.Count) % _resolutions.Count;
        Vector2Int r = _resolutions[_resIndex];
        Screen.SetResolution(r.x, r.y, Screen.fullScreen);
        PlayerPrefs.SetInt(KeyResW, r.x);
        PlayerPrefs.SetInt(KeyResH, r.y);
        PlayerPrefs.Save();
        _resValue.text = r.x + "×" + r.y;
    }

    private Sprite WhiteSprite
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

    private Text MakeLabel(Transform parent, string name, string text, float x, float yTop, float w, float h, int fontSize, TextAnchor align, Color color, bool bold)
    {
        GameObject go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = _font;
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

    private Button MakeButton(Transform parent, string name, string label, float x, float yTop, float w, float h, int fontSize)
    {
        GameObject go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = WhiteSprite;
        img.color = _cream;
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
        t.font = _font;
        t.fontSize = fontSize;
        t.color = _ink;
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

    private Slider MakeSlider(Transform parent, string name, float x, float yTop, float w, float h, float min, float max, float value)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -yTop);
        rt.sizeDelta = new Vector2(w, h);
        Slider slider = go.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.direction = Slider.Direction.LeftToRight;

        // 背景（トラック。クリックでも動かせるよう raycast は残す）
        GameObject bg = new GameObject("Background", typeof(Image));
        bg.transform.SetParent(go.transform, false);
        Image bgImg = bg.GetComponent<Image>();
        bgImg.sprite = WhiteSprite;
        bgImg.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;
        bgRt.anchoredPosition = Vector2.zero;

        // 塗りつぶし
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(go.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.anchoredPosition = Vector2.zero;
        faRt.sizeDelta = Vector2.zero;
        GameObject fill = new GameObject("Fill", typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        Image fillImg = fill.GetComponent<Image>();
        fillImg.sprite = WhiteSprite;
        fillImg.color = _navy;
        fillImg.raycastTarget = false;
        RectTransform fRt = fill.GetComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0f, 0f);
        fRt.anchorMax = new Vector2(0f, 1f);
        fRt.pivot = new Vector2(0f, 0.5f);
        fRt.anchoredPosition = Vector2.zero;
        fRt.sizeDelta = Vector2.zero;

        // つまみ
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(go.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.sizeDelta = new Vector2(-28f, 0f);
        haRt.anchoredPosition = Vector2.zero;
        GameObject handle = new GameObject("Handle", typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        Image hImg = handle.GetComponent<Image>();
        hImg.sprite = WhiteSprite;
        hImg.color = Color.white;
        RectTransform hRt = handle.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 0.5f);
        hRt.anchorMax = new Vector2(0f, 0.5f);
        hRt.pivot = new Vector2(0.5f, 0.5f);
        hRt.sizeDelta = new Vector2(28f, 60f);
        hRt.anchoredPosition = Vector2.zero;

        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        return slider;
    }
}
