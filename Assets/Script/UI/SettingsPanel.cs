using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    private const string KeyBgm = "Setting_BgmVolume";
    private const string KeySe = "Setting_SeVolume";
    private const string KeySensitivity = "Setting_DragSensitivity";

    private GameObject _root;
    private Font _font;
    private Sprite _whiteSprite;
    private Color _navy = new Color(0.18f, 0.29f, 0.42f, 1f);
    private Color _cream = new Color(0.968f, 0.937f, 0.847f, 1f);
    private Color _ink = new Color(0.2f, 0.2f, 0.2f, 1f);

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

    private Slider _bgmSlider;
    private Text _bgmValue;
    private Slider _seSlider;
    private Text _seValue;
    private Slider _sensSlider;
    private Text _sensValue;
    private Text _tutorialButtonText;

    // TitleManager から呼ぶ
    public void Setup(Font font)
    {
        if (_root != null)
            return;
        _font = font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        BuildUI();
        _root.SetActive(false);
    }

    // パネルが開いているかどうか（ポーズ画面から再開時に閉じる判定に使う）
    public bool IsOpen => _root != null && _root.activeSelf;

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

        float sens = GameCursor.Sensitivity;
        _sensSlider.SetValueWithoutNotify(sens);
        _sensValue.text = "×" + sens.ToString("F1");

        RefreshTutorialButton();
    }

    private void RefreshTutorialButton()
    {
        bool willShow = PlayerPrefs.GetInt(GameTutorial.TutorialDoneKey, 0) == 0;
        _tutorialButtonText.text = willShow ? "次回表示する" : "表示しない";
    }

    private void BuildUI()
    {
        // 暗い背景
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

        // 紺の枠（クリームのパネルより少し大きくして縁にする）
        GameObject frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(_root.transform, false);
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = new Vector2(0.5f, 0.5f);
        frameRt.anchorMax = new Vector2(0.5f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.anchoredPosition = Vector2.zero;
        frameRt.sizeDelta = new Vector2(1416f, 976f);
        Image frameImg = frame.GetComponent<Image>();
        frameImg.sprite = WhiteSprite;
        frameImg.color = _navy;

        // クリームのパネル（ゲームの色）
        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(_root.transform, false);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(1400f, 960f); // タイトル画面の設定ボタン（y=-400）まで隠れる高さにする
        Image panelImg = panel.GetComponent<Image>();
        if (PaperSprite != null)
        {
            panelImg.sprite = PaperSprite;
            panelImg.type = Image.Type.Tiled;
            panelImg.color = Color.white;
        }
        else
        {
            panelImg.sprite = WhiteSprite;
            panelImg.color = _cream;
        }

        // 紺の見出しバー（ポーズ画面と同じ色）
        GameObject headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
        headerBar.transform.SetParent(panel.transform, false);
        RectTransform headerRt = headerBar.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 110f);
        Image headerImg = headerBar.GetComponent<Image>();
        headerImg.sprite = WhiteSprite;
        headerImg.color = _navy;

        Transform parent = panel.transform;
        MakeLabel(headerBar.transform, "Title", "設定", 0f, 0f, 1400f, 110f, 56, TextAnchor.MiddleCenter, _cream, true);

        float rowY = 120f;
        float rowH = 150f;

        // BGM音量
        MakeLabel(parent, "BgmLabel", "BGM音量", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        _bgmSlider = MakeSlider(parent, "BgmSlider", 520f, rowY + 10f, 620f, 44f, 0f, 100f, 35f);
        _bgmSlider.wholeNumbers = true;
        _bgmSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.Instance?.SetBgmVolume(v / 100f);
            _bgmValue.text = Mathf.RoundToInt(v) + "%";
        });
        _bgmValue = MakeLabel(parent, "BgmValue", "35%", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _navy, false);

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
        _seValue = MakeLabel(parent, "SeValue", "80%", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _navy, false);

        // ドラッグ感度
        rowY += rowH;
        MakeLabel(parent, "SensLabel", "ドラッグ感度", 60f, rowY, 420f, 64f, 40, TextAnchor.MiddleLeft, _navy, true);
        _sensSlider = MakeSlider(parent, "SensSlider", 520f, rowY + 10f, 620f, 44f, 0.5f, 2.0f, 1.0f);
        _sensSlider.onValueChanged.AddListener(v =>
        {
            float s = Mathf.Round(v * 10f) / 10f;
            GameCursor.Sensitivity = s;
            PlayerPrefs.SetFloat(KeySensitivity, s);
            PlayerPrefs.Save();
            _sensValue.text = "×" + s.ToString("F1");
            if (Mathf.Abs(_sensSlider.value - s) > 0.001f)
                _sensSlider.SetValueWithoutNotify(s);
        });
        _sensValue = MakeLabel(parent, "SensValue", "×1.0", 1170f, rowY, 170f, 64f, 40, TextAnchor.MiddleLeft, _navy, false);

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

        // 青海波の帯（枠の内側に収める。閉じるボタンの下）
        if (WaveSprite != null)
        {
            GameObject waveGo = new GameObject("WaveBand", typeof(RectTransform), typeof(Image));
            waveGo.transform.SetParent(parent, false);
            Image waveImg = waveGo.GetComponent<Image>();
            waveImg.sprite = WaveSprite;
            waveImg.color = Color.white;
            waveImg.raycastTarget = false;
            RectTransform waveRt = waveGo.GetComponent<RectTransform>();
            waveRt.anchorMin = new Vector2(0f, 1f);
            waveRt.anchorMax = new Vector2(0f, 1f);
            waveRt.pivot = new Vector2(0f, 1f);
            waveRt.anchoredPosition = new Vector2(20f, -884f);
            waveRt.sizeDelta = new Vector2(1360f, 56f);
        }

        // 閉じる
        Button closeButton = MakeButton(parent, "SettingsCloseButton", "閉じる", 450f, 800f, 500f, 70f, 36);
        closeButton.onClick.AddListener(Close);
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
        if (BtnNavySprite != null)
        {
            img.sprite = BtnNavySprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.sprite = WhiteSprite;
            img.color = _navy;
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
        t.font = _font;
        t.fontSize = fontSize;
        t.color = _cream;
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
        bgImg.color = new Color(0.83f, 0.76f, 0.62f, 1f);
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
