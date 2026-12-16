using UnityEngine;
using UnityEngine.UI;

// クレジット画面。タイトル画面の「クレジット」ボタンから開く。
// 設定画面（SettingsPanel）と同じ紺×クリームのパネルで、実行時に組み立てる。
public class CreditsPanel : MonoBehaviour
{
    private GameObject _root;
    private Font _font;
    private Sprite _whiteSprite;
    private Color _navy = new Color(0.18f, 0.29f, 0.42f, 1f);
    private Color _cream = new Color(0.968f, 0.937f, 0.847f, 1f);
    private Color _ink = new Color(0.2f, 0.2f, 0.2f, 1f);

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

    // TitleManager から呼ぶ
    public void Setup(Font font)
    {
        if (_root != null)
            return;
        _font = font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        BuildUI();
        _root.SetActive(false);
    }

    public bool IsOpen => _root != null && _root.activeSelf;

    public void Open()
    {
        _root.SetActive(true);
        AudioManager.Instance?.PlayClick();
    }

    public void Close()
    {
        AudioManager.Instance?.PlayClick();
        _root.SetActive(false);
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

        // 紺の枠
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

        // クリームのパネル
        GameObject panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(_root.transform, false);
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
            panelImg.sprite = WhiteSprite;
            panelImg.color = _cream;
        }

        // 紺の見出しバー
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
        MakeLabel(headerBar.transform, "Title", "クレジット", 0f, 0f, 1400f, 110f, 56, TextAnchor.MiddleCenter, _cream, true);

        // ゲーム名とバージョン（見出しは中央）
        MakeLabel(parent, "GameTitle", "おしぼり道", 200f, 150f, 1000f, 72f, 56, TextAnchor.MiddleCenter, _navy, true);
        MakeLabel(parent, "Version", "Ver " + Application.version, 200f, 230f, 1000f, 48f, 34, TextAnchor.MiddleCenter, _ink, false);

        // 本文は左揃えのブロックを中央に置く
        float x = 300f;
        MakeLabel(parent, "Maker", "制作　　　　小田切遙陽", x, 330f, 900f, 52f, 38, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "Sound", "サウンド　　自作", x, 398f, 900f, 52f, 38, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "Engine", "エンジン　　Unity / DOTween", x, 466f, 900f, 52f, 38, TextAnchor.MiddleLeft, _ink, false);

        // フォントのライセンス表記
        MakeLabel(parent, "Font", "フォント　　M PLUS Rounded 1c", x, 552f, 900f, 52f, 38, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "FontCopyright1", "Copyright 2016 The Rounded M+ Project Authors.", x, 616f, 900f, 40f, 28, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "FontCopyright2", "Copyright 2021 The M+ FONTS Project Authors", x, 656f, 900f, 40f, 28, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "FontLicense", "SIL Open Font License 1.1", x, 696f, 900f, 40f, 28, TextAnchor.MiddleLeft, _ink, false);
        MakeLabel(parent, "FontLicenseNote", "ライセンス全文は StreamingAssets/Licenses フォルダに同梱しています", x, 736f, 1000f, 40f, 28, TextAnchor.MiddleLeft, _ink, false);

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
        Button closeButton = MakeButton(parent, "CreditsCloseButton", "閉じる", 450f, 800f, 500f, 70f, 36);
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
}
