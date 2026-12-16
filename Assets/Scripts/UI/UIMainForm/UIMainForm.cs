//------------------------------------------------------------
// File : UIMainForm.cs
// Desc : 
//------------------------------------------------------------

using UnityEngine;
using Custom.Activity;
using Framework;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;

namespace CasualGame
{
    public class UIMainForm : UGuiForm
    {
        [FormerlySerializedAs("m_GameBtn")] [SerializeField]
        private Button mGameBtn;

        [FormerlySerializedAs("m_GameBtnText")] [SerializeField]
        private TextMeshProUGUI mGameBtnText;

        [FormerlySerializedAs("m_ActivityBar")] [SerializeField]
        private HomeActivityBar mActivityBar;

        [Tooltip("左上角头像")] [SerializeField] private Image mAvatar;
        [SerializeField] private Button mAvatarBtn;

        protected override void Awake()
        {
            base.Awake();
            mActivityBar?.Build(ActivityManager.Instance.GetShowEntryActivities());
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            mActivityBar.RefreshActivityBtn();
            mGameBtn.onClick.RemoveAllListeners();
            mGameBtn.onClick.AddListener(OnClick_GameBtn);
            mGameBtnText.text = LocalizationMgr.Instance.GetString("1") + " " + (ProxyManager.UserProxy.GameLevel + 1);

            RefreshAvatar();
            mAvatarBtn.onClick.RemoveAllListeners();
            mAvatarBtn.onClick.AddListener(OnClick_AvatarBtn);
        }

        public void RefreshAvatar()
        {
            AvatarCatalog catalog = AvatarCatalog.Instance;
            int avatarId = ProxyManager.UserProxy.userModel.userAvatar;
            Sprite sprite = catalog.GetAvatarSprite(avatarId) ?? catalog.GetAvatarSprite(catalog.DefaultAvatarId);
            mAvatar.sprite = sprite;
        }

        private void OnClick_GameBtn()
        {
            if (HomeTopBar.Playing) return;
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            // 头盔活动有奖励待领（或还有加头盔动画没播完）时先不开始游戏，把动画/奖励走完
            TopActivity top = ActivityManager.GetActivity<TopActivity>();
            if (top.HasPendingReward)
            {
                mActivityBar.PlayTopBarGain();
                return;
            }

            if (!EnergyManager.CanUseEnergy())
            {
                UGUIParams @params = UGUIParams.Create().AddValue("fromHome", true);
                UIMgr.Instance.OpenUIForm(UIFormType.GetLifeDialog, @params);
                return;
            }

            SceneHelper.LoadGameScene();
        }

        private void OnClick_AvatarBtn()
        {
            UIMgr.Instance.OpenUIForm(UIFormType.EditProfileForm);
            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
        }

        #region Test

        protected override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);
            if (Input.GetKeyDown(KeyCode.M))
            {
                ActivityManager.Instance.ResetAll();
            }
        }

        #endregion
    }
}