using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 存钱罐界面：显示当前存量/上限，提供两个购买档位直接拿走金币。
    /// 档位数据来自 tbpiggybank.json（DRPiggyBank）。
    /// </summary>
    public class PiggyBankForm : ScaleDialog
    {
        [SerializeField] private Image mProgressFill;
        [SerializeField] private TextMeshProUGUI mProgressTxt, mDescTxt, mOffer1Txt, mOffer2Txt;
        [SerializeField] private RectTransform mIllustration, mCoinFx;
        [SerializeField] private Button mOffer1, mOffer2, mCloseBtn;

        private Tween _mBreathTween;
        private Vector2[] _mCoinBasePos;

        private static PiggyBankActivity Piggy => ActivityManager.GetActivity<PiggyBankActivity>();

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            mCloseBtn.onClick.RemoveAllListeners();
            mCloseBtn.onClick.AddListener(Close);

            mDescTxt.text = "Grab the Coin Bank at a great price\nto get these coins immediately!";

            BindOffer(mOffer1, mOffer1Txt, 1);
            BindOffer(mOffer2, mOffer2Txt, 2);

            Refresh();
            PlayFx();
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);
            _mBreathTween?.Kill();
            if (mCoinFx != null)
            {
                foreach (Transform coin in mCoinFx) coin.DOKill();
            }
        }

        private void BindOffer(Button btn, TextMeshProUGUI txt, int id)
        {
            DRPiggyBank dr = Framework.GameRoot.Config.GetTable<DRPiggyBank>().GetDataById(id);
            if (dr == null)
            {
                btn.gameObject.SetActive(false);
                return;
            }

            btn.gameObject.SetActive(true);
            txt.text = dr.CoinNum.ToString();
            int coinNum = dr.CoinNum;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnClickOffer(coinNum));
        }

        private void OnClickOffer(int coinNum)
        {
            if (Piggy == null || !Piggy.Purchase(coinNum)) return;

            UIManager.Toast($"+{coinNum}");
            ProxyManager.UserProxy.NotifyCurrency((int)ItemType.Coin);

            Refresh();
            Close();
        }

        private void Refresh()
        {
            int cur = Piggy?.CurrentCoinNum ?? 0;
            int cap = Piggy?.Capacity ?? 1;
            if (cap <= 0) cap = 1;

            mProgressTxt.text = $"{cur}/{cap}";

            mProgressFill.DOKill();
            mProgressFill
                .DOFillAmount(Mathf.Clamp01((float)cur / cap), 0.45f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);
        }

        /// <summary>中间展示区动画：插图呼吸 + 金币上下浮动（错开相位）。</summary>
        private void PlayFx()
        {
            _mBreathTween?.Kill();
            mIllustration.localScale = Vector3.one;
            _mBreathTween = mIllustration
                .DOScale(1.035f, 1.1f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);

            int i = 0;
            foreach (Transform coin in mCoinFx)
            {
                coin.DOKill();
                float phase = i * 0.18f + Random.Range(0f, 0.12f);
                coin.localScale = Vector3.one;

                coin.DOLocalMoveY(coin.localPosition.y + Random.Range(38f, 64f), Random.Range(1.1f, 1.6f))
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetDelay(phase)
                    .SetUpdate(true);

                coin.DORotate(new Vector3(0f, 0f, Random.Range(-18f, 18f)), Random.Range(1.4f, 2f))
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetDelay(phase)
                    .SetUpdate(true);

                i++;
            }
        }
    }
}