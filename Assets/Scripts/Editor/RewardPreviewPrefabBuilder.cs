#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成宝箱奖励预览条预制体（RewardPreviewPanel）。
    /// 面板宽度由 RewardPreviewPanel 运行时按奖励数量算，这里只搭固定结构。
    /// </summary>
    public static class RewardPreviewPrefabBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/RewardPreviewPanel";
        private const string PrefabPath = Folder + "/RewardPreviewPanel.prefab";
        private const string ActivityRes = "Assets/Resources/Activity/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成宝箱奖励预览条")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            Sprite bgSprite = LoadSprite("reward_preview_bg.png", 55);
            Sprite arrowSprite = LoadSprite("reward_preview_arrow.png");

            var root = new GameObject("RewardPreviewPanel", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var group = root.AddComponent<CanvasGroup>();
            var view = root.AddComponent<RewardPreviewPanel>();

            // 全屏点击区：点空白收起
            RectTransform block = CreateNode("Block", rootRect, 0, 0, 0, 0);
            block.anchorMin = Vector2.zero;
            block.anchorMax = Vector2.one;
            block.offsetMin = Vector2.zero;
            block.offsetMax = Vector2.zero;
            var blockImage = block.gameObject.AddComponent<Image>();
            blockImage.color = new Color(0f, 0f, 0f, 0f);
            blockImage.raycastTarget = true;
            var blockBtn = block.gameObject.AddComponent<Button>();
            blockBtn.targetGraphic = blockImage;
            blockBtn.transition = Selectable.Transition.None;

            // 奖励条本体
            RectTransform panel = CreateNode("Panel", rootRect, 600, 170, 0, 0);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = bgSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;

            RectTransform arrow = CreateNode("Arrow", panel, 48, 30, 0, -94);
            var arrowImage = arrow.gameObject.AddComponent<Image>();
            arrowImage.sprite = arrowSprite;
            arrowImage.raycastTarget = false;

            RectTransform content = CreateNode("Content", panel, 544, 150, 0, 0);

            RectTransform template = CreateNode("ItemTemplate", content, 110, 150, 0, 0);
            Image icon = CreateImage("Icon", template, 92, 92, 0, 20);
            TextMeshProUGUI count = CreateText("Count", template, "x1", 26,
                new Color(0.38f, 0.23f, 0.08f, 1f), 0, -54, 110, 36);
            template.gameObject.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("content").objectReferenceValue = content;
            so.FindProperty("arrow").objectReferenceValue = arrow;
            so.FindProperty("itemTemplate").objectReferenceValue = template.gameObject;
            so.FindProperty("block").objectReferenceValue = blockBtn;
            so.FindProperty("canvasGroup").objectReferenceValue = group;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[RewardPreview] 预制体已生成: {PrefabPath}");
        }

        private static RectTransform CreateNode(string name, Transform parent, float w, float h, float x, float y)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, float w, float h, float x, float y,
            Sprite sprite = null)
        {
            RectTransform rect = CreateNode(name, parent, w, h, x, y);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
            Color color, float x, float y, float w, float h)
        {
            RectTransform rect = CreateNode(name, parent, w, h, x, y);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _font;
            if (_font != null) label.fontSharedMaterial = _font.material;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }

        private static Sprite LoadSprite(string fileName, int border = 0)
        {
            string path = ActivityRes + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }

                var wanted = new Vector4(border, border, border, border);
                if (importer.spriteBorder != wanted)
                {
                    importer.spriteBorder = wanted;
                    dirty = true;
                }

                if (dirty) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif
