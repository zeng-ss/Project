using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>头像 / 徽章格子：选中高亮、未解锁的锁和关卡要求。跟着面板的 AttachParentPrefabPool 复用。</summary>
    public class ProfileAvatarCell : AttachPoolPrefabBase
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject selected, lockRoot;
        [SerializeField] private TMP_Text lockTxt;

        public int Id { get; private set; }

        public bool Unlocked { get; private set; }

        private Action<int> _onClick;

        private void Awake() => button.onClick.AddListener(() => _onClick?.Invoke(Id));

        public override void Spawn() => gameObject.SetActive(true);

        public override void DeSpawn() => gameObject.SetActive(false);

        public void SetData(AvatarCatalog.Entry entry, int playerLevel, bool isSelected, Action<int> onClick)
        {
            Id = entry.id;
            Unlocked = entry.IsUnlocked(playerLevel);
            _onClick = onClick;

            icon.sprite = entry.sprite;
            icon.enabled = entry.sprite != null;
            // 圆形头像没法用遮罩压暗，直接把贴图染暗（透明区域不受影响）
            icon.color = Unlocked ? Color.white : LockedTint;
            SetSelected(isSelected);
            lockRoot.SetActive(!Unlocked);
            if (!Unlocked) lockTxt.text = $"Level {entry.unlockLevel}";
            button.interactable = Unlocked;
        }

        /// <summary>未解锁时头像的染色。</summary>
        private static readonly Color LockedTint = new(0.35f, 0.35f, 0.35f, 1f);

        public void SetSelected(bool value) => selected.SetActive(value && Unlocked);
    }
}
