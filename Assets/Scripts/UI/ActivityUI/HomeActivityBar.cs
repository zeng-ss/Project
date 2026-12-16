using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Custom.Activity;
using DG.Tweening;
using Framework;
using UnityEngine;

namespace CasualGame
{
    /// <summary>
    /// 主页左右两侧的活动入口栏。
    /// </summary>
    public class HomeActivityBar : MonoBehaviour
    {
        [SerializeField] private RectTransform leftRoot;
        [SerializeField] private RectTransform rightRoot;
        [SerializeField] private RectTransform topRoot;

        // Addressables 地址 = 资源文件名
        private const string ButtonPrefabPath = "ActivityButton";
        private const string TopBarPrefabPath = "HomeTopBar";

        /// Cup 加杯特效的尺寸
        private const float CupEffectSize = 140f;

        private readonly List<ActivityButton> _buttons = new();
        private readonly List<IHomeActivity> _builtActivities = new();
        private GameObject _buttonPrefab;
        private HomeTopBar _topBar;

        private void OnEnable()
        {
            EventManager.AddListener(Constant.Event.UpdateBtnActive, OnUpdateBtnActive);
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(Constant.Event.UpdateBtnActive, OnUpdateBtnActive);
        }

        private void OnUpdateBtnActive(CustomEventArgs args) => RefreshActivityBtn();

        public async UniTaskVoid Build(IList<IHomeActivity> activities)
        {
            // 活动入口一般不会变，已经建过就直接刷新，不销毁重建
            if (IsSameActivities(activities))
            {
                RefreshActivityBtn();
                return;
            }

            Clear();
            if (activities.Count == 0) return;

            if (_buttonPrefab == null) _buttonPrefab = await GameRoot.Res.LoadAsset<GameObject>(ButtonPrefabPath);
            if (_buttonPrefab == null)
            {
                Debug.LogError($"[HomeActivityBar] 找不到按钮预制体 Addressables:{ButtonPrefabPath}");
                return;
            }

            foreach (var homeActivity in activities)
            {
                if (!homeActivity.ShowEntry) continue;

                if (homeActivity.ActivityPos == ActivityPos.Top)
                {
                    await BuildTopBar();
                    _builtActivities.Add(homeActivity);
                    continue;
                }

                ActivityButton button = CreateButton(homeActivity);
                button.Setup(homeActivity);
                _buttons.Add(button);
                _builtActivities.Add(homeActivity);
            }
        }

        /// <summary>顶部横条只会有一个（头顶活动），建一次后面只刷新。</summary>
        private async UniTask BuildTopBar()
        {
            if (_topBar != null)
            {
                _topBar.Refresh();
                return;
            }

            GameObject prefab = await GameRoot.Res.LoadAsset<GameObject>(TopBarPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[HomeActivityBar] 找不到顶部横条预制体 Addressables:{TopBarPrefabPath}");
                return;
            }

            RectTransform parent = topRoot != null ? topRoot : rightRoot;
            _topBar = Instantiate(prefab, parent, false).GetComponent<HomeTopBar>();
            _topBar.Refresh();
        }

        /// <summary>要展示的入口和已建好的是不是同一批（顺序也一致）。</summary>
        private bool IsSameActivities(IList<IHomeActivity> activities)
        {
            int count = 0;
            foreach (var activity in activities)
            {
                if (!activity.ShowEntry) continue;
                if (count >= _builtActivities.Count) return false;
                if (!ReferenceEquals(_builtActivities[count], activity)) return false;
                count++;
            }

            return count == _builtActivities.Count;
        }

        /// <summary>按活动类型挂对应的按钮类，没有专属类的用默认 ActivityButton。</summary>
        private ActivityButton CreateButton(IHomeActivity homeActivity)
        {
            RectTransform parent = homeActivity.ActivityPos == ActivityPos.Left ? leftRoot : rightRoot;
            var go = Instantiate(_buttonPrefab, parent, false);
            go.name = $"Activity_{homeActivity.ActivityInfo.Id}";
            return homeActivity switch
            {
                SevenDayLoginActivity => go.AddComponent<SevenDayLoginActivityButton>(),
                PiggyBankActivity => go.AddComponent<PiggyBankActivityButton>(),
                LuckyWheelActivity => go.AddComponent<LuckyWheelActivityButton>(),
                CupActivity => go.AddComponent<CupRankActivityButton>(),
                _ => go.AddComponent<ActivityButton>(),
            };
        }

        /// <summary>有还没播的加头盔动画就播一下（主界面拦截开始游戏时用）。</summary>
        public void PlayTopBarGain() => _topBar?.PlayPendingGain();

        /// <summary>
        /// 顶部活动横条动画播完后：在 Cup 活动按钮旁边 DOScale 弹出 Cup 特效（EffectPool#31005），
        /// 生成动画结束后跳到按钮上，按钮再弹大一下，表现"赢了 +3 Cup"。
        /// </summary>
        public void PlayCupGainEffect()
        {
            if (TopcoverForm.Instance == null) return;

            foreach (ActivityButton button in _buttons)
            {
                if (button is CupRankActivityButton cup)
                {
                    PlayCupGainEffectAsync(cup).Forget();
                    return;
                }
            }
        }

        private static async UniTaskVoid PlayCupGainEffectAsync(ActivityButton cup)
        {
            EffectPool effect =
                await EffectManager.SpawnEffect(new ItemData((int)ItemType.Cup, CupActivity.WinCupsPerLevel), true);
            if (effect == null) return;
            effect.ChangeSize(CupEffectSize);

            RectTransform flying = (RectTransform)effect.transform;
            // 按钮中心换算到 Topcover（特效父节点）的本地坐标
            Vector2 target = EffectManager.UIWorldPosToUiLocalPos(cup.transform.position);
            Vector2 start = target + new Vector2(-170f, 120f);

            flying.anchoredPosition = start;
            flying.localScale = Vector3.zero;

            DOTween.Sequence()
                .SetUpdate(true)
                .Append(flying.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
                .AppendInterval(0.1f)
                .Append(flying.DOJumpAnchorPos(target, 70f, 1, 0.45f).SetEase(Ease.InOutQuad))
                .Join(flying.DOScale(0.55f, 0.45f).SetEase(Ease.InQuad))
                .OnComplete(() =>
                {
                    PrefabPool.Instance.DeSpawn(effect);
                    if (cup == null) return;
                    cup.transform.DOKill();
                    cup.transform.DOPunchScale(Vector3.one * 0.3f, 0.35f, 6, 0.55f);
                });
        }

        public void RefreshActivityBtn()
        {
            foreach (ActivityButton button in _buttons) button.Refresh();

            _topBar?.Refresh();
        }

        public void Clear()
        {
            foreach (ActivityButton button in _buttons)
            {
                Destroy(button.gameObject);
            }

            if (_topBar != null)
            {
                Destroy(_topBar.gameObject);
                _topBar = null;
            }

            _buttons.Clear();
            _builtActivities.Clear();
        }
    }
}