using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 编辑资料面板：改昵称、选头像。走 UIForm 配置表（11109），
    /// 继承 ScaleDialog：弹窗缩放/淡入动画由基类在 OnOpen 里播。
    /// </summary>
    public class EditProfileForm : ScaleDialog
    {
        /// <summary>昵称长度上限</summary>
        private const int NameMaxLength = 12;

        [SerializeField] private Button closeBtn, saveBtn, avatarTabBtn, badgeTabBtn;
        [SerializeField] private Image avatarTabImg, badgeTabImg;
        [SerializeField] private Sprite tabOnSprite, tabOffSprite;

        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Image previewAvatar;

        [SerializeField] private RectTransform content;
        [SerializeField] private AttachParentPrefabPool cellPool;

        private readonly List<ProfileAvatarCell> _cells = new();

        private bool _showBadges;
        private int _avatarId;
        private int _badgeId;

        private static AvatarCatalog Catalog => AvatarCatalog.Instance;

        private static string DefaultName => "Player";

        protected override void Awake()
        {
            // 一定要先走 UGuiForm.Awake：Panel / CanvasGroup / Canvas 都是那里找的，
            // 不调它 ScaleDialog 的弹出动画会因为拿不到 Panel 直接跳过
            base.Awake();

            closeBtn.onClick.AddListener(Close);
            saveBtn.onClick.AddListener(OnSave);
            avatarTabBtn.onClick.AddListener(() => SwitchTab(false));
            badgeTabBtn.onClick.AddListener(() => SwitchTab(true));
            nameInput.characterLimit = NameMaxLength;
        }

        /// <summary>点遮罩关闭（ScaleDialog.OnInit 已经绑好 Mask 的点击）。</summary>
        public override void OnClickMask(GameObject obj) => Close();

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            _avatarId = ProxyManager.UserProxy.userModel.userAvatar;
            if (Catalog != null && Catalog.GetAvatar(_avatarId) == null) _avatarId = Catalog.DefaultAvatarId;
            _badgeId = ProxyManager.UserProxy.userModel.userBadge;

            string userName = ProxyManager.UserProxy.userModel.userName;
            nameInput.text = string.IsNullOrEmpty(userName) ? DefaultName : userName;

            // 徽章还没有美术资源：列表空就把页签藏掉，只留头像
            bool hasBadges = Catalog != null && Catalog.Badges.Count > 0;
            badgeTabBtn.gameObject.SetActive(hasBadges);
            var avatarTabRect = (RectTransform)avatarTabBtn.transform;
            avatarTabRect.anchoredPosition = new Vector2(hasBadges ? -200f : 0f, avatarTabRect.anchoredPosition.y);

            SwitchTab(false);
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);
            ClearCells();
        }

        // ---------------- 页签 ----------------

        private void SwitchTab(bool showBadges)
        {
            _showBadges = showBadges;
            avatarTabImg.sprite = showBadges ? tabOffSprite : tabOnSprite;
            badgeTabImg.sprite = showBadges ? tabOnSprite : tabOffSprite;
            RefreshPreview();
            RebuildGrid();
        }

        private void RefreshPreview()
        {
            Sprite sprite = _showBadges ? Catalog?.GetBadgeSprite(_badgeId) : Catalog?.GetAvatarSprite(_avatarId);
            previewAvatar.sprite = sprite;
            previewAvatar.enabled = sprite != null;
        }

        // ---------------- 列表（对象池） ----------------

        private void RebuildGrid()
        {
            ClearCells();

            if (Catalog == null)
            {
                Debug.LogError("[EditProfile] 找不到 AvatarCatalog（Assets/Resources/Config/AvatarCatalog.asset）");
                return;
            }

            IReadOnlyList<AvatarCatalog.Entry> entries = _showBadges ? Catalog.Badges : Catalog.Avatars;
            int level = ProxyManager.UserProxy.GameLevel;
            int currentId = _showBadges ? _badgeId : _avatarId;

            foreach (AvatarCatalog.Entry entry in entries)
            {
                ProfileAvatarCell cell = cellPool.Spawn<ProfileAvatarCell>(0, content);
                cell.SetData(entry, level, entry.id == currentId, OnPick);
                _cells.Add(cell);
            }
        }

        private void ClearCells()
        {
            foreach (ProfileAvatarCell cell in _cells) cellPool.DeSpawn(cell);
            _cells.Clear();
        }

        private void OnPick(int id)
        {
            if (_showBadges) _badgeId = id;
            else _avatarId = id;

            // 选中框只跟着当前页签走
            foreach (ProfileAvatarCell cell in _cells) cell.SetSelected(cell.Id == id);
            RefreshPreview();
        }

        // ---------------- 保存 ----------------

        private void OnSave()
        {
            string userName = nameInput.text?.Trim();
            if (string.IsNullOrEmpty(userName)) userName = DefaultName;

            ProxyManager.UserProxy.userModel.userAvatar = _avatarId;
            ProxyManager.UserProxy.userModel.userBadge = _badgeId;
            ProxyManager.UserProxy.userModel.userName = userName;
            ProxyManager.UserProxy.SaveImmediately();

            // 主界面左上角的头像跟着换
            UIMainForm mainForm = FindAnyObjectByType<UIMainForm>();
            if (mainForm != null) mainForm.RefreshAvatar();
            Close();
        }
    }
}
