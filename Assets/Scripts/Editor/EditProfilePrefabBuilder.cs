#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.Editor
{
    /// <summary>
    /// 生成「编辑资料」相关资源：
    /// 1. Assets/Resources/Config/AvatarCatalog.asset（头像/徽章 + 解锁关卡）
    /// 2. ProfileAvatarCell 预制体
    /// 3. EditProfileForm 预制体（并登记 Addressables 地址）
    /// 4. 给 UIMainForm 左上角头像挂 Button、绑引用
    /// </summary>
    public static class EditProfilePrefabBuilder
    {
        private const string CellPrefabPath = "Assets/Game/Prefabs/EditProfileForm/ProfileAvatarCell.prefab";
        private const string FormPrefabPath = "Assets/Game/Prefabs/EditProfileForm/EditProfileForm#11109.prefab";
        private const string CatalogPath = "Assets/Resources/Config/AvatarCatalog.asset";
        private const string MainFormPath = "Assets/Game/Prefabs/UIMainForm/UIMainForm#10001.prefab";
        private const string FormAddress = "EditProfileForm#11109";
        private const string GroupName = "game_ui";

        private const string General = "Assets/Game/Sprites/General/";
        private const string CarSort = "Assets/Game/Sprites/CarSort/";
        private const string AvatarDir = "Assets/Game/Sprites/Avatar/";
        private const string FontPath = "Assets/RawAsset/Fonts/Main/BalooPaaji2-ExtraBold SDF.asset";

        private static TMP_FontAsset _font;

        [MenuItem("Tools/活动/生成编辑资料面板")]
        public static void Build()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            BuildCatalog();
            GameObject cellPrefab = BuildCellPrefab();
            BuildFormPrefab(cellPrefab);
            WireMainFormAvatar();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EditProfile] 编辑资料界面 / 头像配置已生成");
        }

        // ---------------------------------------------------------- 配置

        private static void BuildCatalog()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath) ?? "Assets/Resources/Config");

            var catalog = AssetDatabase.LoadAssetAtPath<AvatarCatalog>(CatalogPath);
            bool isNew = catalog == null;
            if (isNew) catalog = ScriptableObject.CreateInstance<AvatarCatalog>();

            // 头像：Assets/Game/Sprites/Avatar 下的圆形图标，靠后的按关卡解锁
            var avatarFiles = new (string file, int level)[]
            {
                ("set_01", 1), ("set_01_1", 1), ("set_04", 1), ("set_04_1", 1),
                ("set_05", 1), ("set_05_1", 1),
                ("set_06", 100), ("set_06_1", 100),
                ("set_07", 200), ("set_07_1", 200),
                ("set_08", 300), ("set_08_1", 300),
                ("set_09", 400), ("set_09_1", 400),
                ("set_10", 500), ("set_10_1", 500),
                ("set_11", 640), ("set_11_1", 640),
                ("set_12", 860), ("set_12_1", 860),
            };

            // 徽章暂时没有美术资源：列表留空，界面上会自动隐藏 Badge 页签
            var badgeFiles = System.Array.Empty<(string file, int level)>();

            var so = new SerializedObject(catalog);
            FillEntries(so.FindProperty("avatars"), AvatarDir, avatarFiles);
            FillEntries(so.FindProperty("badges"), AvatarDir, badgeFiles);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (isNew) AssetDatabase.CreateAsset(catalog, CatalogPath);
            EditorUtility.SetDirty(catalog);
        }

        private static void FillEntries(SerializedProperty list, string folder,
            (string file, int level)[] files)
        {
            list.arraySize = files.Length;
            for (int i = 0; i < files.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(folder + files[i].file + ".png");
                if (sprite == null) Debug.LogWarning($"[EditProfile] 找不到图片 {folder}{files[i].file}.png");

                element.FindPropertyRelative("id").intValue = i + 1;
                element.FindPropertyRelative("sprite").objectReferenceValue = sprite;
                element.FindPropertyRelative("unlockLevel").intValue = files[i].level;
            }
        }

        // ---------------------------------------------------------- 格子

        private static GameObject BuildCellPrefab()
        {
            var root = new GameObject("ProfileAvatarCell", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(200, 200);

            // 透明底图，纯粹用来接点击
            var hit = root.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            var button = root.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            // 头像本身就是圆形贴图，直接摆，不用裁切
            RectTransform icon = CreateNode("Icon", rootRect, 180, 180, 0, 0);
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.raycastTarget = false;

            // 未解锁：头像压暗 + 锁 + 关卡文字
            RectTransform lockRoot = CreateNode("LockRoot", rootRect, 180, 180, 0, 0);

            RectTransform lockIcon = CreateNode("LockIcon", lockRoot, 76, 76, 0, 20);
            var lockImage = lockIcon.gameObject.AddComponent<Image>();
            lockImage.sprite = LoadSprite(CarSort + "lock-icon.png");
            lockImage.raycastTarget = false;

            TextMeshProUGUI lockTxt = CreateText("LockTxt", lockRoot, "Level 1", 26, Color.white, 0, -50, 168, 38);
            AddShadow(lockTxt, new Color(0f, 0f, 0f, 0.85f), new Vector2(1.5f, -2f));

            // 选中：绿色圆环
            RectTransform selected = CreateNode("Selected", rootRect, 198, 198, 0, 0);
            var selectedImage = selected.gameObject.AddComponent<Image>();
            selectedImage.sprite = LoadSprite(CarSort + "main-screen-icon-progress-filler.png");
            selectedImage.raycastTarget = false;

            var cell = root.AddComponent<ProfileAvatarCell>();
            var so = new SerializedObject(cell);
            so.FindProperty("button").objectReferenceValue = button;
            so.FindProperty("icon").objectReferenceValue = iconImage;
            so.FindProperty("selected").objectReferenceValue = selected.gameObject;
            so.FindProperty("lockRoot").objectReferenceValue = lockRoot.gameObject;
            so.FindProperty("lockTxt").objectReferenceValue = lockTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(CellPrefabPath) ?? "Assets/Game/Prefabs/EditProfileForm");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CellPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------- 面板

        private static void BuildFormPrefab(GameObject cellPrefab)
        {
            var root = new GameObject("EditProfileForm", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(1080, 1920);

            var canvas = root.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            root.AddComponent<GraphicRaycaster>();

            var form = root.AddComponent<EditProfileForm>();

            // 全屏遮罩：点空白关闭由 ScaleDialog.OnInit 绑的 UGUIEventListener 处理，这里只放图
            RectTransform mask = CreateNode("Mask", rootRect, 1080, 1920, 0, 0);
            var maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.color = new Color(0f, 0f, 0f, 0.8f);
            maskImage.raycastTarget = true;

            // 主面板
            RectTransform panel = CreateNode("Panel", rootRect, 950, 1240, 0, -10);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = LoadSprite(General + "bg.png");
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = true;

            RectTransform banner = CreateNode("Banner", panel, 860, 190, 0, 585);
            var bannerImage = banner.gameObject.AddComponent<Image>();
            bannerImage.sprite = LoadSprite(General + "title.png");
            bannerImage.raycastTarget = false;
            TextMeshProUGUI titleTxt = CreateText("TitleTxt", banner, "Edit Profile", 62, Color.white, 0, 6, 780, 110);
            AddShadow(titleTxt, new Color(0.35f, 0.12f, 0.55f, 1f), new Vector2(2f, -3f));

            RectTransform closeRect = CreateNode("CloseBtn", panel, 92, 92, 424, 578);
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.sprite = LoadSprite(General + "icon_close.png");
            closeImage.raycastTarget = true;
            var closeBtn = closeRect.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeImage;
            closeBtn.transition = Selectable.Transition.None;

            // ---------------- 昵称行 ----------------
            RectTransform nameRow = CreateNode("NameRow", panel, 800, 130, 0, 420);
            var nameRowImage = nameRow.gameObject.AddComponent<Image>();
            nameRowImage.sprite = LoadSprite(CarSort + "panel-inner-background-cream.png");
            nameRowImage.type = Image.Type.Sliced;
            nameRowImage.raycastTarget = true;

            RectTransform preview = CreateNode("PreviewAvatar", nameRow, 112, 112, -322, 0);
            var previewImage = preview.gameObject.AddComponent<Image>();
            previewImage.raycastTarget = false;

            RectTransform inputRect = CreateNode("NameInput", nameRow, 560, 90, 20, 0);
            var input = inputRect.gameObject.AddComponent<TMP_InputField>();

            RectTransform textArea = CreateNode("TextArea", inputRect, 540, 76, 0, 0);
            textArea.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = CreateText("Placeholder", textArea, "Your name", 40,
                new Color(0.45f, 0.33f, 0.24f, 0.6f), 0, 0, 540, 76);
            placeholder.alignment = TextAlignmentOptions.Left;

            TextMeshProUGUI inputText = CreateText("Text", textArea, "", 40,
                new Color(0.33f, 0.2f, 0.1f, 1f), 0, 0, 540, 76);
            inputText.alignment = TextAlignmentOptions.Left;

            input.textViewport = textArea;
            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.targetGraphic = nameRowImage;
            input.pointSize = 40;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 12;

            RectTransform editIcon = CreateNode("EditIcon", nameRow, 62, 62, 342, 0);
            var editImage = editIcon.gameObject.AddComponent<Image>();
            editImage.sprite = LoadSprite(CarSort + "edit-button-icon.png");
            editImage.raycastTarget = false;

            // ---------------- 页签 + 列表 ----------------
            RectTransform inner = CreateNode("Inner", panel, 870, 850, 0, -60);
            var innerImage = inner.gameObject.AddComponent<Image>();
            innerImage.sprite = LoadSprite(CarSort + "panel-inner-background.png");
            innerImage.type = Image.Type.Sliced;
            innerImage.raycastTarget = false;

            Button avatarTab = CreateTab("AvatarTab", inner, -200, "Avatar", true, out Image avatarTabImg);
            Button badgeTab = CreateTab("BadgeTab", inner, 200, "Badge", false, out Image badgeTabImg);

            RectTransform scroll = CreateNode("Scroll", inner, 800, 690, 0, -103);
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 40f;

            RectTransform viewport = CreateNode("Viewport", scroll, 800, 690, 0, 0);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateNode("Content", viewport, 800, 690, 0, 0);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(200f, 200f);
            grid.spacing = new Vector2(24f, 24f);
            grid.padding = new RectOffset(0, 0, 8, 8);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;

            // ---------------- 保存 ----------------
            RectTransform saveRect = CreateNode("SaveBtn", panel, 380, 130, 0, -545);
            var saveImage = saveRect.gameObject.AddComponent<Image>();
            saveImage.sprite = LoadSprite(General + "btn_green_154.png");
            saveImage.type = Image.Type.Sliced;
            saveImage.raycastTarget = true;
            var saveBtn = saveRect.gameObject.AddComponent<Button>();
            saveBtn.targetGraphic = saveImage;
            saveBtn.transition = Selectable.Transition.None;

            TextMeshProUGUI saveTxt = CreateText("SaveTxt", saveRect, "Save", 52, Color.white, 0, 5, 360, 96);
            AddShadow(saveTxt, new Color(0.13f, 0.35f, 0.05f, 1f), new Vector2(2f, -3f));

            // ---------------- 格子对象池 ----------------
            RectTransform poolRect = CreateNode("CellPool", rootRect, 0, 0, 0, 0);
            var pool = poolRect.gameObject.AddComponent<AttachParentPrefabPool>();
            var poolSo = new SerializedObject(pool);
            SerializedProperty prefabList = poolSo.FindProperty("prefabGameObjectList");
            prefabList.arraySize = 1;
            prefabList.GetArrayElementAtIndex(0).objectReferenceValue = cellPrefab;
            poolSo.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- 引用 ----------------
            var so = new SerializedObject(form);
            so.FindProperty("closeBtn").objectReferenceValue = closeBtn;
            so.FindProperty("saveBtn").objectReferenceValue = saveBtn;
            so.FindProperty("avatarTabBtn").objectReferenceValue = avatarTab;
            so.FindProperty("badgeTabBtn").objectReferenceValue = badgeTab;
            so.FindProperty("avatarTabImg").objectReferenceValue = avatarTabImg;
            so.FindProperty("badgeTabImg").objectReferenceValue = badgeTabImg;
            so.FindProperty("tabOnSprite").objectReferenceValue = LoadSprite(General + "btn_yellow_154.png");
            so.FindProperty("tabOffSprite").objectReferenceValue = LoadSprite(General + "btn_blue_154.png");
            so.FindProperty("nameInput").objectReferenceValue = input;
            so.FindProperty("previewAvatar").objectReferenceValue = previewImage;
            so.FindProperty("content").objectReferenceValue = content;
            so.FindProperty("cellPool").objectReferenceValue = pool;
            so.FindProperty("showMask").boolValue = false;
            so.FindProperty("showCurrency").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(FormPrefabPath) ?? "Assets/Game/Prefabs/EditProfileForm");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, FormPrefabPath);
            Object.DestroyImmediate(root);

            RegisterAddressable(prefab);
        }

        /// <summary>页签按钮：选中/未选中只换底图。</summary>
        private static Button CreateTab(string name, Transform parent, float x, string label, bool selected,
            out Image bg)
        {
            RectTransform rect = CreateNode(name, parent, 390, 96, x, 305);
            bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = LoadSprite(General + (selected ? "btn_yellow_154.png" : "btn_blue_154.png"));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.None;

            TextMeshProUGUI txt = CreateText("Txt", rect, label, 44, Color.white, 0, 4, 360, 80);
            AddShadow(txt, new Color(0.25f, 0.12f, 0.4f, 1f), new Vector2(2f, -3f));
            return button;
        }

        // ---------------------------------------------------------- UIMainForm

        private static void WireMainFormAvatar()
        {
            if (!File.Exists(MainFormPath))
            {
                Debug.LogWarning($"[EditProfile] 找不到主界面预制体 {MainFormPath}");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(MainFormPath);
            try
            {
                var mainForm = root.GetComponent<UIMainForm>();
                Transform avatar = FindDeep(root.transform, "Avatar", 112f);
                if (mainForm == null || avatar == null)
                {
                    Debug.LogWarning("[EditProfile] 主界面里没找到 Avatar 节点，跳过绑定");
                    return;
                }

                var image = avatar.GetComponent<Image>();
                var button = avatar.GetComponent<Button>();
                if (button == null) button = avatar.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;

                var so = new SerializedObject(mainForm);
                so.FindProperty("mAvatar").objectReferenceValue = image;
                so.FindProperty("mAvatarBtn").objectReferenceValue = button;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, MainFormPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>按名字和尺寸找节点，避免写死层级路径。</summary>
        private static Transform FindDeep(Transform root, string name, float size)
        {
            foreach (Transform child in root)
            {
                if (child.name == name && child is RectTransform rect &&
                    Mathf.Approximately(rect.sizeDelta.x, size))
                {
                    return child;
                }

                Transform found = FindDeep(child, name, size);
                if (found != null) return found;
            }

            return null;
        }

        // ---------------------------------------------------------- Addressables

        private static void RegisterAddressable(GameObject prefab)
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogWarning("[EditProfile] 没有 Addressables 配置，预制体需要手动标地址");
                return;
            }

            AddressableAssetGroup group = settings.FindGroup(GroupName) ?? settings.DefaultGroup;
            string path = AssetDatabase.GetAssetPath(prefab);
            string guid = AssetDatabase.AssetPathToGUID(path);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = FormAddress;
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------- 工具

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
