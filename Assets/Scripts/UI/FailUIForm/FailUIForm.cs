//------------------------------------------------------------
// File : FailUIForm.cs
// Desc : 通关失败面板
//------------------------------------------------------------

using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame.CoffeeAway
{
    public class FailUIForm : ScaleDialog
    {
        [SerializeField] private Button m_RestartBtn;
        [SerializeField] private Image m_Icon; // 体力图标：无限体力时换成 life_infinity
        [SerializeField] private FailUIPeekListener m_PeekListener;
        private const float PeekFadeDuration = 0.2f;

        private bool m_IsPeeking;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            BindPeekMask();
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);
            // m_BackBtn.onClick.RemoveAllListeners();
            // m_BackBtn.onClick.AddListener(BackToRevice);
            PlaySoundManager.Instance.PlaySound(Constant.Audio.LevelFail);

            // 本关失败固定扣 1 点体力（前 12 关免费 / 无限体力时 UseEnergy 内部自己跳过）
            EnergyManager.UseEnergy(1);

            RefreshEnergyIcon();
            // 顶部横条活动：失败清空连赢倍率
            TopActivityRecorder.RecordLose();

            m_RestartBtn.onClick.RemoveAllListeners();
            m_RestartBtn.onClick.AddListener(RestartGame);


            //m_BackBtn.gameObject.SetActive(false);
            // if (ProxyManager.UserProxy.GameLevel < 3)
            // {
            //     m_BackBtn.gameObject.SetActive(false);
            // }
            // else
            // {
            //     m_BackBtn.gameObject.SetActive(true);
            // }
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            EndPeek();
            base.OnClose(isShutdown, userData);
        }

        // 无限体力期间失败面板的体力图标换成无限图标
        private void RefreshEnergyIcon()
        {
            if (!EnergyManager.IsUnlimitedTime())
            {
                AtlasLoader.LoadSprite(m_Icon, new ItemData((int)ItemType.Energy).GetSpritePath());
                return;
            }

            AtlasLoader.LoadSprite(m_Icon, EnergyManager.UnlimitedBigIconPath);
        }

        private void BindPeekMask()
        {
            m_PeekListener.onPeekBegin = BeginPeek;
            m_PeekListener.onPeekEnd = EndPeek;
        }

        private void BeginPeek()
        {
            if (m_IsPeeking || !UIAnimationFinish)
                return;

            m_IsPeeking = true;

            if (MCanvasGroup != null)
            {
                MCanvasGroup.DOKill();
                MCanvasGroup.interactable = false;
                MCanvasGroup.blocksRaycasts = false;
                MCanvasGroup.DOFade(0f, PeekFadeDuration);
            }

            UGuiScreenMaskHelper.SetPeekSuppressed(true);
        }

        private void EndPeek()
        {
            if (!m_IsPeeking)
                return;

            m_IsPeeking = false;
            UGuiScreenMaskHelper.SetPeekSuppressed(false);

            if (MCanvasGroup != null)
            {
                MCanvasGroup.DOKill();
                MCanvasGroup.interactable = true;
                MCanvasGroup.blocksRaycasts = true;
                MCanvasGroup.DOFade(1f, PeekFadeDuration);
            }
        }

        private void RestartGame()
        {
            // 失败时已经扣过体力，这里重开不再扣一次
            if (EnergyManager.CanUseEnergy())
            {
                TransitionForm.StartOpen(() =>
                {
                    Close();
                    return CoffeeAwayGame.Instance.Restart();
                });
                return;
            }

            UGUIParams @params = UGUIParams.Create().AddValue("fromHome", false);
            Framework.UIMgr.Instance.OpenUIForm(UIFormType.GetLifeDialog, @params);
            Close();
        }
    }
}