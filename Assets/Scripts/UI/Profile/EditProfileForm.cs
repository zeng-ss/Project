using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class EditProfileForm : ScaleDialog
    {
        /// <summary>昵称长度上限</summary>
        private const int NameMaxLength = 12;

        [SerializeField] private Button closeBtn, saveBtn;

        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private Image previewAvatar;

        [SerializeField] private RectTransform content;
        [SerializeField] private AttachParentPrefabPool cellPool;

        private readonly List<ProfileAvatarCell> _cells = new();

        private int _avatarId;

        private static AvatarCatalog Catalog => AvatarCatalog.Instance;

        private static string DefaultName => "Player";

        protected override void Awake()
        {
            // 一定要先走 UGuiForm.Awake：Panel / CanvasGroup / Canvas 都是那里找的，
            // 不调它 ScaleDialog 的弹出动画会因为拿不到 Panel 直接跳过
            base.Awake();

            closeBtn.onClick.AddListener(Close);
            saveBtn.onClick.AddListener(OnSave);
            nameInput.characterLimit = NameMaxLength;
        }

        /// <summary>点遮罩关闭（ScaleDialog.OnInit 已经绑好 Mask 的点击）。</summary>
        public override void OnClickMask(GameObject obj) => Close();

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            _avatarId = ProxyManager.UserProxy.userModel.userAvatar;
            if (Catalog != null && Catalog.GetAvatar(_avatarId) == null) _avatarId = Catalog.DefaultAvatarId;

            string userName = ProxyManager.UserProxy.userModel.userName;
            nameInput.text = string.IsNullOrEmpty(userName) ? DefaultName : userName;

            RefreshPreview();
            RebuildGrid();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);
            ClearCells();
        }

        // ---------------- 页签 ----------------

        private void RefreshPreview()
        {
            Sprite sprite = Catalog?.GetAvatarSprite(_avatarId);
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

            IReadOnlyList<AvatarCatalog.Entry> entries = Catalog.Avatars;
            int level = ProxyManager.UserProxy.GameLevel;
            int currentId = _avatarId;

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
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            _avatarId = id;
            foreach (ProfileAvatarCell cell in _cells) cell.SetSelected(cell.Id == id);
            RefreshPreview();
        }

        // ---------------- 保存 ----------------

        private void OnSave()
        {
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            string userName = nameInput.text?.Trim();
            if (string.IsNullOrEmpty(userName)) userName = DefaultName;

            ProxyManager.UserProxy.userModel.userAvatar = _avatarId;
            ProxyManager.UserProxy.userModel.userName = userName;
            ProxyManager.UserProxy.SaveImmediately();

            // 主界面左上角的头像跟着换
            UIMainForm mainForm = FindAnyObjectByType<UIMainForm>();
            if (mainForm != null) mainForm.RefreshAvatar();
            Close();
        }
    }
}
