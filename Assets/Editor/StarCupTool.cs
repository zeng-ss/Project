#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using CasualGame.CoffeeAway;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 星空杯（带星星的杯子）：从现有杯子里拷一只做底模，换成"单色 + 星星"的可换色材质。
/// 现有 CoffeeCup.prefab 的 19 只普通杯完全不动，这里只产出新的 PF_StarCup.prefab。
/// </summary>
public static class StarCupTool
{
    private const string CupPrefab = "Assets/RawAsset/Prefab/Coffee/CoffeeCup.prefab";
    private const string StarPrefab = "Assets/RawAsset/Prefab/Coffee/PF_StarCup.prefab";
    private const string StarTexPath = "Assets/Game/Sprites/Cup/StarPattern.png";
    private const string MatDir = "Assets/Material/CupMaterial/Star";
    private const string ShaderName = "Custom/StarCup";

    [MenuItem("Tools/Coffee/5 · 生成星空杯预制体（可换色）")]
    public static void BuildStarCup()
    {
        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            Debug.LogError($"[StarCup] 找不到 {ShaderName}，先让 Unity 编译完再点");
            return;
        }

        var cupRoot = AssetDatabase.LoadAssetAtPath<GameObject>(CupPrefab);
        if (cupRoot == null)
        {
            Debug.LogError("[StarCup] 找不到 CoffeeCup.prefab");
            return;
        }

        // 1) 底模：拿 Heart/Magenta 这一只（含杯身、色带、奶泡、白圈、描边、影子）
        Transform source = null;
        foreach (Transform pattern in cupRoot.transform)
        {
            if (pattern.name != "Heart") continue;
            foreach (Transform leaf in pattern)
            {
                if (leaf.name.EndsWith("_Magenta")) { source = leaf; break; }
            }
        }

        if (source == null)
        {
            Debug.LogError("[StarCup] 找不到 Heart/CoffeeCup_A_Magenta 作为底模");
            return;
        }

        if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

        // 2) 材质
        var starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(StarTexPath);
        if (starTex == null) Debug.LogWarning($"[StarCup] 没找到星星贴图 {StarTexPath}，杯身不会显示星星");

        Material body = EnsureMaterial($"{MatDir}/MAT_StarCup_Body.mat", shader,
            m =>
            {
                m.SetColor("_BaseColor", new Color(0.72f, 0.18f, 0.62f, 1f));
                m.SetFloat("_TintScale", 1f);
                m.SetFloat("_StarStrength", 1f);
                m.SetFloat("_StarBoost", 0.72f);
                // 1.0 → 0.8：贴图少重复几次，星星整体放大 25%
                m.SetVector("_StarTiling", new Vector4(0.8f, 0.8f, 0f, 0f));
                m.SetFloat("_HighlightAmount", 0.08f);
                // 俯视时杯身是掠射角，原来的白边（rim）会把橙色冲成浅粉；描边另有独立网格，这里只留很淡一点
                m.SetFloat("_RimStrength", 0.08f);
                m.SetFloat("_RimPower", 3.6f);
                if (starTex != null) m.SetTexture("_StarTex", starTex);
            });

        Material gate = EnsureMaterial($"{MatDir}/MAT_StarCup_Gate.mat", shader,
            m =>
            {
                m.SetColor("_BaseColor", new Color(0.72f, 0.18f, 0.62f, 1f));
                m.SetFloat("_TintScale", 0.72f);
                m.SetFloat("_StarStrength", 0f);
                if (starTex != null) m.SetTexture("_StarTex", starTex);
            });

        // 描边：复制 Cup_Outline，只把白边加粗（普通杯的描边不动）
        Material outline = EnsureOutlineMaterial();

        // 顶面奶泡：爱心换成星星（同风格：外圈奶泡环 + 中央星星）
        Material foamStar = EnsureFoamStarMaterial();

        // 3) 造预制体
        GameObject cup = UnityEngine.Object.Instantiate(source.gameObject);
        cup.name = "PF_StarCup";
        var tint = cup.GetComponent<StarCupTint>();
        if (tint == null) tint = cup.AddComponent<StarCupTint>();

        var targets = new List<Renderer>();
        foreach (Renderer r in cup.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            string mesh = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : string.Empty;

            if (r.name == "CoffeeCup_A_Color" || mesh == "CoffeeCup_A_Color")
            {
                r.sharedMaterial = body;
                targets.Add(r);
            }
            else if (r.name == "CoffeeCup_A_Gate" || mesh == "CoffeeCup_A_Gate")
            {
                r.sharedMaterial = gate;
                targets.Add(r);
            }
            else if ((r.name.StartsWith("OutLine") || mesh == "CoffeeCup_A_ColorOutline") && outline != null)
            {
                r.sharedMaterial = outline;
            }
            else if (foamStar != null && (r.name == "CoffeeCup_A_Heart" || mesh == "CoffeeCup_A_Heart"))
            {
                r.sharedMaterial = foamStar;
            }
        }

        // 4) 换色表：从现有 19 只杯子身上取基色，按 ColorType 存档
        var palette = BuildPalette(cupRoot.transform);
        var so = new SerializedObject(tint);
        var renderersProp = so.FindProperty("targetRenderers");
        renderersProp.arraySize = targets.Count;
        for (int i = 0; i < targets.Count; i++) renderersProp.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];

        var paletteProp = so.FindProperty("palette");
        paletteProp.arraySize = palette.Length;
        for (int i = 0; i < palette.Length; i++) paletteProp.GetArrayElementAtIndex(i).colorValue = palette[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        // 作为 Vehicle 模板时需要有 Vehicle 组件
        if (cup.GetComponentInChildren<Vehicle>(true) == null)
        {
            cup.AddComponent<NormalCoffee>();
        }

        PrefabUtility.SaveAsPrefabAsset(cup, StarPrefab);
        UnityEngine.Object.DestroyImmediate(cup);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[StarCup] 已生成 {StarPrefab}：杯身+色带用可换色星星材质，色调由 StarCupTint 的 palette 决定");
    }

    // 顶面星星奶泡材质：复制爱心奶泡材质，只换贴图
    private static Material EnsureFoamStarMaterial()
    {
        const string heartMatPath = "Assets/Material/CupMaterial/MAT_MilkFoam_Heart.mat";
        const string starMatPath = "Assets/Material/CupMaterial/MAT_MilkFoam_Star.mat";
        const string starTexPath = "Assets/Texture2D/CupTexture/MilkFoam_Star.png";

        Material heart = AssetDatabase.LoadAssetAtPath<Material>(heartMatPath);
        Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>(starTexPath);
        if (heart == null || starTex == null)
        {
            Debug.LogWarning($"[StarCup] 生成星星奶泡材质失败 heart={(heart != null)} tex={(starTex != null)}");
            return null;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(starMatPath);
        if (mat == null)
        {
            mat = new Material(heart) { name = "MAT_MilkFoam_Star" };
            AssetDatabase.CreateAsset(mat, starMatPath);
        }
        else
        {
            mat.shader = heart.shader;
            mat.CopyPropertiesFromMaterial(heart);
        }

        mat.SetTexture("_MainTex", starTex);
        mat.SetTexture("_AlbedoMap", starTex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material EnsureMaterial(string path, Shader shader, Action<Material> setup)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        setup(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material EnsureOutlineMaterial()
    {
        string path = $"{MatDir}/MAT_StarCup_Outline.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/CupMaterial/Cup_Outline.mat");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            if (src == null) return null;
            mat = new Material(src);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (src != null)
        {
            mat.CopyPropertiesFromMaterial(src);
        }

        if (mat.HasProperty("_Outline")) mat.SetFloat("_Outline", 2.2f);
        if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", Color.white);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // 19 色表：遍历 CoffeeCup.prefab 里每个颜色杯的杯身材质基色
    private static Color[] BuildPalette(Transform cupRoot)
    {
        var palette = new Color[19];
        for (int i = 0; i < palette.Length; i++) palette[i] = Color.white;

        foreach (Transform pattern in cupRoot)
        {
            foreach (Transform leaf in pattern)
            {
                string name = leaf.name;
                int idx = name.LastIndexOf('_');
                if (idx < 0) continue;

                string suffix = name.Substring(idx + 1);
                if (suffix == "Prink") suffix = "Pink";
                if (!Enum.TryParse(suffix, out ColorType color)) continue;

                Renderer body = null;
                foreach (Renderer r in leaf.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "CoffeeCup_A_Color") { body = r; break; }
                }

                if (body == null || body.sharedMaterial == null) continue;

                Material m = body.sharedMaterial;
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                palette[(int)color] = c;
            }
        }

        return palette;
    }
}
#endif
