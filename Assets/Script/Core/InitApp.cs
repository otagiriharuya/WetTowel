using UnityEngine;
using UnityEngine.SceneManagement;

public class InitApp : MonoBehaviour
{
    [SerializeField] private int targetFrameRate = 60; // フレームレート設定

    // Windows(横画面)設定
    [SerializeField] private int windowsWidth = 1920;
    [SerializeField] private int windowsHeight = 1080;
    [SerializeField] private bool isWinFullScreen = false;
    [SerializeField] private string windowsFirstScene = "Title_Windows"; // 移行先のタイトルシーン

    // Mobile(縦画面)設定
    [SerializeField] private int androidWidth = 1080;
    [SerializeField] private int androidHeight = 1920;
    [SerializeField] private string androidFirstScene = "Title_Mobile"; // 移行先のタイトルシーン

    [SerializeField] private bool showDebugLog = true; // デバッグログの表示切り替え

    private void Awake()
    {
        Application.targetFrameRate = targetFrameRate;
        // 仮想マウスを起動時に作る（タイトル・セレクト・ゲームを通してずっと使う）。
        // 感度もここで読み込む（未保存時は 1）。画面設定はなし。
        GameCursor.EnsureCreated();
        ApplyPlatformSettings(); // 解像度・画面向きの設定
    }

    private void Start()
    {
        LoadFirstScene(); // 最初のシーンへ遷移
    }

    // プラットフォームに応じた解像度・画面向きを設定
    private void ApplyPlatformSettings()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        FitResolutionToDisplay();
        if (showDebugLog)
            Debug.Log($"<color=cyan>【初期化】</color> Windows向け解像度を適用");

#elif UNITY_ANDROID || UNITY_IOS
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.SetResolution(androidWidth, androidHeight, true);
        if (showDebugLog)
            Debug.Log($"<color=cyan>【初期化】</color> モバイル向け解像度を適用 ({androidWidth}x{androidHeight})");
#else
        FitResolutionToDisplay();
#endif
    }

    // プレイヤーの画面サイズに合わせる。比率は設計解像度（1920x1080 = 16:9）を保つ。
    // 画面が 16:9 でない時は、その中に収まる最大の 16:9 にする。
    private void FitResolutionToDisplay()
    {
        int displayW = Display.main.systemWidth;
        int displayH = Display.main.systemHeight;
        if (displayW <= 0 || displayH <= 0)
        {
            displayW = windowsWidth;
            displayH = windowsHeight;
        }
        float targetAspect = (float)windowsWidth / windowsHeight;
        float displayAspect = (float)displayW / displayH;
        int w, h;
        if (displayAspect >= targetAspect)
        {
            h = displayH;
            w = Mathf.RoundToInt(h * targetAspect);
        }
        else
        {
            w = displayW;
            h = Mathf.RoundToInt(w / targetAspect);
        }
        if (showDebugLog)
            Debug.Log($"<color=cyan>【初期化】</color> 画面 {displayW}x{displayH} に合わせる ({w}x{h})");
        Screen.SetResolution(w, h, isWinFullScreen);
        if (showDebugLog)
            Debug.Log($"<color=cyan>【初期化】</color> 解像度を適用 ({w}x{h})");
    }

    // プラットフォームに応じた初期シーンをロード
    private void LoadFirstScene()
    {
        string targetScene = "";

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        targetScene = windowsFirstScene;
#elif UNITY_ANDROID || UNITY_IOS
        targetScene = androidFirstScene;
#else
        targetScene = windowsFirstScene;
#endif

        if (!string.IsNullOrEmpty(targetScene))
        {
            if (showDebugLog)
                Debug.Log($"<color=green>【初期化】</color> プラットフォームに合致した最初のシーン '{targetScene}' をロードします。");
            SceneManager.LoadScene(targetScene);
        }
        else
        {
            Debug.LogError("<color=red>【エラー】</color> 初期ロード先のシーン名が設定されていません！");
        }
    }
}