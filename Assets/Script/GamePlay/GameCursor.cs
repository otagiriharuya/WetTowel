using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// ゲーム内のマウスカーソル。OSのカーソルを隠し、感度をかけた自前のカーソルを表示する。
// 感度はドラッグ感度と同じ値（Setting_DragSensitivity）。おしぼりはこのカーソルに1:1で追従する
// （カーソルとおしぼりがずれない。感度を変えるとカーソル自体の速さが変わる）。
// アプリ全体（タイトル・セレクト・ゲーム）で使い続ける。設定画面で感度を変えたら
// その場でカーソルの速さが変わるので、設定した感触をすぐ確かめられる。
// OSカーソルは毎フレーム仮想カーソルの位置へワープさせる。こうしないと
// EventSystem（ボタン・スライダー）がOSカーソル位置でクリック判定してしまい、
// 感度が 1.0 でない時に押した場所と違うボタンが反応してしまう。
// ドラッグの開始・継続・終了もここが担う（EventSystem のポインタ位置はOSカーソルのため、
// 感度が 1.0 でない時は掴み判定がずれるので、カーソル位置で直接判定する）。
public class GameCursor : MonoBehaviour
{
    public const string SensitivityKey = "Setting_DragSensitivity";

    // ドラッグの追従速度（設定で変更）。1 = OSポインタと同じ速さ。
    public static float Sensitivity = 1f;

    public static GameCursor Instance { get; private set; }
    public static bool IsActive => Instance != null;

    private Image _image;
    private RectTransform _imageRt;
    private Canvas _canvas;          // 矢印の大きさを画面サイズに合わせるための Canvas
    private Vector2 _screenPos;      // 自前カーソルの画面位置（左下原点、ピクセル）
    private DraggableItem _dragging;
    private WetTowelStockSpawner _spawner;

    public static Vector2 ScreenPosition => Instance != null
        ? Instance._screenPos
        : MousePosition();

    // マウス位置・左ボタンは新 Input System で読む（旧 Input クラスは無効化されている）。
    private static Vector2 MousePosition()
    {
        Mouse mouse = Mouse.current;
        return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
    }

    private static bool LeftPressedThisFrame()
    {
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    private static bool LeftHeld()
    {
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
    }

    private static bool LeftReleasedThisFrame()
    {
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasReleasedThisFrame;
    }

    // カーソルのワールド位置（おしぼりが追従する先）。
    public static Vector3 WorldPosition
    {
        get
        {
            Camera cam = Camera.main;
            if (cam == null || Instance == null)
                return Vector3.zero;
            Vector3 wp = cam.ScreenToWorldPoint(new Vector3(
                Instance._screenPos.x, Instance._screenPos.y,
                Mathf.Abs(cam.transform.position.z)));
            wp.z = 0f;
            return wp;
        }
    }

    public static void LoadSensitivity()
    {
        Sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
    }

    // テスト用：ポインタの移動量を直接与える（Update と同じ処理）。
    public void ApplyDelta(Vector2 delta)
    {
        // 急なジャンプ（フォーカス復帰など）は無視する
        if (delta.magnitude > 500f)
            return;
        _screenPos += delta * Sensitivity;
        _screenPos.x = Mathf.Clamp(_screenPos.x, 0f, Screen.width);
        _screenPos.y = Mathf.Clamp(_screenPos.y, 0f, Screen.height);
        UpdateImagePosition();
    }

    // テスト用：カーソル位置を直接置く。
    public void SetPosition(Vector2 screenPos)
    {
        _screenPos = new Vector2(
            Mathf.Clamp(screenPos.x, 0f, Screen.width),
            Mathf.Clamp(screenPos.y, 0f, Screen.height));
        UpdateImagePosition();
    }

    // テスト用：マウスボタンを押した時と同じ処理。
    public void TestPress()
    {
        TryBeginDrag();
    }

    // テスト用：マウスボタンを離した時と同じ処理。
    public void TestRelease()
    {
        EndDrag();
    }

    // テスト用：ポインタを動かしてドラッグを継続する（Update と同じ処理）。
    public void TestMove(Vector2 delta)
    {
        ApplyDelta(delta);
        if (_dragging != null)
            _dragging.DragTo(WorldPosition);
    }

    // ゲームシーンの開始時に GameManager から呼ぶ。
    public static void EnsureCreated()
    {
        if (Instance != null)
            return;
        LoadSensitivity();
        GameObject go = new GameObject("GameCursor", typeof(GameCursor));
        UnityEngine.Object.DontDestroyOnLoad(go);
        Instance = go.GetComponent<GameCursor>();
        Instance.BuildUI();
        Cursor.visible = false;
        Instance._screenPos = MousePosition();
        Instance.UpdateImagePosition();
    }

    // タイトル画面の開始時に TitleManager から呼ぶ。
    public static void DestroyCursor()
    {
        if (Instance != null)
        {
            UnityEngine.Object.Destroy(Instance.gameObject);
            Instance = null;
        }
        Cursor.visible = true;
    }

    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        _canvas = canvas;
        // 矢印の大きさを画面サイズに合わせる（ゲームのUIと同じ 1920×1080 基準）。
        // これがないと画面が小さい時に矢印だけ大きく見え、大きい時に小さく見える。
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Sprite arrow = Resources.Load<Sprite>("cursor_arrow");
        GameObject imgGo = new GameObject("CursorImage", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(canvas.transform, false);
        _image = imgGo.GetComponent<Image>();
        _image.sprite = arrow;
        _image.raycastTarget = false;
        _imageRt = imgGo.GetComponent<RectTransform>();
        _imageRt.anchorMin = new Vector2(0.5f, 0.5f);
        _imageRt.anchorMax = new Vector2(0.5f, 0.5f);
        _imageRt.pivot = new Vector2(0f, 1f); // 矢印の先端（画像左上）がカーソル位置になる
        _imageRt.sizeDelta = new Vector2(44f, 44f);
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            // 移動量は Input System の delta（物理的な移動）で読む。
            // 位置の差分で計算すると、下のワープ分まで移動量に入ってしまうため。
            Vector2 delta = mouse.delta.ReadValue();
            ApplyDelta(delta);
            // OSカーソルを仮想カーソルの位置へワープさせる。
            // これでボタン・スライダーなどのクリック判定が仮想カーソルの位置と一致する。
            mouse.WarpCursorPosition(_screenPos);
        }

        // ドラッグの開始・継続・終了（OSポインタのボタン状態で判定する）
        if (LeftPressedThisFrame())
            TryBeginDrag();
        else if (LeftHeld() && _dragging != null)
            _dragging.DragTo(WorldPosition);
        else if (LeftReleasedThisFrame() && _dragging != null)
            EndDrag();
    }

    private void TryBeginDrag()
    {
        // ゲームシーン以外（タイトル・セレクトなど）では掴まない
        if (GameManager.Instance == null)
            return;
        if (GameManager.Instance.CurrentState != GameState.Playing)
            return;
        Vector3 wp = WorldPosition;
        Collider2D[] hits = Physics2D.OverlapPointAll(new Vector2(wp.x, wp.y));
        DraggableItem towel = null;
        WetTowelStockSpawner spawner = null;
        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;
            DraggableItem d = hit.GetComponent<DraggableItem>();
            if (d != null)
            {
                towel = d;
                break;
            }
            WetTowelStockSpawner s = hit.GetComponent<WetTowelStockSpawner>();
            if (s != null)
                spawner = s;
        }
        if (towel != null)
        {
            _dragging = towel;
            _spawner = null;
            _dragging.BeginDragAt(wp);
        }
        else if (spawner != null)
        {
            DraggableItem spawned = spawner.BeginDragAt(wp);
            if (spawned != null)
            {
                _dragging = spawned;
                _spawner = spawner;
            }
        }
    }

    private void EndDrag()
    {
        if (_dragging != null)
        {
            _dragging.EndDragAt();
            _dragging = null;
        }
        if (_spawner != null)
        {
            _spawner.NotifyDragEnded();
            _spawner = null;
        }
    }

    private void UpdateImagePosition()
    {
        if (_imageRt == null)
            return;
        // CanvasScaler があるため、位置は scaleFactor で割った座標系で置く。
        float s = _canvas != null ? _canvas.scaleFactor : 1f;
        if (s <= 0f)
            s = 1f;
        _imageRt.anchoredPosition = new Vector2(
            (_screenPos.x - Screen.width * 0.5f) / s,
            (_screenPos.y - Screen.height * 0.5f) / s);
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
    }
}
