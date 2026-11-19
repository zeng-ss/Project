#if UNITY_EDITOR
using System.IO;
using Spine.Unity;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成顶部横条活动的面板（TopActivityForm#11108）和阶段行（TopActivityStageCell）。
    /// 面板上方是 TeamBattle 的 Spine 背景（直接引用，不走 Addressables），
    /// 下面是 ScrollView + 无限循环列表，一行 = 左竖条阶段圆 + 右边奖励卡片。
    /// </summary>
    public static class TopActivityFormPrefabBuilder
    {
        private const string Folder = "Assets/Game/Prefabs/TopActivityForm";
        private const string FormPath = Folder + "/TopActivityForm#11108.prefab";
        private const string CellPath = Folder + "/TopActivityStageCell.prefab";

        private const string ActivityRes = "Assets/Resources/Activity/";
        private const string GeneralSprites = "Assets/Game/Sprites/General/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";
        private const string SpinePath = "Assets/RawAsset/Spine/TopActivity/Spine_UI_TeamBattle_SkeletonData.asset";

        private const float CellHeight = 150f;
        private const float ListHeight = 720f;

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成顶部横条活动面板")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            BuildCell();
            BuildForm();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TopActivity] 面板已生成: {FormPath}");
        }

        // ---------------- 阶段行 ----------------

        private static void BuildCell()
        {
            var root = new GameObject("TopActivityStageCell", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(880f, CellHeight);
            // 列表项由 LoopList 按「从内容顶部往下」摆，锚点/轴心都要在顶部
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);

            // 左侧竖线
            RectTransform line = CreateNode("Line", rootRect, 10f, CellHeight, -390f, 0f);
            var lineImage = line.gameObject.AddComponent<Image>();
            lineImage.color = new Color(0.95f, 0.78f, 0.33f, 1f);
            lineImage.raycastTarget = false;

            // 阶段圆
            RectTransform circle = CreateNode("Circle", rootRect, 84f, 84f, -390f, 0f);
            var circleImage = circle.gameObject.AddComponent<Image>();
            circleImage.sprite = LoadSprite(ActivityRes + "top_circle_blue.png");
            circleImage.raycastTarget = false;
            TextMeshProUGUI stageTxt = CreateText("StageTxt", circle, "1", 42, Color.white, 0f, 2f, 84f, 60f);
            AddOutline(stageTxt, new Color(0.08f, 0.16f, 0.34f, 1f), new Vector2(1.5f, -1.5f));

            // 奖励卡片
            RectTransform card = CreateNode("Card", rootRect, 720f, 132f, 60f, 0f);
            var cardImage = card.gameObject.AddComponent<Image>();
            cardImage.sprite = LoadSprite(ActivityRes + "reward_preview_bg.png");
            cardImage.type = Image.Type.Sliced;
            cardImage.raycastTarget = false;

            RectTransform reward = CreateNode("RewardCell", card, 400f, 132f, -70f, 0f);
            var rewardCell = reward.gameObject.AddComponent<RewardCell>();

            RectTransform icon = CreateNode("Icon", reward, 92f, 92f, -40f, 0f);
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.preserveAspect = true;

            RectTransform spine = CreateNode("Spine", reward, 100f, 100f, -40f, 0f);
            spine.localScale = Vector3.one * 0.3f;
            var skeleton = spine.gameObject.AddComponent<SkeletonGraphic>();

            TextMeshProUGUI count = CreateText("Count", reward, "x1", 34, new Color(0.42f, 0.26f, 0.1f, 1f), 95f, 0f,
                170f, 46f);

            var rewardSo = new SerializedObject(rewardCell);
            rewardSo.FindProperty("mIcon").objectReferenceValue = iconImage;
            rewardSo.FindProperty("mCount").objectReferenceValue = count;
            rewardSo.FindProperty("treasureGraphic").objectReferenceValue = skeleton;
            rewardSo.ApplyModifiedPropertiesWithoutUndo();

            // 锁 / 勾
            RectTransform lockRect = CreateNode("Lock", card, 52f, 60f, 300f, 0f);
            var lockImage = lockRect.gameObject.AddComponent<Image>();
            lockImage.sprite = LoadSprite(ActivityRes + "top_lock.png");
            lockImage.preserveAspect = true;
            lockImage.raycastTarget = false;

            RectTransform checkRect = CreateNode("Check", card, 96f, 96f, -40f, 0f);
            var checkImage = checkRect.gameObject.AddComponent<Image>();
            checkImage.sprite = LoadSprite(ActivityRes + "top_check.png");
            checkImage.preserveAspect = true;
            checkImage.raycastTarget = false;

            var cell = root.AddComponent<TopActivityStageCell>();
            var so = new SerializedObject(cell);
            so.FindProperty("stageTxt").objectReferenceValue = stageTxt;
            so.FindProperty("circle").objectReferenceValue = circleImage;
            so.FindProperty("card").objectReferenceValue = cardImage;
            so.FindProperty("rewardCell").objectReferenceValue = rewardCell;
            so.FindProperty("lockGo").objectReferenceValue = lockRect.gameObject;
            so.FindProperty("checkGo").objectReferenceValue = checkRect.gameObject;
            so.FindProperty("circleLocked").objectReferenceValue = LoadSprite(ActivityRes + "top_circle_blue.png");
            so.FindProperty("circleCurrent").objectReferenceValue = LoadSprite(ActivityRes + "top_circle_green.png");
            so.FindProperty("circleDone").objectReferenceValue = LoadSprite(ActivityRes + "top_circle_green.png");
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, CellPath);
            Object.DestroyImmediate(root);
        }

        // ---------------- 面板 ----------------

        private static void BuildForm()
        {
            var cellPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CellPath);

            var root = new GameObject("TopActivityForm#11108", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = new Vector2(1080f, 1920f);

            var form = root.AddComponent<TopActivityForm>();

            RectTransform mask = CreateNode("Mask", rootRect, 1080f, 1920f, 0f, 0f);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.sizeDelta = Vector2.zero;
            var maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.color = new Color(0f, 0f, 0f, 0.75f);
            maskImage.raycastTarget = true;

            RectTransform panel = CreateNode("Panel", rootRect, 940f, 1560f, 0f, 0f);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = LoadSprite(ActivityRes + "top_panel_bg.png");
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;

            // 背景 Spine（直接引用，不进 Addressables）
            RectTransform spineRect = CreateNode("BgSpine", panel, 937f, 810f, 0f, 375f);
            spineRect.localScale = Vector3.one * 0.92f;
            var spine = spineRect.gameObject.AddComponent<SkeletonGraphic>();
            spine.skeletonDataAsset = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(SpinePath);
            spine.raycastTarget = false;

            TextMeshProUGUI title = CreateText("TitleTxt", panel, "DRIVE-IN CINEMA", 56, new Color(1f, 0.9f, 0.55f, 1f),
                0f, 320f, 800f, 80f);
            AddOutline(title, new Color(0.18f, 0.08f, 0.02f, 1f), new Vector2(2f, -3f));

            TextMeshProUGUI time = CreateText("TimeTxt", panel, "Ends in 1D 20H", 30, new Color(1f, 0.92f, 0.7f, 1f),
                0f, 262f, 800f, 44f);

            // 进度条
            RectTransform bar = CreateNode("Bar", panel, 720f, 86f, 20f, 196f);
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.sprite = LoadSprite(ActivityRes + "top_bar_bg.png");
            barImage.type = Image.Type.Sliced;
            barImage.raycastTarget = false;
            bar.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            RectTransform fillRect = CreateNode("Fill", bar, 680f, 66f, 0f, 0f);
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(10f, 0f);
            var fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = LoadSprite(ActivityRes + "top_bar_fill.png");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            TextMeshProUGUI progress = CreateText("ProgressTxt", bar, "0/20", 38, Color.white, 60f, 0f, 660f, 60f);
            AddOutline(progress, new Color(0.06f, 0.1f, 0.22f, 1f), new Vector2(2f, -2f));

            RectTransform helmet = CreateNode("Helmet", panel, 84f, 84f, -400f, 196f);
            var helmetImage = helmet.gameObject.AddComponent<Image>();
            helmetImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Sprites/Item/Side_Top.png");
            helmetImage.preserveAspect = true;
            helmetImage.raycastTarget = false;

            // 倍率条 x1/x5/x10/x50/x100
            var slots = new TMP_Text[5];
            string[] slotTexts = { "x1", "x5", "x10", "x50", "x100" };
            for (int i = 0; i < slotTexts.Length; i++)
            {
                RectTransform slotRect = CreateNode($"Multiplier{i}", panel, 130f, 58f, -280f + i * 140f, 130f);
                var slotImage = slotRect.gameObject.AddComponent<Image>();
                slotImage.sprite = LoadSprite(ActivityRes + "top_bar_bg.png");
                slotImage.type = Image.Type.Sliced;
                slotImage.raycastTarget = false;
                slots[i] = CreateText("Txt", slotRect, slotTexts[i], 28, new Color(1f, 0.92f, 0.55f, 1f), 0f, 0f, 130f, 58f);
                AddOutline(slots[i], new Color(0.06f, 0.1f, 0.22f, 1f), new Vector2(1.5f, -1.5f));
            }

            TextMeshProUGUI streak = CreateText("StreakTxt", panel, "Win streak 0   x1", 28,
                new Color(1f, 0.88f, 0.6f, 1f), 0f, 78f, 860f, 40f);

            // 阶段列表：ScrollView + 无限循环
            RectTransform listRoot = CreateNode("ListRoot", panel, 900f, ListHeight, 0f, -330f);
            var scrollRect = listRoot.gameObject.AddComponent<ScrollRect>();

            RectTransform viewport = CreateNode("Viewport", listRoot, 900f, ListHeight, 0f, 0f);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateNode("Content", viewport, 900f, ListHeight, 0f, 0f);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, ListHeight);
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
            loopSo.FindProperty("itemSize").floatValue = CellHeight;
            loopSo.FindProperty("bufferCount").intValue = 2;
            loopSo.ApplyModifiedPropertiesWithoutUndo();

            // 关闭
            RectTransform closeRect = CreateNode("CloseBtn", panel, 92f, 92f, 402f, 720f);
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.sprite = LoadSprite(GeneralSprites + "icon_close.png");
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImage;
            closeBtn.transition = Selectable.Transition.None;

            var so = new SerializedObject(form);
            so.FindProperty("bgSpine").objectReferenceValue = spine;
            so.FindProperty("timeTxt").objectReferenceValue = time;
            so.FindProperty("progressTxt").objectReferenceValue = progress;
            so.FindProperty("progressFill").objectReferenceValue = fill;
            so.FindProperty("streakTxt").objectReferenceValue = streak;
            so.FindProperty("loopList").objectReferenceValue = loopList;
            so.FindProperty("cellPrefab").objectReferenceValue = cellPrefabGo != null
                ? cellPrefabGo.GetComponent<LoopListItemBase>()
                : null;
            so.FindProperty("closeBtn").objectReferenceValue = closeBtn;

            var slotsProp = so.FindProperty("multiplierSlots");
            slotsProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Folder);
            PrefabUtility.SaveAsPrefabAsset(root, FormPath);
            Object.DestroyImmediate(root);
        }

        // ---------------- 工具 ----------------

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

        private static Sprite LoadSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif
