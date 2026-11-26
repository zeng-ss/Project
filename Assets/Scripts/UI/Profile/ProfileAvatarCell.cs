using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class ProfileAvatarCell : AttachPoolPrefabBase
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject selected, lockRoot;
        [SerializeField] private TMP_Text lockTxt;

        public int Id { get; private set; }
        private int UnlockLevel { get; set; }
        private bool Unlocked { get; set; }

        private Action<int> _onClick;

        public void SetData(AvatarCatalog.Entry entry, int playerLevel, bool isSelected, Action<int> onClick)
        {
            Id = entry.id;
            UnlockLevel = entry.unlockLevel;
            Unlocked = entry.IsUnlocked(playerLevel);
            _onClick = onClick;

            icon.sprite = entry.sprite;
            // 圆形头像没法用遮罩压暗，直接把贴图染暗（透明区域不受影响）
            icon.color = Unlocked ? Color.white : LockedTint;
            SetSelected(isSelected);
            lockRoot.SetActive(!Unlocked);
            if (!Unlocked) lockTxt.text = $"Level {entry.unlockLevel}";
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Button_Click);
        }

        private void Button_Click()
        {
            if (Unlocked)
            {
                _onClick?.Invoke(Id);
            }
            else
            {
                Framework.UIMgr.Instance.OpenUIForm(UIFormType.GlobalToast,
                    UGUIParams.Create().AddValue("Toast", $"Unlock this avatar at Level {UnlockLevel}!"));
            }
        }

        /// 未解锁时头像的染色
        private static readonly Color LockedTint = new(0.35f, 0.35f, 0.35f, 1f);

        public void SetSelected(bool value) => selected.SetActive(value && Unlocked);
    }
}