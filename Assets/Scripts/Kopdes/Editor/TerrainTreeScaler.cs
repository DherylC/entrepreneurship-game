#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Editor-only tool: scales every tree already painted on a Terrain without using the Paint Trees
// brush. It edits the shared TerrainData asset, so the change appears in MapPlacement and
// MainGameplay alike. Undo is supported.
public class TerrainTreeScaler : EditorWindow
{
    public Terrain terrain;
    public float multiplier = 1.25f;
    public bool scaleWidth = true;
    public bool scaleHeight = true;
    [Tooltip("-1 = every tree type. Otherwise only trees painted with that prototype index.")]
    public int prototypeFilter = -1;

    [MenuItem("Tools/Terrain/Scale Trees")]
    [MenuItem("Window/Terrain Tree Scaler")]
    static void Open() => GetWindow<TerrainTreeScaler>("Scale Trees");

    // Also available from the Terrain component's right-click menu, in case the Tools menu is hidden.
    [MenuItem("CONTEXT/Terrain/Scale All Trees")]
    static void FromTerrainContext(MenuCommand command)
    {
        TerrainTreeScaler window = GetWindow<TerrainTreeScaler>("Scale Trees");
        window.terrain = (Terrain)command.context;
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Mass-scale painted terrain trees", EditorStyles.boldLabel);

        terrain = (Terrain)EditorGUILayout.ObjectField("Terrain", terrain, typeof(Terrain), true);
        if (terrain == null) terrain = Terrain.activeTerrain;
        EditorGUILayout.LabelField("Active:", terrain != null ? terrain.name : "none");

        multiplier = EditorGUILayout.FloatField("Multiplier", multiplier);
        scaleWidth = EditorGUILayout.Toggle("Scale Width", scaleWidth);
        scaleHeight = EditorGUILayout.Toggle("Scale Height", scaleHeight);
        prototypeFilter = EditorGUILayout.IntField("Prototype Index (-1 = all)", prototypeFilter);

        EditorGUILayout.Space();
        if (!GUILayout.Button("Apply to All Matching Trees")) return;

        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before scaling trees - this edits the shared TerrainData asset.");
            return;
        }
        if (terrain == null) { Debug.LogWarning("No Terrain selected."); return; }
        if (multiplier <= 0f) { Debug.LogWarning("Multiplier must be positive."); return; }

        TerrainData data = terrain.terrainData;
        Undo.RecordObject(data, "Scale Terrain Trees");

        TreeInstance[] trees = data.treeInstances;
        int changed = 0;

        for (int i = 0; i < trees.Length; i++)
        {
            TreeInstance tree = trees[i];
            if (prototypeFilter >= 0 && tree.prototypeIndex != prototypeFilter) continue;

            if (scaleWidth) tree.widthScale = Mathf.Clamp(tree.widthScale * multiplier, 0.01f, 10f);
            if (scaleHeight) tree.heightScale = Mathf.Clamp(tree.heightScale * multiplier, 0.01f, 10f);

            trees[i] = tree;
            changed++;
        }

        data.treeInstances = trees;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log($"[TreeScaler] Scaled {changed} trees on {terrain.name} by {multiplier}x.");
    }
}
#endif
