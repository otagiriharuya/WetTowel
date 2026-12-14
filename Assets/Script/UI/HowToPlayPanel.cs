using UnityEngine;
using UnityEngine.UI;

public class HowToPlayPanel : MonoBehaviour
{
    public enum PanelKind { Flow, Rules }

    [SerializeField] private PanelKind kind = PanelKind.Flow;
    [SerializeField] private Text bodyText; // 説明文を表示するText（既存のプレースホルダーText）
    [SerializeField] private Text headingText; // 見出しを表示するText（各ページの1行目。中央寄せ）
    [SerializeField] private Button prevButton; // 「前へ」ボタン
    [SerializeField] private Button nextButton; // 「次へ」ボタン
    [SerializeField] private Text pageLabel; // 「1 / 3」などのページ表示
    [SerializeField] private Font boldFont; // 表の太字セル用の太字フォント（未設定の時は bodyText のフォントを使う）
    [SerializeField] private Font regularFont; // 表の通常セル用の通常フォント（未設定の時は bodyText のフォントを使う）

    // 各ページの表（実行時に作る。文バージョンは FlowPages / RulesPages に残し、表が出せない時の予備にする）
    private GameObject _tableRoot;
    private Sprite _tableWhiteSprite;
    // ゲームの配色
    private static readonly Color TableNavy = new Color(0.18f, 0.29f, 0.42f, 1f);
    private static readonly Color TableCream = new Color(0.97f, 0.94f, 0.85f, 1f);
    private static readonly Color TypeMarkRed = new Color(1.0f, 0.42f, 0.37f);
    private static readonly Color TypeMarkGreen = new Color(0.44f, 0.81f, 0.59f);
    private static readonly Color TypeMarkGold = new Color(0.96f, 0.72f, 0.11f);
    private static readonly Color TableWarmRed = new Color(0.70f, 0.25f, 0.16f, 1f);
    private static readonly Color TableLeafGreen = new Color(0.29f, 0.49f, 0.35f, 1f);
    private static readonly Color TableCoolBlue = new Color(0.23f, 0.43f, 0.65f, 1f);

    // Round25: ボタンとパネルの見た目（角丸ボタン・紙テクスチャ・紺バー）
    private static Sprite _btnCreamSprite;
    private static Sprite _paperSprite;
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

    // ボタンに角丸クリームのスプライトを付ける。文字色は変えない。
    // 小さいボタン（前へ／次へ）は 9-slice の縁がはみ出すので伸ばして付ける。
    private static void ApplyCreamButton(Button button, bool sliced)
    {
        if (button == null || BtnCreamSprite == null)
            return;
        Image img = button.GetComponent<Image>();
        if (img == null)
            return;
        img.sprite = BtnCreamSprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.color = Color.white;
    }

    // ゲームの流れ＋客のタイプ（タイトル画面、4ページ）
    private static readonly string[] FlowPages =
    {
        "1. タオルの山からおしぼりを取る\n左下のタオルの山をドラッグする。",
        "2. 温度を整える\n保温庫で温める。保冷庫で冷やす。\n100℃で焦げる。0℃でカチコチになる。\n焦げ・カチコチのおしぼりはゴミ箱へ捨てる。\n4000点で保冷庫が、7000点で保温庫が増える。",
        "3. 客に渡す\n吹き出しの温度に合わせる。\n温度が近いほど評価が高い。\n客の頭の横の我慢ゲージが0になると客は帰る。",
        "客のタイプ\n頭の上のマークでタイプがわかる。\n！はせっかち。ゲージの減りが速い。点が高い。\nマークなしはふつう。\n♪はのんびり。ゲージの減りが遅い。点が低い。\n★はボーナスキャラ。まれに来る。点が3倍。\n法被の色もマークと同じ色。"
    };

    // 各モードの説明（セレクト画面、4ページ）
    private static readonly string[] RulesPages =
    {
        "STANDARD\n制限時間60秒（NORMAL）。難易度で変わる。\nPERFECTで+2秒、ミスで-2秒。\n我慢ゲージが0になると客は帰る。-500点、-5秒。\n時間切れで終了。",
        "TIME ATTACK\n5000点でクリア。\nクリアまでの時間を計る。短いほど良い。\n難易度はHARD固定。",
        "SCORE ATTACK\n制限時間45秒でできるだけ多く稼ぐ。\nPERFECTで+2秒、ミスで-2秒。\n難易度はHARD固定。",
        "ENDLESS\n時間制限なし。\nミス3回で終了。\nミスは温度が合わない提供と、\n我慢切れで客が帰ること。\n時間がたつほど難しくなる。"
    };

    private string[] Pages => kind == PanelKind.Rules ? RulesPages : FlowPages;

    private int _currentPage;

    private void OnEnable()
    {
        ShowPage(0);
    }

    private void Start()
    {
        RestylePanel();

        if (prevButton != null)
            prevButton.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); ShowPage(_currentPage - 1); });
        if (nextButton != null)
            nextButton.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); ShowPage(_currentPage + 1); });
        ShowPage(_currentPage);
    }

    // パネル背景を紙テクスチャ＋紺の枠に、見出しを紺バー＋クリーム文字に、
    // 前へ／次へボタンに角丸クリームを付ける。表（v4）の色は変えない。
    private void RestylePanel()
    {
        if (_restyled)
            return;
        _restyled = true;

        Transform panelTf = transform.Find("Image");
        if (panelTf == null)
            return;
        Image panelImg = panelTf.GetComponent<Image>();
        if (panelImg != null && PaperSprite != null)
        {
            panelImg.sprite = PaperSprite;
            panelImg.type = Image.Type.Tiled;
            panelImg.color = Color.white;
        }

        // 紺の枠（パネルより少し大きくして縁にする。パネルの後ろに置く）
        RectTransform panelRt = panelTf as RectTransform;
        if (panelRt != null)
        {
            GameObject frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(transform, false);
            RectTransform frameRt = frame.GetComponent<RectTransform>();
            frameRt.anchorMin = panelRt.anchorMin;
            frameRt.anchorMax = panelRt.anchorMax;
            frameRt.pivot = panelRt.pivot;
            frameRt.anchoredPosition = panelRt.anchoredPosition;
            frameRt.sizeDelta = panelRt.sizeDelta + new Vector2(16f, 16f);
            Image frameImg = frame.GetComponent<Image>();
            if (_tableWhiteSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                _tableWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            }
            frameImg.sprite = _tableWhiteSprite;
            frameImg.color = TableNavy;
            frame.transform.SetSiblingIndex(panelTf.GetSiblingIndex());
        }

        // 見出しの後ろに紺バーを置き、見出し文字をクリームにする
        if (headingText != null)
        {
            GameObject bar = new GameObject("HeadingBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(panelTf, false);
            RectTransform barRt = bar.GetComponent<RectTransform>();
            RectTransform headRt = headingText.transform as RectTransform;
            barRt.anchorMin = headRt.anchorMin;
            barRt.anchorMax = headRt.anchorMax;
            barRt.pivot = headRt.pivot;
            barRt.anchoredPosition = headRt.anchoredPosition;
            barRt.sizeDelta = new Vector2(panelRt != null ? panelRt.sizeDelta.x : headRt.sizeDelta.x, 96f);
            Image barImg = bar.GetComponent<Image>();
            barImg.sprite = _tableWhiteSprite;
            barImg.color = TableNavy;
            bar.transform.SetSiblingIndex(headingText.transform.GetSiblingIndex());
            headingText.color = TableCream;
        }

        ApplyCreamButton(prevButton, false);
        ApplyCreamButton(nextButton, false);
    }

    public void ShowPage(int pageIndex)
    {
        _currentPage = Mathf.Clamp(pageIndex, 0, Pages.Length - 1);

        // ページの1行目を見出し、残りを本文に分ける。
        // 見出しは中央寄せ、本文は中央に置いたブロックの中で左揃えにする。
        // headingText が未設定の場合は従来通り全文を bodyText に入れる。
        string page = Pages[_currentPage];
        if (headingText != null)
        {
            int split = page.IndexOf('\n');
            if (split >= 0)
            {
                headingText.text = page.Substring(0, split);
                if (bodyText != null)
                    bodyText.text = page.Substring(split + 1);
            }
            else
            {
                headingText.text = page;
                if (bodyText != null)
                    bodyText.text = string.Empty;
            }
        }
        else if (bodyText != null)
        {
            bodyText.text = page;
        }

        if (pageLabel != null)
            pageLabel.text = $"{_currentPage + 1} / {Pages.Length}";

        if (prevButton != null)
            prevButton.interactable = _currentPage > 0;
        if (nextButton != null)
            nextButton.interactable = _currentPage < Pages.Length - 1;

        UpdateTable();
    }

    // 各ページの表の定義。見出し、行、導入文、注釈、列の位置と幅、行の高さ、太字にする列、列ごとの配置、セルの色。
    private class TableDef
    {
        public string[] headers;
        public string[,] rows;
        public string intro;
        public string notes;
        public float[] colX;
        public float[] colW;
        public int rowH = 70;
        public int labelCol = 0;
        public TextAnchor[] aligns;
        public Color[,] cellColors;
    }

    // 今のページの表の定義を返す。表のないページはないが、念のため null もありうる。
    private TableDef GetTableDef()
    {
        if (kind == PanelKind.Flow)
        {
            switch (_currentPage)
            {
                case 0:
                    return new TableDef
                    {
                        headers = new string[] { "場所", "操作" },
                        rows = new string[,] { { "左下のタオルの山", "ドラッグする" } },
                        colX = new float[] { 260f, 780f },
                        colW = new float[] { 520f, 880f }
                    };
                case 1:
                    return new TableDef
                    {
                        headers = new string[] { "温度", "結果" },
                        rows = new string[,] { { "100℃", "焦げる" }, { "0℃", "カチコチになる" }, { "焦げ・カチコチ", "ゴミ箱へ捨てる" } },
                        intro = "保温庫で温める。保冷庫で冷やす。",
                        notes = "4000点で保冷庫が、7000点で保温庫が増える。",
                        colX = new float[] { 260f, 720f },
                        colW = new float[] { 460f, 940f },
                        cellColors = new Color[,] { { TableWarmRed, Color.clear }, { TableCoolBlue, Color.clear }, { Color.clear, Color.clear } }
                    };
                case 2:
                    return new TableDef
                    {
                        headers = new string[] { "見るもの", "どうする" },
                        rows = new string[,] { { "吹き出しの温度", "合わせる" }, { "温度の近さ", "近いほど評価が高い" }, { "我慢ゲージ", "0になると客は帰る" } },
                        notes = "我慢ゲージは客の頭の横。",
                        colX = new float[] { 260f, 760f },
                        colW = new float[] { 500f, 900f }
                    };
                case 3:
                    return TypeTableDef();
                default:
                    return null;
            }
        }
        else
        {
            switch (_currentPage)
            {
                case 0:
                    return new TableDef
                    {
                        headers = new string[] { "条件", "結果" },
                        rows = new string[,] { { "PERFECT", "+2秒" }, { "ミス", "-2秒" }, { "客が帰る", "-500点、-5秒" }, { "時間切れ", "終了" } },
                        intro = "制限時間60秒（NORMAL）。難易度で変わる。",
                        colX = new float[] { 260f, 660f },
                        colW = new float[] { 400f, 1000f },
                        cellColors = new Color[,] { { Color.clear, TableLeafGreen }, { Color.clear, TableWarmRed }, { Color.clear, TableWarmRed }, { Color.clear, Color.clear } }
                    };
                case 1:
                    return new TableDef
                    {
                        headers = new string[] { "ルール", "内容" },
                        rows = new string[,] { { "目標", "5000点でクリア" }, { "記録", "クリアまでの時間（短いほど良い）" }, { "難易度", "HARD固定" } },
                        colX = new float[] { 260f, 560f },
                        colW = new float[] { 300f, 1100f }
                    };
                case 2:
                    return new TableDef
                    {
                        headers = new string[] { "条件", "結果" },
                        rows = new string[,] { { "PERFECT", "+2秒" }, { "ミス", "-2秒" } },
                        intro = "制限時間45秒でできるだけ多く稼ぐ。",
                        notes = "難易度はHARD固定。",
                        colX = new float[] { 260f, 660f },
                        colW = new float[] { 400f, 1000f },
                        cellColors = new Color[,] { { Color.clear, TableLeafGreen }, { Color.clear, TableWarmRed } }
                    };
                case 3:
                    return new TableDef
                    {
                        headers = new string[] { "ルール", "内容" },
                        rows = new string[,] { { "時間制限", "なし" }, { "終了条件", "ミス3回" }, { "難しさ", "時間がたつほど難しくなる" } },
                        notes = "ミスは温度が合わない提供と、\n我慢切れで客が帰ること。",
                        colX = new float[] { 260f, 660f },
                        colW = new float[] { 400f, 1000f }
                    };
                default:
                    return null;
            }
        }
    }

    // 客のタイプの表の定義。5列：マーク / タイプ / 我慢ゲージ / 点 / 備考。
    private TableDef TypeTableDef()
    {
        return new TableDef
        {
            headers = new string[] { "マーク", "タイプ", "我慢ゲージ", "点", "備考" },
            rows = new string[,] {
                { "！", "せっかち", "速い", "高い", "—" },
                { "なし", "ふつう", "—", "—", "—" },
                { "♪", "のんびり", "遅い", "低い", "—" },
                { "★", "ボーナス", "速い", "3倍", "まれに来る" },
            },
            intro = "頭の上のマークでタイプがわかる。",
            notes = "法被の色もマークと同じ色。",
            colX = new float[] { 260f, 450f, 760f, 1110f, 1340f },
            colW = new float[] { 160f, 280f, 320f, 200f, 320f },
            labelCol = 1,
            aligns = new TextAnchor[] { TextAnchor.MiddleCenter, TextAnchor.MiddleLeft, TextAnchor.MiddleCenter, TextAnchor.MiddleCenter, TextAnchor.MiddleLeft },
            cellColors = new Color[,] {
                { TypeMarkRed, Color.clear, Color.clear, Color.clear, Color.clear },
                { Color.clear, Color.clear, Color.clear, Color.clear, Color.clear },
                { TypeMarkGreen, Color.clear, Color.clear, Color.clear, Color.clear },
                { TypeMarkGold, Color.clear, Color.clear, Color.clear, Color.clear },
            }
        };
    }

    // 今のページの表を出す。表を作れなかった時は本文を出したままにする（文バージョンが予備になる）。
    private void UpdateTable()
    {
        TableDef def = GetTableDef();
        if (def == null || !BuildTable(def))
        {
            if (_tableRoot != null)
                _tableRoot.SetActive(false);
            if (bodyText != null)
                bodyText.gameObject.SetActive(true);
            return;
        }
        if (bodyText != null)
            bodyText.gameObject.SetActive(false);
        _tableRoot.SetActive(true);
    }

    // 表を作る。紺のヘッダー帯、白・クリームのゼブラ行、太字の紺の見出し列、縦の線、意味のある色。
    // レイアウトはタイトル画面の遊び方パネル（1920×1080）に合わせる。作れなかったら false を返す。
    private bool BuildTable(TableDef def)
    {
        if (bodyText == null || bodyText.font == null || def == null)
            return false;

        if (_tableRoot != null)
        {
            _tableRoot.SetActive(false);
            Destroy(_tableRoot);
            _tableRoot = null;
        }

        GameObject root = new GameObject("Table", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.anchoredPosition = Vector2.zero;
        rootRt.sizeDelta = Vector2.zero;

        Font font = bodyText.font;
        int fontSize = bodyText.fontSize;
        Color ink = bodyText.color;
        Color lineLight = new Color(0.6f, 0.6f, 0.6f, 1f);
        Transform parent = root.transform;
        int nRows = def.rows.GetLength(0);
        int nCols = def.headers.Length;
        float tableLeft = def.colX[0];
        float tableRight = def.colX[nCols - 1] + def.colW[nCols - 1];
        float tableW = tableRight - tableLeft;

        float y = 455f;
        if (def.intro != null)
        {
            MakeTableCell(parent, "Intro", def.intro, tableLeft, y, tableW, 60f, font, fontSize, ink, TextAnchor.MiddleLeft, FontStyle.Normal);
            y += 70f;
        }
        float yHeader = y;
        MakeTableRect(parent, "HeaderBg", tableLeft, yHeader, tableW, 70f, TableNavy);
        for (int c = 0; c < nCols; c++)
            MakeTableCell(parent, "Header" + c, def.headers[c], def.colX[c], yHeader, def.colW[c], 70f, font, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        float yRow = yHeader + 70f;
        for (int r = 0; r < nRows; r++)
        {
            Color bg = (r % 2 == 0) ? Color.white : TableCream;
            MakeTableRect(parent, "RowBg" + r, tableLeft, yRow + r * def.rowH, tableW, def.rowH, bg);
            for (int c = 0; c < nCols; c++)
            {
                Color col = ink;
                FontStyle st = FontStyle.Normal;
                if (c == def.labelCol)
                {
                    col = TableNavy;
                    st = FontStyle.Bold;
                }
                if (def.cellColors != null && def.cellColors[r, c] != Color.clear)
                    col = def.cellColors[r, c];
                TextAnchor align = (def.aligns != null) ? def.aligns[c] : TextAnchor.MiddleLeft;
                float cellX = def.colX[c];
                float cellW = def.colW[c];
                if (align == TextAnchor.MiddleLeft)
                {
                    cellX += 24f;
                    cellW -= 24f;
                }
                MakeTableCell(parent, "Cell" + r + "_" + c, def.rows[r, c], cellX, yRow + r * def.rowH, cellW, def.rowH, font, fontSize, col, align, st);
            }
        }
        float yBottom = yRow + nRows * def.rowH;
        for (int c = 0; c <= nCols; c++)
        {
            float xLine = (c == nCols) ? tableRight - 2f : def.colX[c];
            MakeTableRect(parent, "VLine" + c, xLine, yRow, 2f, yBottom - yRow, lineLight);
        }
        MakeTableRect(parent, "LineBottom", tableLeft, yBottom, tableW, 3f, TableNavy);

        if (def.notes != null)
        {
            int noteLines = def.notes.Split('\n').Length;
            MakeTableCell(parent, "Notes", def.notes, tableLeft, yBottom + 15f, tableW, noteLines * 72f, font, fontSize, ink, TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        _tableRoot = root;
        return true;
    }

    private Text MakeTableCell(Transform parent, string name, string text, float x, float yTop, float w, float h, Font font, int fontSize, Color color, TextAnchor align, FontStyle style)
    {
        GameObject go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        // 太さで書体を使い分ける。bodyText のフォントは太字（見出し・本文が太字のため）なので、
        // 通常セルには regularFont が要る。未設定の時は渡された font にフォールバックする。
        if (style == FontStyle.Bold)
            t.font = boldFont != null ? boldFont : font;
        else
            t.font = regularFont != null ? regularFont : font;
        t.fontSize = fontSize;
        t.color = color;
        t.text = text;
        t.alignment = align;
        t.fontStyle = style;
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

    private void MakeTableRect(Transform parent, string name, float x, float yTop, float w, float h, Color color)
    {
        if (_tableWhiteSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _tableWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        }
        GameObject go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = _tableWhiteSprite;
        img.color = color;
        img.raycastTarget = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -yTop);
        rt.sizeDelta = new Vector2(w, h);
    }
}
