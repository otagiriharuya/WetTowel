using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// GameBalance の全体デバッグログを切り替えると、
// 全シーン・全プレハブの個別 showDebugLog も同じ値に連動させる。
// 個別のチェックボックスはそのまま使える（全体は一斉設定のスイッチ）。
[CustomEditor(typeof(GameBalance))]
public class GameBalanceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty prop = serializedObject.FindProperty("showDebugLog");
        bool before = prop.boolValue;
        DrawDefaultInspector();
        serializedObject.ApplyModifiedProperties();
        if (prop.boolValue != before)
            SyncAll(prop.boolValue);
    }

    public static void SyncAll(bool value)
    {
        int changed = 0;

        // プレハブ
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            int n = SyncInHierarchy(root, value, false);
            if (n > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                changed += n;
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // シーン
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Scene scene = SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.isLoaded;
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                n += SyncInHierarchy(root, value, wasLoaded);
            changed += n;

            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                // 開いていたシーンは保存しない（編集中の変更を巻き込まないため）。
                // 開いていなかったシーンは保存して閉じる。
                if (!wasLoaded)
                    EditorSceneManager.SaveScene(scene);
            }
            if (!wasLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        Debug.Log($"[GameBalance] デバッグログ全体を {(value ? "ON" : "OFF")} にし、個別設定 {changed} 件を連動させました。");
    }

    private static int SyncInHierarchy(GameObject root, bool value, bool recordUndo)
    {
        int changed = 0;
        foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null)
                continue;
            FieldInfo field = FindShowDebugLogField(mb.GetType());
            if (field == null)
                continue;
            if ((bool)field.GetValue(mb) == value)
                continue;
            if (recordUndo)
                Undo.RecordObject(mb, "Sync showDebugLog");
            field.SetValue(mb, value);
            EditorUtility.SetDirty(mb);
            changed++;
        }
        return changed;
    }

    private static FieldInfo FindShowDebugLogField(System.Type type)
    {
        for (System.Type t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
        {
            FieldInfo field = t.GetField("showDebugLog",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (field != null && field.FieldType == typeof(bool))
                return field;
        }
        return null;
    }
}
