#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成七日登录面板骨架（SevenDayLoginForm#11106）。
    /// 面板里**不摆**奖励格：Day1/Day7 是独立预制体，运行时由 SevenDayLoginForm 加载到 Content 下，
    /// Content 的 GridLayout 只负责六张普通卡，Day7 的 LayoutElement.ignoreLayout 由代码加。
    /// </summary>
    public static class SevenDayLoginPrefabBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/SevenDayLoginForm";
        private const string PrefabPath = Folder + "/SevenDayLoginForm#11106.prefab";
        private const string GeneralSprites = "Assets/Game/Sprites/General/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成七日登录面板")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            var root = new GameObject("SevenDayLoginForm#11106", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(1080, 1920);

            var form = root.AddComponent<SevenDayLoginForm>();

            // ---------------------------------------------------------- 遮罩
            RectTransform mask = CreateNode("Mask", rootRect, 1080, 1920, 0, 0);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.sizeDelta = Vector2.zero;
            var maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.color = new Color(0f, 0f, 0f, 0.98f);
            maskImage.raycastTarget = true;

            // ---------------------------------------------------------- 面板
            RectTransform panel = CreateNode("Panel", rootRect, 950, 1220, 0, 0);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = LoadSprite(GeneralSprites + "bg.png");
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;

            RectTransform banner = CreateNode("Banner", panel, 840, 180, 0, 591);
            var bannerImage = banner.gameObject.AddComponent<Image>();
            bannerImage.sprite = LoadSprite(GeneralSprites + "title.png");
            bannerImage.type = Image.Type.Simple;
            bannerImage.raycastTarget = false;
            TextMeshProUGUI titleTxt = CreateText("TitleTxt", banner, "Login Pass", 62, Color.white, 0, 4, 780, 110);
            AddShadow(titleTxt, new Color(0.55f, 0.26f, 0.03f, 1f), new Vector2(2f, -3f));

            // ---------------------------------------------------------- 关闭按钮
            RectTransform closeRect = CreateNode("CloseBtn", panel, 88, 88, 393, 579);
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.sprite = LoadSprite(GeneralSprites + "icon_close.png");
            closeImage.raycastTarget = true;
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImage;
            closeBtn.transition = Selectable.Transition.None;

            // ---------------------------------------------------------- 奖励格容器
            RectTransform content = CreateNode("Content", panel, 879, 864, 0, 0);
            var contentImage = content.gameObject.AddComponent<Image>();
            contentImage.sprite = LoadSprite("Assets/Game/Sprites/SettingDialog/bg_blue.png");
            contentImage.type = Image.Type.Sliced;
            contentImage.raycastTarget = false;

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(260f, 240f);
            grid.spacing = new Vector2(16f, 16f);
            grid.padding = new RectOffset(0, 0, 22, 0);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            // ---------------------------------------------------------- 底部
            TextMeshProUGUI descTxt = CreateText("DescTxt", panel, "Day 1 reward is ready!", 35,
                new Color(1f, 0.91f, 0.78f, 1f), 0, -370, 780, 60);

            RectTransform claimRect = CreateNode("ClaimBtn", panel, 372, 140, 0, -495);
            var claimImage = claimRect.gameObject.AddComponent<Image>();
            claimImage.sprite = LoadSprite(GeneralSprites + "btn_green_154.png");
            claimImage.type = Image.Type.Sliced;
            claimImage.raycastTarget = true;
            var claimBtn = claimRect.gameObject.AddComponent<Button>();
            claimBtn.targetGraphic = claimImage;
            claimBtn.transition = Selectable.Transition.None;

            TextMeshProUGUI claimTxt = CreateText("ClaimTxt", claimRect, "Claim", 54, Color.white, 0, 4, 440, 100);
            AddShadow(claimTxt, new Color(0.13f, 0.35f, 0.05f, 1f), new Vector2(2f, -3f));

            // ---------------------------------------------------------- 引用
            var so = new SerializedObject(form);
            so.FindProperty("content").objectReferenceValue = content;
            so.FindProperty("closeBtn").objectReferenceValue = closeBtn;
            so.FindProperty("claimBtn").objectReferenceValue = claimBtn;
            so.FindProperty("claimTxt").objectReferenceValue = claimTxt;
            so.FindProperty("descTxt").objectReferenceValue = descTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[SevenDayLogin] 面板骨架已生成: {PrefabPath}");
        }

        // -------------------------------------------------------------- 工具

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

        private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float size,
            Color color, float x, float y, float w = 300, float h = 60)
        {
            RectTransform rect = CreateNode(name, parent, w, h, x, y);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            if (_font != null) text.fontSharedMaterial = _font.material;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
