#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成 Cup 排行榜面板（CupUIForm#11107）。
    /// 列表用 LoopList + CupRankCell，底部固定一行放玩家自己。
    /// </summary>
    public static class CupUIFormPrefabBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/CupUIForm";
        private const string PrefabPath = Folder + "/CupUIForm#11107.prefab";
        private const string CellPath = Folder + "/CupRankCell.prefab";
        private const string GeneralSprites = "Assets/Game/Sprites/General/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成Cup排行榜面板")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var cellPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CellPath);

            var root = new GameObject("CupUIForm#11107", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(1080, 1920);

            var form = root.AddComponent<CupUIForm>();

            // 遮罩
            RectTransform mask = CreateNode("Mask", rootRect, 1080, 1920, 0, 0);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.sizeDelta = Vector2.zero;
            var maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.color = new Color(0f, 0f, 0f, 0.98f);
            maskImage.raycastTarget = true;

            // 面板
            RectTransform panel = CreateNode("Panel", rootRect, 950, 1220, 0, 0);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = LoadSprite(GeneralSprites + "bg.png");
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;

            // 标题
            RectTransform banner = CreateNode("Banner", panel, 840, 180, 0, 560);
            var bannerImage = banner.gameObject.AddComponent<Image>();
            bannerImage.sprite = LoadSprite(GeneralSprites + "title.png");
            bannerImage.type = Image.Type.Simple;
            bannerImage.raycastTarget = false;
            TextMeshProUGUI titleTxt = CreateText("TitleTxt", banner, "Coffee's Cup", 62, Color.white, 0, 4, 780, 110);
            AddShadow(titleTxt, new Color(0.55f, 0.26f, 0.03f, 1f), new Vector2(2f, -3f));

            // 关闭
            RectTransform closeRect = CreateNode("CloseBtn", panel, 88, 88, 393, 548);
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.sprite = LoadSprite(GeneralSprites + "icon_close.png");
            closeImage.raycastTarget = true;
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImage;
            closeBtn.transition = Selectable.Transition.None;

            // 倒计时
            TextMeshProUGUI timeTxt = CreateText("TimeTxt", panel, "Ends in 2D 00H", 30,
                new Color(0.45f, 0.28f, 0.1f, 1f), 0, 430, 700, 50);

            // 列表
            RectTransform listRoot = CreateNode("ListRoot", panel, 880, 720, 0, 30);
            var scrollRect = listRoot.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = CreateNode("Viewport", listRoot, 880, 720, 0, 0);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateNode("Content", viewport, 880, 720, 0, 0);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            content.sizeDelta = new Vector2(0f, 720f);
            content.anchoredPosition = Vector2.zero;

            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;

            var loopList = listRoot.gameObject.AddComponent<LoopListBase>();
            var loopSo = new SerializedObject(loopList);
            loopSo.FindProperty("scrollRect").objectReferenceValue = scrollRect;
            loopSo.FindProperty("content").objectReferenceValue = content;
            loopSo.FindProperty("viewport").objectReferenceValue = viewport;
            loopSo.FindProperty("itemSize").floatValue = 120f;
            loopSo.FindProperty("bufferCount").intValue = 2;
            loopSo.ApplyModifiedPropertiesWithoutUndo();

            // 玩家自己一行
            RectTransform myRow = CreateNode("MyRow", panel, 880, 120, 0, -400);
            CupRankCell myCell = null;
            if (cellPrefabGo != null)
            {
                var myCellGo = (GameObject)PrefabUtility.InstantiatePrefab(cellPrefabGo, myRow);
                var myRect = (RectTransform)myCellGo.transform;
                myRect.anchorMin = myRect.anchorMax = new Vector2(0.5f, 0.5f);
                myRect.pivot = new Vector2(0.5f, 0.5f);
                myRect.sizeDelta = new Vector2(880, 120);
                myRect.anchoredPosition = Vector2.zero;
                myCell = myCellGo.GetComponent<CupRankCell>();
            }

            // 提示
            TextMeshProUGUI tipTxt = CreateText("TipTxt", panel, "Tap the chest to preview rank rewards", 24,
                new Color(0.55f, 0.36f, 0.16f, 1f), 0, -505, 780, 40);

            var so = new SerializedObject(form);
            so.FindProperty("loopList").objectReferenceValue = loopList;
            so.FindProperty("cellPrefab").objectReferenceValue = cellPrefabGo != null
                ? cellPrefabGo.GetComponent<LoopListItemBase>()
                : null;
            so.FindProperty("myCell").objectReferenceValue = myCell;
            so.FindProperty("timeTxt").objectReferenceValue = timeTxt;
            so.FindProperty("tipTxt").objectReferenceValue = tipTxt;
            so.FindProperty("closeBtn").objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CupUI] 面板已生成: {PrefabPath}");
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

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
