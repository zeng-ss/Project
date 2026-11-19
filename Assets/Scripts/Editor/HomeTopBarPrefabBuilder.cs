#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成主页顶部活动横条（HomeTopBar）预制体。
    /// 宽度固定 900，进度由 HomeTopBar 运行时改 fillAmount。
    /// </summary>
    public static class HomeTopBarPrefabBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/HomeTopBar";
        private const string PrefabPath = Folder + "/HomeTopBar.prefab";
        private const string ActivityRes = "Assets/Resources/Activity/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成主页顶部横条")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            Sprite bg = LoadSprite("top_bar_bg.png", 55);
            Sprite fillSprite = LoadSprite("top_bar_fill.png", 0);
            Sprite ring = LoadSprite("top_icon_ring.png", 0);
            Sprite helmet = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Sprites/Item/Side_Top.png");

            var root = new GameObject("HomeTopBar", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(900f, 96f);

            // 底条
            RectTransform bar = CreateNode("Bar", rootRect, 740f, 90f, 60f, 0f);
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.sprite = bg;
            barImage.type = Image.Type.Sliced;
            barImage.color = Color.white;
            bar.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            RectTransform fillRect = CreateNode("Fill", bar, 700f, 70f, 0f, 0f);
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(10f, 0f);
            var fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = fillSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            // 数量
            TextMeshProUGUI count = CreateText("CountTxt", bar, "0/20", 40, Color.white, 60f, 0f, 700f, 60f);
            AddOutline(count, new Color(0.06f, 0.1f, 0.22f, 1f), new Vector2(2f, -2f));

            // 左侧头盔
            RectTransform icon = CreateNode("HelmetIcon", rootRect, 96f, 96f, -392f, 0f);
            var ringImage = icon.gameObject.AddComponent<Image>();
            ringImage.sprite = ring;
            ringImage.raycastTarget = false;

            RectTransform helmetRect = CreateNode("Helmet", icon, 76f, 78f, 0f, 2f);
            var helmetImage = helmetRect.gameObject.AddComponent<Image>();
            helmetImage.sprite = helmet;
            helmetImage.preserveAspect = true;
            helmetImage.raycastTarget = false;

            // 倍率滑条（通关回家播动画时才显示）
            RectTransform strip = CreateNode("Strip", rootRect, 620f, 70f, 20f, -92f);
            strip.gameObject.SetActive(false);
            var stripBg = strip.gameObject.AddComponent<Image>();
            stripBg.sprite = bg;
            stripBg.type = Image.Type.Sliced;
            stripBg.color = new Color(1f, 1f, 1f, 0.95f);

            var stripGroup = strip.gameObject.AddComponent<CanvasGroup>();

            var slots = new RectTransform[4];
            string[] slotTexts = { "x5", "x10", "x50", "x100" };
            for (int i = 0; i < slotTexts.Length; i++)
            {
                RectTransform slot = CreateNode($"Slot{i}", strip, 130f, 54f, -225f + i * 150f, 0f);
                TextMeshProUGUI slotTxt = CreateText("Txt", slot, slotTexts[i], 30,
                    new Color(1f, 0.87f, 0.55f, 1f), 0f, 0f, 130f, 54f);
                AddOutline(slotTxt, new Color(0.06f, 0.1f, 0.22f, 1f), new Vector2(1.5f, -1.5f));
                slots[i] = slot;
            }

            // 点击
            RectTransform hit = CreateNode("Button", rootRect, 900f, 96f, 0f, 0f);
            var hitImage = hit.gameObject.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            var btn = hit.gameObject.AddComponent<Button>();
            btn.targetGraphic = hitImage;
            btn.transition = Selectable.Transition.None;

            var view = root.AddComponent<HomeTopBar>();
            var so = new SerializedObject(view);
            so.FindProperty("button").objectReferenceValue = btn;
            so.FindProperty("fill").objectReferenceValue = fill;
            so.FindProperty("countTxt").objectReferenceValue = count;
            so.FindProperty("helmetIcon").objectReferenceValue = icon;
            so.FindProperty("fxRoot").objectReferenceValue = rootRect;
            so.FindProperty("strip").objectReferenceValue = strip;
            so.FindProperty("stripGroup").objectReferenceValue = stripGroup;
            var slotsProp = so.FindProperty("multiplierSlots");
            slotsProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[HomeTopBar] 预制体已生成: {PrefabPath}");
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

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            float x, float y, float w, float h)
        {
            RectTransform rect = CreateNode(name, parent, w, h, x, y);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            if (_font != null)
            {
                tmp.font = _font;
                tmp.fontSharedMaterial = _font.material;
            }

            return tmp;
        }

        private static void AddOutline(TMP_Text text, Color color, Vector2 distance)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static Sprite LoadSprite(string fileName, int border)
        {
            string path = ActivityRes + fileName;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && (importer.textureType != TextureImporterType.Sprite ||
                                     (border > 0 && importer.spriteBorder == Vector4.zero)))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                if (border > 0) importer.spriteBorder = new Vector4(border, border, border, border);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif
