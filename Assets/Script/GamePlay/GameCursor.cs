using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class GameCursor : MonoBehaviour
{
    public const string SensitivityKey = "Setting_DragSensitivity";

    public static float Sensitivity = 1f; // ドラッグの追従速度

    public static GameCursor Instance { get; private set; }
    public static bool IsActive => Instance != null;
    public bool IsReleased => _released;

    private Image _image;
    private RectTransform _imageRt;
    private Canvas _canvas; // 矢印の大きさを画面サイズに合わせるための Canvas
    private Vector2 _screenPos; // 自前カーソルの画面位置（左下原点、ピクセル）
    private DraggableItem _dragging;
    private WetTowelStockSpawner _spawner;
    private bool _released; // OS マウスを画面外へ解放中（ワープしない）
    private float _edgePush; // 画面端で外向きに押し続けた量

    public static Vector2 ScreenPosition => Instance != null
        ? Instance._screenPos
        : MousePosition();

    // マウス位置・左ボタン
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

    // カーソルのワールド位置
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

    // ポインタの移動量を直接与える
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

    // カーソル位置を直接置く
    public void SetPosition(Vector2 screenPos)
    {
        _screenPos = new Vector2(
            Mathf.Clamp(screenPos.x, 0f, Screen.width),
            Mathf.Clamp(screenPos.y, 0f, Screen.height));
        UpdateImagePosition();
    }

    // 実マウスの移動量を処理する。画面端で外向きに押し続けると OS マウスを解放し、
    // 画面外（別モニタなど）へ出られるようにする。ゲーム中（Playing）は解放しない。
    public void ProcessDelta(Vector2 delta)
    {
        if (_released)
            return;
        Vector2 before = _screenPos;
        ApplyDelta(delta);
        if (!CanRelease())
        {
            _edgePush = 0f;
            return;
        }
        // クランプで捨てられた外向きの移動量を積み上げる
        Vector2 wanted = before + delta * Sensitivity;
        float overshoot = 0f;
        if (wanted.x < 0f) overshoot += -wanted.x;
        if (wanted.x > Screen.width) overshoot += wanted.x - Screen.width;
        if (wanted.y < 0f) overshoot += -wanted.y;
        if (wanted.y > Screen.height) overshoot += wanted.y - Screen.height;
        if (overshoot > 0f)
        {
            _edgePush += overshoot;
            if (_edgePush > 160f)
                ReleaseOsCursor();
        }
        else
        {
            _edgePush = 0f;
        }
    }

    private bool CanRelease()
    {
        if (_dragging != null)
            return false;
        // プレイ中は画面内に留める（端のスロット操作で誤って解放しない）
        return GameManager.Instance == null
            || GameManager.Instance.CurrentState != GameState.Playing;
    }

    private void ReleaseOsCursor()
    {
        _released = true;
        _edgePush = 0f;
        Cursor.visible = true;
        if (_image != null)
            _image.enabled = false;
    }

    // OS マウスが画面内に戻ってきたら取り戻す
    private void TryRecapture(Vector2 osPos)
    {
        bool inside = osPos.x > 2f && osPos.x < Screen.width - 2f
            && osPos.y > 2f && osPos.y < Screen.height - 2f;
        if (!inside || !Application.isFocused)
            return;
        _released = false;
        _screenPos = osPos;
        Cursor.visible = false;
        if (_image != null)
            _image.enabled = true;
        UpdateImagePosition();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && !_released)
            ReleaseOsCursor();
    }

    // マウスボタンを押した時と同じ処理
    public void TestPress()
    {
        TryBeginDrag();
    }

    // マウスボタンを離した時と同じ処理
    public void TestRelease()
    {
        EndDrag();
    }

    // ポインタを動かしてドラッグを継続する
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
        // 起動直後の Mouse 位置は (0,0) のことがある（最初のイベント前）。
        // そのまま使うと OS カーソルが画面の隅に飛ぶため、中央から始める。
        Instance._screenPos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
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
        // Esc キーでアプリを終了する（全シーン共通。設定パネルが開いていても終了する）
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            QuitApplication();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (_released)
            {
                TryRecapture(mouse.position.ReadValue());
            }
            else
            {
                ProcessDelta(mouse.delta.ReadValue());
                if (!_released)
                    mouse.WarpCursorPosition(_screenPos);
            }
        }

        // ドラッグの開始・継続・終了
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

    // ドラッグ中のタオルを、提供せずに元の場所へ戻す（ポーズ時に呼ぶ）
    public void CancelDrag()
    {
        if (_dragging != null)
        {
            _dragging.CancelDrag();
            _dragging = null;
        }
        if (_spawner != null)
        {
            _spawner.NotifyDragEnded();
            _spawner = null;
        }
    }

    // アプリ終了（エディタでは再生停止、ビルドではアプリ終了）
    private static void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void UpdateImagePosition()
    {
        if (_imageRt == null)
            return;
        // CanvasScaler があるため、位置は scaleFactor で割った座標系で置く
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
