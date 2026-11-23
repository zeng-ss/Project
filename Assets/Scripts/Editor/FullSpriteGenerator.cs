#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CasualGame.Editor
{
    /// <summary>
    /// 把"只画了左半边、右边是竖直断口"的 UI 图，镜像补成左右完整的图。
    /// 生成到 Assets/Game/Sprites/CarSort_Full/&lt;原名&gt;.png，导入设置按源图对齐（PPU 一致、FullRect、保留透明）。
    /// 在 Project 里选中若干张图执行，就是处理选中的；没选中就处理 DefaultNames 里那批。
    /// </summary>
    public static class FullSpriteGenerator
    {
        private const string SourceFolder = "Assets/Game/Sprites/CarSort";
        private const string OutputFolder = "Assets/Game/Sprites/CarSort_Full";

        /// <summary>默认处理的图：都是左半边、右边被竖切的弹窗 / 标题底板。</summary>
        private static readonly string[] DefaultNames =
        {
            "panel-header-background",
            "panel-header-background_1",
            "panel-header-background-red",
            "pop-up-header",
            "pop-up-header-blue",
            "collection-pop-up-header",
            "grand-collection-pop-up-header",
            "grand-league-info-pop-up-header",
            "panel-main-background",
            "panel-main-background-red",
            "pop-up-main-panel-background",
            "pop-up-main-panel-background-blue",
            "collection-pop-up-main-panel-background",
            "grand-collection-pop-up-main-panel-background",
            "grand-league-info-pop-up-panel-background",
            "user-profile-stats-header",
            "grand-collection-panel-star-chet-pop-up-button",
        };

        [MenuItem("Tools/资源/生成完整Sprite（镜像补全）")]
        public static void Generate()
        {
            List<string> names = SelectedNames();
            if (names.Count == 0) names = new List<string>(DefaultNames);

            Directory.CreateDirectory(OutputFolder);

            int done = 0;
            foreach (string name in names)
            {
                if (GenerateOne(name)) done++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[FullSprite] 已生成 {done}/{names.Count} 张完整图 → {OutputFolder}");
        }

        private static List<string> SelectedNames()
        {
            var names = new List<string>();
            foreach (Object obj in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png")) continue;
                names.Add(Path.GetFileNameWithoutExtension(path));
            }

            return names;
        }

        private static bool GenerateOne(string name)
        {
            string srcPath = $"{SourceFolder}/{name}.png";
            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[FullSprite] 找不到源图 {srcPath}");
                return false;
            }

            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!srcTex.LoadImage(File.ReadAllBytes(srcPath)))
            {
                Object.DestroyImmediate(srcTex);
                Debug.LogWarning($"[FullSprite] 读取失败 {srcPath}");
                return false;
            }

            int w = srcTex.width, h = srcTex.height;
            Color32[] src = srcTex.GetPixels32();

            // 只处理左半边：左边基本是空的，右边几乎顶满（竖直断口）
            if (!IsLeftHalf(src, w, h))
            {
                Object.DestroyImmediate(srcTex);
                Debug.LogWarning($"[FullSprite] {name} 看起来不是左半边图，跳过（避免把完整图再镜像一遍）");
                return false;
            }

            var dst = new Color32[w * 2 * h];
            for (int y = 0; y < h; y++)
            {
                int srcRow = y * w;
                int dstRow = y * w * 2;
                for (int x = 0; x < w; x++)
                {
                    Color32 c = src[srcRow + x];
                    dst[dstRow + x] = c; // 原图放左边
                    dst[dstRow + (w * 2 - 1 - x)] = c; // 镜像放右边
                }
            }

            var outTex = new Texture2D(w * 2, h, TextureFormat.RGBA32, false);
            outTex.SetPixels32(dst);
            outTex.Apply();

            Directory.CreateDirectory(OutputFolder);
            string outPath = $"{OutputFolder}/{name}.png";
            File.WriteAllBytes(outPath, outTex.EncodeToPNG());

            Object.DestroyImmediate(srcTex);
            Object.DestroyImmediate(outTex);

            AssetDatabase.Refresh();
            ApplyImportSettings(outPath, srcPath);
            return true;
        }

        /// <summary>左边缘几乎透明、右边缘几乎实心 → 是被竖切成左半边的图。</summary>
        private static bool IsLeftHalf(Color32[] px, int w, int h)
        {
            int leftSolid = 0, rightSolid = 0;
            for (int y = 0; y < h; y++)
            {
                if (px[y * w].a > 25) leftSolid++;
                if (px[y * w + w - 1].a > 25) rightSolid++;
            }

            return leftSolid < h * 0.2f && rightSolid > h * 0.6f;
        }

        private static void ApplyImportSettings(string outPath, string srcPath)
        {
            if (AssetImporter.GetAtPath(outPath) is not TextureImporter importer) return;
            var srcImporter = AssetImporter.GetAtPath(srcPath) as TextureImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = srcImporter != null ? srcImporter.spritePixelsPerUnit : 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            // 压缩档次跟源图保持一致，避免 UI 出现色块
            importer.textureCompression = srcImporter != null
                ? srcImporter.textureCompression
                : TextureImporterCompression.Compressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            // UI 会被拉伸，用 FullRect 网格，边缘不会被 Tight 裁掉
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
#endif
