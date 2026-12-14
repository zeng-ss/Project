#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 美术工具：把咖啡杯换成"贴纸风 + 可换色"材质。
/// 1) 按现有 Cup_Heart_* 的基色生成同款 Cup_Sticker_* 材质（一个 _BaseColor 驱动整套配色）
/// 2) 把 CoffeeCup.prefab 里的杯身材质换成对应的 Sticker 材质，并把白描边加粗
/// </summary>
public static class CoffeeCupStickerTool
{
    private const string CupPrefab = "Assets/RawAsset/Prefab/Coffee/CoffeeCup.prefab";
    private const string MatDir = "Assets/Material/CupMaterial";
    private const string StickerDir = "Assets/Material/CupMaterial/Sticker";
    private const string ShaderName = "Custom/CupSticker";

    [MenuItem("Tools/Coffee/1 · 生成可换色杯子材质")]
    public static void BuildMaterials()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"[CupSticker] 找不到着色器 {ShaderName}");
            return;
        }

        if (!Directory.Exists(StickerDir)) Directory.CreateDirectory(StickerDir);

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var src = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (src == null || !src.name.StartsWith("Cup_Heart_") || src.name.EndsWith("_Tray")) continue;

            string colorName = src.name.Substring("Cup_Heart_".Length);
            string outPath = $"{StickerDir}/Cup_Sticker_{colorName}.mat";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            bool isNew = mat == null;
            if (isNew)
            {
                mat = new Material(shader) { name = $"Cup_Sticker_{colorName}" };
                AssetDatabase.CreateAsset(mat, outPath);
            }

            mat.shader = shader;
            Color baseColor = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
            mat.SetColor("_BaseColor", baseColor);
            EditorUtility.SetDirty(mat);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[CupSticker] 已生成/更新 {count} 份可换色材质：{StickerDir}");
    }

    [MenuItem("Tools/Coffee/2 · 套用到 CoffeeCup 并加粗白描边")]
    public static void ApplyToCupPrefab()
    {
        var outline = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Cup_Outline.mat");
        if (outline != null && outline.HasProperty("_Outline"))
        {
            outline.SetFloat("_Outline", 2.6f);
            if (outline.HasProperty("_OutlineColor")) outline.SetColor("_OutlineColor", Color.white);
            EditorUtility.SetDirty(outline);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(CupPrefab);
        int changed = 0;
        try
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.name.StartsWith("Cup_Heart_")) continue;

                    string colorName = m.name.Substring("Cup_Heart_".Length);
                    var sticker = AssetDatabase.LoadAssetAtPath<Material>($"{StickerDir}/Cup_Sticker_{colorName}.mat");
                    if (sticker == null) continue;

                    mats[i] = sticker;
                    changed++;
                }

                renderer.sharedMaterials = mats;
            }

            PrefabUtility.SaveAsPrefabAsset(root, CupPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[CupSticker] CoffeeCup.prefab 替换 {changed} 个杯身材质（白描边已加粗）");
    }
}
#endif
