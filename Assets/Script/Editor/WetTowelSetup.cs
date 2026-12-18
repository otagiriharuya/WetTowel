using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WetTowelSetup
{
    [MenuItem("WetTowel/Setup Completion")]
    public static void SetupCompletion()
    {
        Debug.Log("[WetTowel] Setup Completion を開始します。");
        ImportSpritesAsSprite();
        AssetDatabase.Refresh();

        Sprite whiteSquare = AssetDatabase.LoadAssetAtPath<Sprite>(SetupConstants.WhiteSquarePath);
        Sprite wetTowel = AssetDatabase.LoadAssetAtPath<Sprite>(SetupConstants.WetTowelPath);
        Sprite customer = AssetDatabase.LoadAssetAtPath<Sprite>(SetupConstants.CustomerPath);
        Debug.Log($"[WetTowel] スプライト読込: white={whiteSquare != null} towel={wetTowel != null} customer={customer != null}");
        if (whiteSquare == null || wetTowel == null || customer == null)
        {
            Debug.LogError("[WetTowel] スプライトの読み込みに失敗しました。中止します。");
            return;
        }

        FixPrefabs(wetTowel, customer); // スプライト設定
        foreach (string scene in SetupConstants.TitleScenes) SetupHowToPanel(scene, "TutorialPanel", HowToPlayPanel.PanelKind.Flow);
        foreach (string scene in SetupConstants.SelectScenes) SetupHowToPanel(scene, "RulePanel", HowToPlayPanel.PanelKind.Rules);
        foreach (string scene in SetupConstants.GameScenes) SetupGameScene(scene, whiteSquare);

        AssetDatabase.SaveAssets();
        Debug.Log("[WetTowel] Setup Completion が完了しました。");
    }

    // 全てのシーンのスプライト設定を確認
    [MenuItem("WetTowel/Verify References")]
    public static void VerifyReferences()
    {
        int problems = 0;
        foreach (string scene in SetupConstants.TitleScenes.Concat(SetupConstants.SelectScenes).Concat(SetupConstants.GameScenes))
        {
            Scene s = EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            foreach (SpriteRenderer sr in Object.FindObjectsOfType<SpriteRenderer>(true))
            {
                if (sr.sprite == null)
                {
                    Debug.LogWarning($"[Verify] {scene}: SpriteRendererのスプライト未設定: {sr.gameObject.name}");
                    problems++;
                }
            }
            foreach (HowToPlayPanel p in Object.FindObjectsOfType<HowToPlayPanel>(true))
            {
                if (p == null) continue;
            }
            foreach (GameTutorial t in Object.FindObjectsOfType<GameTutorial>(true))
            {
                if (t == null) continue;
            }
            Debug.Log($"[Verify] {scene} を確認しました。");
        }
        Debug.Log(problems == 0
            ? "[Verify] 問題なし: 全シーンのSpriteRendererにスプライトが設定されています。"
            : $"[Verify] 問題 {problems} 件が残っています。");
    }
    
    // スプライトをインポート
    private static void ImportSpritesAsSprite()
    {
        foreach (string path in new[] { SetupConstants.WhiteSquarePath, SetupConstants.WetTowelPath, SetupConstants.CustomerPath })
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[WetTowel] TextureImporterが取得できません: {path}");
                continue;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();
            Debug.Log($"[WetTowel] Sprite化: {path}");
        }
    }

    // プラハブのスプライト設定
    private static void FixPrefabs(Sprite wetTowel, Sprite customer)
    {
        GameObject customerRoot = PrefabUtility.LoadPrefabContents(SetupConstants.CustomerPrefabPath);
        SpriteRenderer customerSr = customerRoot.transform.Find("MainUnit")?.GetComponent<SpriteRenderer>();
        if (customerSr != null)
        {
            customerSr.sprite = customer;
            Debug.Log("[WetTowel] Customer.prefab MainUnit にスプライトを設定しました。");
        }
        else
        {
            Debug.LogError("[WetTowel] Customer.prefab に MainUnit が見つかりません。");
        }
        PrefabUtility.SaveAsPrefabAsset(customerRoot, SetupConstants.CustomerPrefabPath);
        PrefabUtility.UnloadPrefabContents(customerRoot);

        GameObject towelRoot = PrefabUtility.LoadPrefabContents(SetupConstants.WetTowelPrefabPath);
        SpriteRenderer[] towelSrs = towelRoot.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in towelSrs)
            sr.sprite = wetTowel;
        Debug.Log($"[WetTowel] WetTowel.prefab のSpriteRenderer {towelSrs.Length} 件にスプライトを設定しました。");
        PrefabUtility.SaveAsPrefabAsset(towelRoot, SetupConstants.WetTowelPrefabPath);
        PrefabUtility.UnloadPrefabContents(towelRoot);
    }

    // 選び方パネルのセットアップ
    private static void SetupHowToPanel(string scenePath, string panelName, HowToPlayPanel.PanelKind kind)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        
        if (scenePath.Contains("/Mobile/"))
            return;

        GameObject panel = SetupHelpers.FindInScene(scene, panelName);
        if (panel == null)
        {
            Debug.LogError($"[WetTowel] {scenePath}: {panelName} が見つかりません。");
            return;
        }

        panel.transform.SetAsLastSibling();

        Transform imgTr = panel.transform.Find("Image");
        RectTransform imgRt = imgTr != null ? imgTr.GetComponent<RectTransform>() : null;
        if (imgRt != null && imgRt.sizeDelta.y < 1000f)
        {
            imgRt.sizeDelta = new Vector2(1500f, 1000f);
            Debug.Log($"[WetTowel] {scenePath}: {panelName} の白パネルを1500x1000に広げました。");
        }

        if (panel.GetComponent<HowToPlayPanel>() != null)
        {
            FixHowToPanelButtons(panel, imgTr);
            HowToPlayPanel existing = panel.GetComponent<HowToPlayPanel>();
            SerializedObject existingSo = new SerializedObject(existing);
            existingSo.FindProperty("kind").enumValueIndex = (int)kind;
            existingSo.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[WetTowel] {scenePath}: {panelName} は既にセットアップ済みのためスキップします。（ボタン配置と表示内容 {kind} を適用）");
            return;
        }

        Text bodyText = null;
        foreach (Text t in panel.GetComponentsInChildren<Text>(true))
        {
            if (t.text.Contains("一枚画像"))
                bodyText = t;
        }
        if (bodyText == null)
        {
            Debug.LogError($"[WetTowel] {scenePath}: プレースホルダーTextが見つかりません。");
            return;
        }

        // 説明文エリアを下部のボタン分だけ空ける
        RectTransform bodyRt = bodyText.rectTransform;
        bodyRt.anchorMin = new Vector2(0f, 0f);
        bodyRt.anchorMax = new Vector2(1f, 1f);
        bodyRt.offsetMin = new Vector2(24f, 96f);
        bodyRt.offsetMax = new Vector2(-24f, -16f);
        bodyText.alignment = TextAnchor.UpperLeft;

        Font font = bodyText.font;

        Transform buttonParent = imgTr != null ? imgTr : panel.transform;
        Button prev = SetupHelpers.CreateTextButton(buttonParent, "PrevPageButton", "◀ 前へ", font, new Color(0.85f, 0.85f, 0.85f));
        Button next = SetupHelpers.CreateTextButton(buttonParent, "NextPageButton", "次へ ▶", font, new Color(0.85f, 0.85f, 0.85f));
        Text pageLabel = SetupHelpers.CreateLabel(buttonParent, "PageLabel", kind == HowToPlayPanel.PanelKind.Rules ? "1 / 4" : "1 / 3", font);

        FixHowToPanelButtons(panel, imgTr);

        HowToPlayPanel howTo = panel.GetComponent<HowToPlayPanel>();
        if (howTo == null)
            howTo = panel.AddComponent<HowToPlayPanel>();

        // SerializedFieldへ割り当て
        SerializedObject so = new SerializedObject(howTo);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("bodyText").objectReferenceValue = bodyText;
        so.FindProperty("prevButton").objectReferenceValue = prev;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("pageLabel").objectReferenceValue = pageLabel;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[WetTowel] {scenePath}: {panelName} をページ式の遊び方パネルにしました。");
    }

    // ページ送りボタンを配置
    private static void FixHowToPanelButtons(GameObject panel, Transform imgTr)
    {
        if (imgTr == null)
        {
            Debug.LogWarning($"[WetTowel] {panel.name}: 白パネル（Image）が見つからないためボタン配置を直せません。");
            return;
        }
        Transform prevTr = panel.transform.Find("PrevPageButton");
        if (prevTr == null) prevTr = imgTr.Find("PrevPageButton");
        Transform nextTr = panel.transform.Find("NextPageButton");
        if (nextTr == null) nextTr = imgTr.Find("NextPageButton");
        Transform labelTr = panel.transform.Find("PageLabel");
        if (labelTr == null) labelTr = imgTr.Find("PageLabel");

        if (prevTr != null)
        {
            prevTr.SetParent(imgTr, false);
            SetupHelpers.SetAnchored(prevTr.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(90f, 40f), new Vector2(120, 48));
        }
        if (nextTr != null)
        {
            nextTr.SetParent(imgTr, false);
            SetupHelpers.SetAnchored(nextTr.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-90f, 40f), new Vector2(120, 48));
        }
        if (labelTr != null)
        {
            labelTr.SetParent(imgTr, false);
            SetupHelpers.SetAnchored(labelTr.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(120, 40));
        }
        foreach (Transform btnTr in new[] { prevTr, nextTr })
        {
            if (btnTr == null) continue;
            Image img = btnTr.GetComponent<Image>();
            if (img != null)
                img.type = Image.Type.Sliced;
        }
        Debug.Log($"[WetTowel] {panel.name}: ページ送りボタンを白パネル内に固定サイズ（120x48）で配置しました。");
    }

    // ゲームシーンの設定
    private static void SetupGameScene(string scenePath, Sprite whiteSquare)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        
        if (scenePath.Contains("/Mobile/"))
            return;

        foreach (SpriteRenderer sr in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr.sprite == null && SetupConstants.SlotObjectNames.Contains(sr.gameObject.name))
            {
                sr.sprite = whiteSquare;
                Debug.Log($"[WetTowel] {scenePath}: {sr.gameObject.name} に白四角スプライトを設定しました。");
            }
        }

        foreach (Text t in Object.FindObjectsOfType<Text>(true))
        {
            if (t.text.Contains("Conbo"))
            {
                t.text = "COMBO";
                Debug.Log($"[WetTowel] {scenePath}: ComboTextのtypoを修正しました。");
            }
        }

        Canvas mainCanvas = SetupHelpers.FindMainCanvas();
        if (mainCanvas == null)
        {
            Debug.LogError($"[WetTowel] {scenePath}: メインCanvasが見つかりません。");
            return;
        }

        Font font = null;
        Text anyText = Object.FindObjectOfType<Text>();
        if (anyText != null)
            font = anyText.font;

        // 操作ヒントバー（画面下部・常時表示）
        if (mainCanvas.transform.Find("HintBar") == null)
        {
            Text hint = SetupHelpers.CreateLabel(mainCanvas.transform, "HintBar",
                "ドラッグ: ストック → 保温/保冷で温度調整 → 客へ提供　　Esc: 終了", font);
            hint.fontSize = 26;
            hint.color = Color.white;
            hint.alignment = TextAnchor.MiddleCenter;
            SetupHelpers.SetAnchored(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(1500, 44));
            Debug.Log($"[WetTowel] {scenePath}: 操作ヒントバーを追加しました。");
        }

        // 「？」ボタン（画面右上・チュートリアル再表示）
        Button helpButton = null;
        if (mainCanvas.transform.Find("HelpButton") == null)
        {
            helpButton = SetupHelpers.CreateTextButton(mainCanvas.transform, "HelpButton", "？", font, new Color(1f, 0.95f, 0.7f));
            helpButton.GetComponentInChildren<Text>().fontSize = 40;
            SetupHelpers.SetAnchored(helpButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-70f, -70f), new Vector2(90, 90));
            Debug.Log($"[WetTowel] {scenePath}: 「？」ボタンを追加しました。");
        }
        else
        {
            helpButton = mainCanvas.transform.Find("HelpButton").GetComponent<Button>();
        }

        // チュートリアルオーバーレイ
        if (mainCanvas.transform.Find("TutorialOverlay") == null)
        {
            GameObject overlay = new GameObject("TutorialOverlay", typeof(RectTransform), typeof(Image), typeof(GameTutorial));
            overlay.transform.SetParent(mainCanvas.transform, false);
            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image dim = overlay.GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);

            GameObject box = new GameObject("TutorialBox", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(overlay.transform, false);
            box.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.95f);
            SetupHelpers.SetAnchored(box.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 170f), new Vector2(1100, 260));

            Text stepText = SetupHelpers.CreateLabel(box.transform, "StepText", "", font);
            stepText.color = Color.black;
            stepText.fontSize = 30;
            stepText.alignment = TextAnchor.UpperLeft;
            SetupHelpers.SetAnchored(stepText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 27f), new Vector2(-32f, -86f));

            Text stepLabel = SetupHelpers.CreateLabel(box.transform, "StepLabel", "1 / 5", font);
            stepLabel.color = Color.black;
            stepLabel.fontSize = 24;
            stepLabel.alignment = TextAnchor.MiddleCenter;
            SetupHelpers.SetAnchored(stepLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 30f), new Vector2(140, 40));

            Button nextBtn = SetupHelpers.CreateTextButton(box.transform, "NextButton", "次へ", font, new Color(0.6f, 0.9f, 0.6f));
            SetupHelpers.SetAnchored(nextBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-110f, 32f), new Vector2(170, 56));

            Button skipBtn = SetupHelpers.CreateTextButton(box.transform, "SkipButton", "スキップ", font, new Color(0.85f, 0.85f, 0.85f));
            SetupHelpers.SetAnchored(skipBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(110f, 32f), new Vector2(170, 56));

            GameTutorial tutorial = overlay.GetComponent<GameTutorial>();
            SerializedObject so = new SerializedObject(tutorial);
            so.FindProperty("panel").objectReferenceValue = overlay;
            so.FindProperty("stepText").objectReferenceValue = stepText;
            so.FindProperty("nextButton").objectReferenceValue = nextBtn;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            so.FindProperty("stepLabel").objectReferenceValue = stepLabel;
            so.FindProperty("helpButton").objectReferenceValue = helpButton;
            so.ApplyModifiedProperties();

            overlay.GetComponent<Image>().enabled = false;
            box.SetActive(false);
            Debug.Log($"[WetTowel] {scenePath}: チュートリアルオーバーレイを追加しました。");
        }

        Transform overlayTr = mainCanvas.transform.Find("TutorialOverlay");
        if (overlayTr != null)
            overlayTr.SetAsLastSibling();

        if (overlayTr != null)
        {
            Transform boxTr = overlayTr.Find("TutorialBox");
            if (boxTr != null)
            {
                SetupHelpers.SetAnchored(boxTr.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 170f), new Vector2(1100, 260));
                Transform stTr = boxTr.Find("StepText");
                if (stTr != null)
                    SetupHelpers.SetAnchored(stTr.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 1f),
                        new Vector2(0f, 27f), new Vector2(-32f, -86f));
                Transform nxTr = boxTr.Find("NextButton");
                if (nxTr != null)
                    SetupHelpers.SetAnchored(nxTr.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                        new Vector2(-110f, 32f), new Vector2(170, 56));
                Transform skTr = boxTr.Find("SkipButton");
                if (skTr != null)
                    SetupHelpers.SetAnchored(skTr.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(110f, 32f), new Vector2(170, 56));
                Transform lbTr = boxTr.Find("StepLabel");
                if (lbTr != null)
                    SetupHelpers.SetAnchored(lbTr.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, 30f), new Vector2(140, 40));
                Debug.Log($"[WetTowel] {scenePath}: チュートリアルボックスのレイアウトを修正しました。");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[WetTowel] {scenePath}: ゲーム画面のセットアップが完了しました。");
    }
}
