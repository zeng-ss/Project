using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Custom.Activity;
using Framework;
using UnityEngine;
using UnityEngine.Serialization;

namespace CasualGame
{
    /// <summary>
    /// 主页左右两侧的活动入口栏。
    /// </summary>
    public class HomeActivityBar : MonoBehaviour
    {
        [FormerlySerializedAs("m_LeftRoot")] [SerializeField]
        private RectTransform mLeftRoot;

        [FormerlySerializedAs("m_RightRoot")] [SerializeField]
        private RectTransform mRightRoot;

        // Addressables 地址 = 资源文件名
        private const string ButtonPrefabPath = "ActivityButton";
        private const string IconFolder = "Activity/";

        private readonly List<ActivityButton> _mButtons = new();
        private GameObject _prefab;

        public async UniTaskVoid Build(IList<IHomeActivity> activities)
        {
            Clear();
            Debug.Log($"[HomeActivityBar] Build 开始，活动数={activities.Count}");
            if (activities.Count == 0) return;

            if (_prefab == null) _prefab = await GameRoot.Res.LoadAsset<GameObject>(ButtonPrefabPath);
            if (_prefab == null)
            {
                Debug.LogError($"[HomeActivityBar] 找不到按钮预制体 Addressables:{ButtonPrefabPath}");
                return;
            }

            foreach (var activity in activities)
            {
                if (!activity.ShowEntry) continue;

                RectTransform parent = activity.ActivityPos == ActivityPos.Left ? mLeftRoot : mRightRoot;
                var go = Instantiate(_prefab, parent, false);
                go.name = $"Activity_{activity.ActivityInfo.Id}";
                var button = go.GetComponent<ActivityButton>();
                Sprite icon = Resources.Load<Sprite>(IconFolder + activity.GetIconName());
                if (icon == null)
                    Debug.LogError($"[HomeActivityBar] 缺少图标 Resources/{IconFolder}{activity.GetIconName()}");
                button.Setup(activity, icon);
                _mButtons.Add(button);
            }
        }

        public void RefreshActivityBtn()
        {
            foreach (var btn in _mButtons)
            {
                btn.RefreshLockMask();
            }
        }

        public void Clear()
        {
            foreach (ActivityButton button in _mButtons)
            {
                Destroy(button?.gameObject);
            }

            _mButtons.Clear();
        }
    }
}