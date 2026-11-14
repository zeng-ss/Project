using Custom.Activity;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 档位数据来自 tbpiggybank.json（DRPiggyBank）。
    /// </summary>
    public class PiggyBankForm : ScaleDialog
    {
        [SerializeField] private RectTransform mProgressFill;
        [SerializeField] private TextMeshProUGUI mProgressTxt, mDescTxt;
        [SerializeField] private Spine.Unity.SkeletonGraphic mPigSpine;
        [SerializeField] private Button mClaimBtn, mCloseBtn;
        private const int MaxFillSizeX = 548;

        private static PiggyBankActivity Piggy => ActivityManager.GetActivity<PiggyBankActivity>();

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            mCloseBtn.onClick.RemoveAllListeners();
            mCloseBtn.onClick.AddListener(Close);
            mClaimBtn.onClick.RemoveAllListeners();
            mClaimBtn.onClick.AddListener(OnClickClaim);
            Refresh();
        }

        private void OnClickClaim()
        {
            if (Piggy == null) return;

            int amount = Piggy.Claim();
            if (amount <= 0) return;

            ItemData itemData = new ItemData((int)ItemType.Coin, amount);
            EffectManager.PlayFlyEffect(itemData, mClaimBtn.transform.position,
                EffectManager.GetFlyEndPosition((int)ItemType.Coin),
                () => ProxyManager.UserProxy.NotifyCurrency((int)ItemType.Coin));

            Refresh();
        }

        private void Refresh()
        {
            if (Piggy == null) return;
            int cur = Piggy.CurrentCoinNum;
            int cap = Piggy.Capacity;
            if (cap <= 0)
            {
                Debug.LogError("有问题");
                return;
            }

            int tier = Piggy.TierIndex;
            int tierCount = Piggy.TierCount;
            mProgressTxt.text = $"{cur}/{cap}";

            mProgressFill.DOKill();
            mProgressFill
                .DOSizeDelta(new Vector2((float)cur / cap * MaxFillSizeX, mProgressFill.anchoredPosition.y), 0.45f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            bool canClaim = Piggy.CanClaim;
            mClaimBtn.gameObject.SetActive(canClaim);
            mDescTxt.text = canClaim
                ? $"Coin Bank is full!\nClaim {cur} coins now."
                : $"Stage {tier} / {tierCount}\nFill the Coin Bank to claim.";

            PlayPigState();
        }

        /// <summary>套用图集自带材质，避免使用默认 UI 材质导致发白/脏边。</summary>
        private static void ApplyAtlasMaterial(Spine.Unity.SkeletonGraphic graphic)
        {
            if (graphic == null || graphic.skeletonDataAsset == null) return;

            var data = graphic.skeletonDataAsset;
            if (data.atlasAssets == null || data.atlasAssets.Length == 0) return;

            var atlas = data.atlasAssets[0];
            if (atlas == null) return;

            var e = atlas.Materials.GetEnumerator();
            if (!e.MoveNext() || e.Current == null) return;

            graphic.material = e.Current;
        }

        private void PlayPigState()
        {
            mPigSpine.AnimationState.ClearTracks();
            mPigSpine.Skeleton.SetToSetupPose();
            mPigSpine.AnimationState.SetAnimation(0, "Idle", true);
            ApplyAtlasMaterial(mPigSpine);
        }
    }
}