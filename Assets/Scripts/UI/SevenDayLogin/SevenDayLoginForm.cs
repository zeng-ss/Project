using System.Collections.Generic;
using System.Linq;
using Custom.Activity;
using Cysharp.Threading.Tasks;
using Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class SevenDayLoginForm : ActivityUIFormBase<SevenDayLoginActivity>
    {
        [Header("动态奖励格")] [SerializeField] private RectTransform content;
        private List<SevenDayLoginCellBase> _dayCells = new();
        private SevenDayLoginDay7 _day7;

        [Header("按钮与文本")] [SerializeField] private Button closeBtn;
        [SerializeField] private Button claimBtn;
        [SerializeField] private TMP_Text claimTxt;
        [SerializeField] private TMP_Text descTxt;

        // Addressables 地址 = 预制体文件名
        private const string CellPrefab = "Day1";
        private const string Day7Prefab = "Day7";


        private bool _building;

        /// <summary>活动面板只允许点右上角关闭按钮，点遮罩不关闭（保持和存钱罐一致）。</summary>
        public override void OnClickMask(GameObject obj)
        {
        }

        protected override void OnOpen(object userData)
        {
            base.OnOpen(userData);

            BindBtn(closeBtn);
            claimBtn.onClick.RemoveAllListeners();
            claimBtn.onClick.AddListener(OnClickClaim);
            claimBtn.gameObject.SetActive(false);

            BuildCells().Forget();
        }

        /// <summary>第一次打开时生成 Day1×6 + Day7，之后再打开只刷新数据。</summary>
        private async UniTaskVoid BuildCells()
        {
            if (_building) return;

            if (_dayCells.Count == 0)
            {
                _building = true;
                GameObject cellPrefab =
                    await GameRoot.Res.LoadAsset<GameObject>(CellPrefab, CancellationTokenSource.Token);
                GameObject day7Prefab =
                    await GameRoot.Res.LoadAsset<GameObject>(Day7Prefab, CancellationTokenSource.Token);
                _building = false;

                if (cellPrefab == null || day7Prefab == null)
                {
                    Debug.LogError($"[SevenDayLogin] 奖励格预制体加载失败: {CellPrefab} / {Day7Prefab}");
                    return;
                }

                for (int day = 1; day <= 6; day++)
                {
                    GameObject go = Instantiate(cellPrefab, content, false);
                    go.name = $"Day{day}";
                    var cell = go.GetComponent<SevenDayLoginCell>();
                    cell.Setup(day, AtlasLoader);
                    _dayCells.Add(cell);
                }

                GameObject day7Go = Instantiate(day7Prefab, content, false);
                day7Go.name = "Day7";
                _day7 = day7Go.GetComponent<SevenDayLoginDay7>();
                _day7.Setup(AtlasLoader);
            }

            Refresh();
            PlayIntro();
        }

        private void OnClickClaim()
        {
            if (Activity == null) return;

            PlaySoundManager.Instance.PlaySound(Constant.Audio.ClickButton);
            Dictionary<int, int> rewards = Activity.Claim();
            if (rewards == null || rewards.Count == 0)
            {
                Refresh();
                return;
            }

            if (rewards.Count == 1)
            {
                foreach (var reward in rewards)
                {
                    EffectManager.PlayFlyEffect(
                        new ItemData(reward.Key, reward.Value), claimBtn.transform.position,
                        EffectManager.GetFlyEndPosition(reward.Key));
                }
            }
            else
            {
                TreasureClaimForm.Show(2, GameRoot.Config.GetTable<DRSevenDayLogin>().GetDataById(7).ItemDatas,
                    UIMgr.Instance.GetGroupRoot()).Forget();
            }

            Refresh();
            ActivityManager.Instance.CheckActivity();
            claimBtn.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (Activity == null) return;

            foreach (var cell in _dayCells) cell.Refresh();
            _day7.Refresh();

            bool canClaim = Activity.CanClaimToday;
            bool ended = Activity.CycleDay > SevenDayLoginActivity.TotalDays;
            claimBtn.gameObject.SetActive(canClaim);
            claimBtn.image.color = canClaim ? Color.white : new Color(0.7f, 0.7f, 0.7f, 1f);
            claimTxt.text = Activity.AllClaimed ? "All Claimed" : canClaim ? "Claim" : ended ? "Ended" : "Claimed";

            descTxt.text = Activity.AllClaimed
                ? "All 7 days claimed. Thanks for playing!"
                : canClaim
                    ? $"Day {Activity.TodayDay} reward is ready!"
                    : ended
                        ? "The event has ended. See you next round!"
                        : "Already claimed today. Come back tomorrow!";
        }

        private void PlayIntro()
        {
            foreach (var cell in _dayCells) cell.PlayAnimation();
            _day7.PlayAnimation();
        }
    }
}