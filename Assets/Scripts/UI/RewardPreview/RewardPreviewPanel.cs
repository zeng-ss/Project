using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public class RewardPreviewPanel : MonoBehaviour
    {
        [Header("引用")] [SerializeField] private RectTransform panel, content, arrow;
        [SerializeField] private GameObject itemTemplate;
        [SerializeField] private Button block;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private AttachParentPrefabPool pool;

        [Header("尺寸")] [SerializeField] private float itemWidth = 110f, itemSpacing = 16f, paddingX = 28f, gap = 14f;

        // Addressables 地址 = 预制体文件名
        private const string PrefabAddress = "RewardPreviewPanel";

        private static RewardPreviewPanel _instance;

        private readonly List<RewardCell> _items = new();
        private AtlasLoader _atlas;
        private float _panelHeight;

        private void Awake()
        {
            _atlas = new AtlasLoader();
            _panelHeight = panel.sizeDelta.y;
            // 模板只做克隆源：留着它会在面板中间显示成一个没图的白色奖励块
            itemTemplate.SetActive(false);
            //block.onClick.AddListener(Hide);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) || Input.GetAxis("Mouse ScrollWheel") > 0) Hide();
        }

        private void OnDestroy()
        {
            _atlas?.Dispose();
            if (_instance == this) _instance = null;
        }

        public static void Show(RectTransform target, IList<ItemData> rewards)
        {
            if (target == null || rewards == null || rewards.Count == 0) return;

            Canvas canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            ShowAsync(target, rewards, canvas).Forget();
        }

        public static void HideCurrent() => _instance?.Hide();

        private void Hide()
        {
            if (!gameObject.activeSelf) return;

            panel.DOKill();
            canvasGroup.DOKill();
            canvasGroup.DOFade(0f, 0.1f).SetUpdate(true);
            panel.DOScale(0.9f, 0.1f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    gameObject.SetActive(false);
                    ClearItems();
                });
        }

        /// <summary>回收所有奖励项，下次 Show 按新数量重新取。</summary>
        private void ClearItems()
        {
            foreach (var item in _items) pool.DeSpawn(item);
            _items.Clear();
        }

        private static async UniTaskVoid ShowAsync(RectTransform target, IList<ItemData> rewards, Canvas canvas)
        {
            if (_instance == null)
            {
                GameObject prefab = await GameRoot.Res.LoadAsset<GameObject>(PrefabAddress);
                if (prefab == null)
                {
                    Debug.LogError($"[RewardPreview] 预制体加载失败: {PrefabAddress}");
                    return;
                }

                if (target == null) return;
                _instance = Instantiate(prefab, canvas.transform).GetComponent<RewardPreviewPanel>();
            }
            else if (_instance.transform.parent != canvas.transform)
            {
                // 换了个界面：直接挂过去，不重建
                _instance.transform.SetParent(canvas.transform, false);
            }

            _instance.Setup(target, rewards);
        }

        private void Setup(RectTransform target, IList<ItemData> rewards)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            float width = paddingX * 2 + rewards.Count * itemWidth + (rewards.Count - 1) * itemSpacing;
            panel.sizeDelta = new Vector2(width, _panelHeight);

            RefreshItems(rewards);
            LayoutPanel(target, width);

            // 上一次 Hide 的淡出可能还没走完（点宝箱时的按下/抬起就会撞上），先掐掉它，否则它会把刚打开的面板关掉
            panel.DOKill();
            canvasGroup.DOKill();
            panel.localScale = Vector3.one * 0.9f;
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, 0.12f).SetUpdate(true);
            panel.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        private void RefreshItems(IList<ItemData> rewards)
        {
            ClearItems();

            float step = itemWidth + itemSpacing;
            for (int i = 0; i < rewards.Count; i++)
            {
                var cell = pool.Spawn<RewardCell>(0, content);
                if (cell == null) continue;

                // 池子不负责激活（模板本身是关的），这里显式打开
                cell.gameObject.SetActive(true);
                cell.transform.localPosition = new Vector3((i - (rewards.Count - 1) * 0.5f) * step, 0f, 0f);
                cell.SetData(rewards[i], _atlas, 0);
                _items.Add(cell);
            }
        }

        private void LayoutPanel(RectTransform target, float width)
        {
            var canvasRect = (RectTransform)transform.parent;

            // target 可能缩放过，用包围盒算它占的范围
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, target);
            float x = bounds.center.x;
            float y = bounds.max.y + gap + _panelHeight * 0.5f;

            float limit = canvasRect.rect.width * 0.5f - width * 0.5f - 16f;
            x = Mathf.Clamp(x, -Mathf.Max(0f, limit), Mathf.Max(0f, limit));

            // 上面放不下就翻到宝箱下面
            float topLimit = canvasRect.rect.height * 0.5f - _panelHeight - 16f;
            if (y > topLimit) y = bounds.min.y - gap - _panelHeight * 0.5f;

            panel.anchoredPosition = new Vector2(x, y);

            // 面板被 clamp 到屏幕内后，箭头要跟着宝箱走，不能一直待在中间
            float arrowX = Mathf.Clamp(bounds.center.x - x, -width * 0.5f + 40f, width * 0.5f - 40f);
            arrow.anchoredPosition = new Vector2(arrowX, arrow.anchoredPosition.y);
        }
    }
}