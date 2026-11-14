using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Custom.Activity;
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

        // Addressables 地址 = 资源文件名
        private const string ButtonPrefabPath = "ActivityButton";

        private readonly List<ActivityButton> buttons = new();
        private GameObject buttonPrefab;

        public async UniTaskVoid Build(IList<IHomeActivity> activities)
        {
            Clear();
            if (activities.Count == 0) return;

            if (buttonPrefab == null) buttonPrefab = await GameRoot.Res.LoadAsset<GameObject>(ButtonPrefabPath);
            if (buttonPrefab == null)
            {
                Debug.LogError($"[HomeActivityBar] 找不到按钮预制体 Addressables:{ButtonPrefabPath}");
                return;
            }

            foreach (var homeActivity in activities)
            {
                if (!homeActivity.ShowEntry) continue;

                ActivityButton button = CreateButton(homeActivity);
                button.Setup(homeActivity);
                buttons.Add(button);
            }
        }

        /// <summary>按活动类型挂对应的按钮类，没有专属类的用默认 ActivityButton。</summary>
        private ActivityButton CreateButton(IHomeActivity homeActivity)
        {
            RectTransform parent = homeActivity.ActivityPos == ActivityPos.Left ? leftRoot : rightRoot;
            var go = Instantiate(buttonPrefab, parent, false);
            go.name = $"Activity_{homeActivity.ActivityInfo.Id}";
            return homeActivity switch
            {
                PiggyBankActivity => go.AddComponent<PiggyBankActivityButton>(),
                LuckyWheelActivity => go.AddComponent<LuckyWheelActivityButton>(),
                _ => go.AddComponent<ActivityButton>(),
            };
        }

        public void RefreshActivityBtn()
        {
            foreach (ActivityButton button in buttons)
            {
                button.Refresh();
            }
        }

        public void Clear()
        {
            foreach (ActivityButton button in buttons)
            {
                Destroy(button.gameObject);
            }

            buttons.Clear();
        }
    }
}