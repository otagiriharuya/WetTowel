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
    private static Sprite _btnNavySprite;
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

    // Round26: 青海波の帯（ポーズ・設定パネルと同じ）
    private static Sprite _waveSprite;

    private static Sprite WaveSprite
    {
        get
        {
            if (_waveSprite == null)
                _waveSprite = Resources.Load<Sprite>("wave_band");
            return _waveSprite;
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

    // 説明の数字は GameBalance から読む。値を変えれば説明も変わる。
    private static GameBalance Balance => GameBalance.Instance;

    // 整数なら小数点なしで出す（60、+2、-2 など）
    private static string Num(float v)
    {
        return v == Mathf.Floor(v) ? ((int)v).ToString() : v.ToString("0.#");
    }

    // ゲームの流れ＋客のタイプ（タイトル画面、4ページ）
    private static string[] FlowPages => new[]
    {
        "1. タオルの山からおしぼりを取る\n左下のタオルの山をドラッグする。",
        $"2. 温度を整える\n保温庫で温める。保冷庫で冷やす。\n{Num(Balance.burntTemperature)}℃で焦げる。{Num(Balance.frozenTemperature)}℃でカチコチになる。\n焦げ・カチコチのおしぼりはゴミ箱へ捨てる。\n{Balance.coolerUnlockScore}点で保冷庫が、{Balance.warmerUnlockScore}点で保温庫が増える。",
        "3. 客に渡す\n吹き出しの温度に合わせる。\n温度が近いほど評価が高い。\n客の頭の横の我慢ゲージが0になると客は帰る。",
        "客のタイプ\n頭の上のマークでタイプがわかる。\n！はせっかち。ゲージの減りが速い。点が高い。\nマークなしはふつう。\n♪はのんびり。ゲージの減りが遅い。点が低い。\n★はボーナスキャラ。まれに来る。点が3倍。\n法被の色もマークと同じ色。"
    };

    // 各モードの説明（セレクト画面、4ページ）
    private static string[] RulesPages => new[]
    {
        $"STANDARD\n制限時間{Num(Balance.initialTime)}秒（NORMAL）。難易度で変わる。\nPERFECTで+{Num(Balance.perfectTimeBonus)}秒、ミスで{Num(Balance.missTimePenalty)}秒。\n我慢ゲージが0になると客は帰る。-{Balance.angerScorePenalty}点、-{Num(Balance.angerTimePenalty)}秒。\n時間切れで終了。",
        $"TIME ATTACK\n{Balance.targetScoreForTimeAttack}点でクリア。\nクリアまでの時間を計る。短いほど良い。\n難易度はHARD固定。",
        $"SCORE ATTACK\n制限時間{Num(Balance.initialTime + Balance.hardStartTimeBonus)}秒でできるだけ多く稼ぐ。\nPERFECTで+{Num(Balance.perfectTimeBonus)}秒、ミスで{Num(Balance.missTimePenalty)}秒。\n難易度はHARD固定。",
        $"ENDLESS\n時間制限なし。\nミス{Balance.endlessMissLimit}回で終了。\nミスは温度が合わない提供と、\n我慢切れで客が帰ること。\n時間がたつほど難しくなる。"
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

        // Round26: 見出しバーをパネル最上部へ（ポーズ・設定パネルと同じ形）。
        // パネルは 1500x1000 中央配置。見出しバーは上端から 110px、中心 y=+445。
        if (headingText != null)
        {
            GameObject bar = new GameObject("HeadingBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(panelTf, false);
            RectTransform barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f);
            barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0f, 445f);
            barRt.sizeDelta = new Vector2(panelRt != null ? panelRt.sizeDelta.x : 1500f, 110f);
            Image barImg = bar.GetComponent<Image>();
            barImg.sprite = _tableWhiteSprite;
            barImg.color = TableNavy;
            barImg.raycastTarget = false;
            bar.transform.SetSiblingIndex(headingText.transform.GetSiblingIndex());

            RectTransform headRt = headingText.transform as RectTransform;
            headRt.anchorMin = new Vector2(0.5f, 0.5f);
            headRt.anchorMax = new Vector2(0.5f, 0.5f);
            headRt.pivot = new Vector2(0.5f, 0.5f);
            headRt.anchoredPosition = new Vector2(0f, 445f);
            headRt.sizeDelta = new Vector2(1300f, 110f);
            headingText.color = TableCream;
        }

        // 青海波の帯を下の枠の内側へ（枠から飛び出さない位置）
        if (WaveSprite != null)
        {
            GameObject wave = new GameObject("WaveBand", typeof(RectTransform), typeof(Image));
            wave.transform.SetParent(panelTf, false);
            RectTransform waveRt = wave.GetComponent<RectTransform>();
            waveRt.anchorMin = new Vector2(0.5f, 0.5f);
            waveRt.anchorMax = new Vector2(0.5f, 0.5f);
            waveRt.pivot = new Vector2(0.5f, 0.5f);
            waveRt.anchoredPosition = new Vector2(0f, -452f);
            waveRt.sizeDelta = new Vector2(1460f, 56f);
            Image waveImg = wave.GetComponent<Image>();
            waveImg.sprite = WaveSprite;
            waveImg.type = Image.Type.Simple;
            waveImg.raycastTarget = false;
            wave.transform.SetSiblingIndex(0);
        }

        // 前へ／次へを大きくし、青海波の帯の上に置く
        if (prevButton != null)
        {
            RectTransform rt = prevButton.transform as RectTransform;
            rt.anchoredPosition = new Vector2(135f, 124f);
            rt.sizeDelta = new Vector2(190f, 64f);
        }
        if (nextButton != null)
        {
            RectTransform rt = nextButton.transform as RectTransform;
            rt.anchoredPosition = new Vector2(-135f, 124f);
            rt.sizeDelta = new Vector2(190f, 64f);
        }
        if (pageLabel != null)
        {
            RectTransform rt = pageLabel.transform as RectTransform;
            rt.anchoredPosition = new Vector2(0f, 124f);
            rt.sizeDelta = new Vector2(160f, 48f);
        }
        ApplyCreamButton(prevButton, true);
        ApplyCreamButton(nextButton, true);

        // ×ボタンをクリーム角丸＋紺の×にして、見出しバーの右端へ
        Transform exitTf = transform.Find("ExitButton");
        if (exitTf != null)
        {
            RectTransform exitRt = exitTf as RectTransform;
            exitRt.anchorMin = new Vector2(0.5f, 0.5f);
            exitRt.anchorMax = new Vector2(0.5f, 0.5f);
            exitRt.pivot = new Vector2(0.5f, 0.5f);
            exitRt.anchoredPosition = new Vector2(690f, 445f);
            exitRt.sizeDelta = new Vector2(80f, 80f);
            ApplyCreamButton(exitTf.GetComponent<Button>(), true);
            Text exitText = exitTf.GetComponentInChildren<Text>(true);
            if (exitText != null)
            {
                exitText.color = TableNavy;
                // 80x80 に縮めたので、元の文字サイズ 70 のままだと行の高さで切れる
                exitText.fontSize = 56;
                exitText.verticalOverflow = VerticalWrapMode.Overflow;
                exitText.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            exitTf.SetAsLastSibling();
        }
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
        public int rowH = 80;
        public int labelCol = 0;
        public TextAnchor[] aligns;
        public Color[,] cellColors;
        public string[] illustrations; // Round26: 表の上に出す絵（Resources のスプライト名、1〜2枚）
        public bool illustrationFrame; // 絵をゲーム中のスロットの枠（紺の角丸＋クリーム）付きで出す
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
                        colW = new float[] { 520f, 880f },
                        illustrations = new string[] { "howto_stock" },
                        illustrationFrame = true
                    };
                case 1:
                    return new TableDef
                    {
                        headers = new string[] { "温度", "結果" },
                        rows = new string[,] { { Num(Balance.burntTemperature) + "℃", "焦げる" }, { Num(Balance.frozenTemperature) + "℃", "カチコチになる" }, { "焦げ・カチコチ", "ゴミ箱へ捨てる" } },
                        intro = "保温庫で温める。保冷庫で冷やす。",
                        notes = $"{Balance.coolerUnlockScore}点で保冷庫が、{Balance.warmerUnlockScore}点で保温庫が増える。",
                        illustrations = new string[] { "howto_warmer", "howto_cooler" },
                        illustrationFrame = true,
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
                        illustrations = new string[] { "howto_customer" },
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
                        rows = new string[,] { { "PERFECT", "+" + Num(Balance.perfectTimeBonus) + "秒" }, { "ミス", Num(Balance.missTimePenalty) + "秒" }, { "客が帰る", $"-{Balance.angerScorePenalty}点、-{Num(Balance.angerTimePenalty)}秒" }, { "時間切れ", "終了" } },
                        intro = $"制限時間{Num(Balance.initialTime)}秒（NORMAL）。難易度で変わる。",
                        colX = new float[] { 260f, 660f },
                        colW = new float[] { 400f, 1000f },
                        cellColors = new Color[,] { { Color.clear, TableLeafGreen }, { Color.clear, TableWarmRed }, { Color.clear, TableWarmRed }, { Color.clear, Color.clear } }
                    };
                case 1:
                    return new TableDef
                    {
                        headers = new string[] { "ルール", "内容" },
                        rows = new string[,] { { "目標", $"{Balance.targetScoreForTimeAttack}点でクリア" }, { "記録", "クリアまでの時間（短いほど良い）" }, { "難易度", "HARD固定" } },
                        colX = new float[] { 260f, 560f },
                        colW = new float[] { 300f, 1100f }
                    };
                case 2:
                    return new TableDef
                    {
                        headers = new string[] { "条件", "結果" },
                        rows = new string[,] { { "PERFECT", "+" + Num(Balance.perfectTimeBonus) + "秒" }, { "ミス", Num(Balance.missTimePenalty) + "秒" } },
                        intro = $"制限時間{Num(Balance.initialTime + Balance.hardStartTimeBonus)}秒でできるだけ多く稼ぐ。",
                        notes = "難易度はHARD固定。",
                        colX = new float[] { 260f, 660f },
                        colW = new float[] { 400f, 1000f },
                        cellColors = new Color[,] { { Color.clear, TableLeafGreen }, { Color.clear, TableWarmRed } }
                    };
                case 3:
                    return new TableDef
                    {
                        headers = new string[] { "ルール", "内容" },
                        rows = new string[,] { { "時間制限", "なし" }, { "終了条件", $"ミス{Balance.endlessMissLimit}回" }, { "難しさ", "時間がたつほど難しくなる" } },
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
            colX = new float[] { 260f, 460f, 730f, 1010f, 1330f },
            colW = new float[] { 200f, 270f, 280f, 200f, 340f },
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
        Color lineLight = Color.black; // 表の線は黒（背景と同化させない）
        Transform parent = root.transform;
        int nRows = def.rows.GetLength(0);
        int nCols = def.headers.Length;
        float tableLeft = def.colX[0];
        float tableRight = def.colX[nCols - 1] + def.colW[nCols - 1];
        float tableW = tableRight - tableLeft;

        // Round26: 内容（絵・導入文・表・注釈）全体を、見出しバー（下端 y=150）と
        // 前へ／次へ（上端 y=884）の間の中央に置く。座標は画面 1920x1080 の上端から。
        // 枠付き（スロット）の絵は外枠 260 角、枠なし（客）は高さ 240
        float illustH = def.illustrationFrame ? 236f : 240f;
        float illustGap = def.illustrationFrame ? 20f : 28f;
        float contentH = 70f + nRows * def.rowH;
        if (def.illustrations != null && def.illustrations.Length > 0)
            contentH += illustH + illustGap;
        if (def.intro != null)
            contentH += 70f;
        if (def.notes != null)
            contentH += 15f + def.notes.Split('\n').Length * 72f;
        float y = 150f + Mathf.Max(0f, (734f - contentH) / 2f);

        if (def.illustrations != null && def.illustrations.Length > 0)
        {
            Sprite[] sprites = new Sprite[def.illustrations.Length];
            float[] cellW = new float[sprites.Length];
            float totalW = 0f;
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = Resources.Load<Sprite>(def.illustrations[i]);
                cellW[i] = def.illustrationFrame
                    ? illustH
                    : (sprites[i] != null ? illustH * sprites[i].rect.width / sprites[i].rect.height : 0f);
                totalW += cellW[i];
            }
            if (sprites.Length > 1)
                totalW += 40f * (sprites.Length - 1);
            float x = 960f - totalW / 2f;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null)
                {
                    x += cellW[i] + 40f;
                    continue;
                }
                if (def.illustrationFrame)
                {
                    // ゲーム中のスロットと同じ形: 紺の角丸枠＋クリームの内側＋アイコン
                    MakeTableRect(parent, "SlotFrame" + i, x, y, illustH, illustH, Color.white);
                    Image frameImg = parent.Find("SlotFrame" + i).GetComponent<Image>();
                    if (BtnNavySprite != null)
                    {
                        frameImg.sprite = BtnNavySprite;
                        frameImg.type = Image.Type.Sliced;
                    }
                    else
                    {
                        frameImg.color = TableNavy;
                    }
                    float inner = illustH * 0.7f;
                    float innerOff = (illustH - inner) / 2f;
                    MakeTableRect(parent, "SlotInner" + i, x + innerOff, y + innerOff, inner, inner, TableCream);
                }
                float iconH = def.illustrationFrame ? 172f : illustH;
                float w = iconH * sprites[i].rect.width / sprites[i].rect.height;
                GameObject go = new GameObject("Illustration" + i, typeof(Image));
                go.transform.SetParent(parent, false);
                Image img = go.GetComponent<Image>();
                img.sprite = sprites[i];
                img.preserveAspect = true;
                img.raycastTarget = false;
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(x + (cellW[i] - w) / 2f, -(y + (illustH - iconH) / 2f));
                rt.sizeDelta = new Vector2(w, iconH);
                x += cellW[i] + 40f;
            }
            y += illustH + illustGap;
        }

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
                    cellX += 36f;
                    cellW -= 36f;
                }
                MakeTableCell(parent, "Cell" + r + "_" + c, def.rows[r, c], cellX, yRow + r * def.rowH, cellW, def.rowH, font, fontSize, col, align, st);
            }
        }
        float yBottom = yRow + nRows * def.rowH;
        // 線は太めにする（画面が小さいと細い線は消えてしまうため）
        for (int c = 0; c <= nCols; c++)
        {
            float xLine = (c == nCols) ? tableRight - 5f : def.colX[c] - 2f;
            if (c == 0)
                xLine = tableLeft;
            MakeTableRect(parent, "VLine" + c, xLine, yRow, 5f, yBottom - yRow, lineLight);
        }
        for (int r = 1; r < nRows; r++)
            MakeTableRect(parent, "HLine" + r, tableLeft, yRow + r * def.rowH - 2f, tableW, 4f, lineLight);
        MakeTableRect(parent, "LineBottom", tableLeft, yBottom, tableW, 6f, Color.black);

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
