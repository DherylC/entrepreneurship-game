#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Editor-only tool to swap the font of every text object in the open scenes at once.
public class FontChanger : EditorWindow
{
    public TMP_FontAsset tmpFont;
    public Font legacyFont;
    public bool includeInactive = true;

    [MenuItem("Tools/UI/Change All Fonts")]
    [MenuItem("Window/Change All Fonts")]
    static void Open() => GetWindow<FontChanger>("Change All Fonts");

    void OnGUI()
    {
        EditorGUILayout.LabelField("Replace fonts across open scenes", EditorStyles.boldLabel);

        tmpFont = (TMP_FontAsset)EditorGUILayout.ObjectField("TextMeshPro Font", tmpFont, typeof(TMP_FontAsset), false);
        legacyFont = (Font)EditorGUILayout.ObjectField("Legacy Font (UI.Text)", legacyFont, typeof(Font), false);
        includeInactive = EditorGUILayout.Toggle("Include Inactive Objects", includeInactive);

        EditorGUILayout.Space();
        if (!GUILayout.Button("Apply To All Text In Open Scenes")) return;

        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before changing fonts.");
            return;
        }

        int tmpCount = 0;
        int legacyCount = 0;

        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (!includeInactive && !text.gameObject.activeInHierarchy) continue;
            if (tmpFont == null || text.font == tmpFont) continue;
            Undo.RecordObject(text, "Change All Fonts");
            text.font = tmpFont;
            EditorUtility.SetDirty(text);
            tmpCount++;
        }

        if (legacyFont != null)
        {
            foreach (Text text in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (!includeInactive && !text.gameObject.activeInHierarchy) continue;
                if (text.font == legacyFont) continue;
                Undo.RecordObject(text, "Change All Fonts");
                text.font = legacyFont;
                EditorUtility.SetDirty(text);
                legacyCount++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[FontChanger] Updated {tmpCount} TextMeshPro texts and {legacyCount} legacy UI texts.");
    }
}
#endif
