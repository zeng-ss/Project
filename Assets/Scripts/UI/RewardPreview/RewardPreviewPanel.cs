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
        [SerializeField] private RectTransform panel, content, arrowDown, arrowUp, arrowLeft;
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
                cell.SetData(rewards[i], _atlas);
                _items.Add(cell);
            }
        }

        private void LayoutPanel(RectTransform target, float width)
        {
            var canvasRect = (RectTransform)transform.parent;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, target);

            // 画布的边界
            float canvasHalfW = canvasRect.rect.width * 0.5f;
            float canvasHalfH = canvasRect.rect.height * 0.5f;
            float padding = 16f;

            // 最终计算出的面板中心点
            Vector2 finalPos = Vector2.zero;

            // 记录面板最终放在了哪边，方便最后控制箭头
            // 0: 左, 1: 上, 2: 下
            int placement;

            // ================= 优先级 1：尝试放左边 =================
            // 左侧需要的空间：面板宽度的一半 + 间隙 + 目标框的左边距离画布中心的距离
            float needLeftSpace = width * 0.5f + gap;
            // 目标框的左侧边缘坐标（相对于画布中心）
            float targetLeftEdge = bounds.min.x;

            // 检查左边是否超出画布，且垂直方向不会严重超出
            if (targetLeftEdge - needLeftSpace >= -canvasHalfW + padding)
            {
                placement = 0;
                // X 放在目标框左侧，Y 和目标框中心对齐
                finalPos.x = targetLeftEdge - gap - width * 0.5f;
                finalPos.y = bounds.center.y;
            }
            else
            {
                // ================= 优先级 2：尝试放上面 =================
                // X 对齐目标框中心
                float x = bounds.center.x;
                float y = bounds.max.y + gap + _panelHeight * 0.5f;

                // 检查上面是否放得下（水平也要限制在屏幕内）
                float topLimit = canvasHalfH - _panelHeight - padding;
                if (y <= topLimit)
                {
                    placement = 1;
                    // 水平 clamp 防止左右出界
                    float limitX = canvasHalfW - width * 0.5f - padding;
                    finalPos.x = Mathf.Clamp(x, -Mathf.Max(0f, limitX), Mathf.Max(0f, limitX));
                    finalPos.y = y;
                }
                else
                {
                    // ================= 优先级 3：尝试放下面 =================
                    placement = 2;
                    // X 仍然先对齐目标框中心并 clamp
                    float limitX = canvasHalfW - width * 0.5f - padding;
                    finalPos.x = Mathf.Clamp(x, -Mathf.Max(0f, limitX), Mathf.Max(0f, limitX));
                    finalPos.y = bounds.min.y - gap - _panelHeight * 0.5f;

                    // 如果你需要确保下面也不出界，可以在这里加个 Clamp 到底部
                    // float bottomLimit = -canvasHalfH + _panelHeight * 0.5f + padding;
                    // finalPos.y = Mathf.Max(finalPos.y, bottomLimit);
                }
            }

            // 应用最终位置
            panel.anchoredPosition = finalPos;

            // ================= 箭头显示与定位控制 =================

            // 1. 切换箭头显隐
            arrowLeft.gameObject.SetActive(placement == 0);
            arrowDown.gameObject.SetActive(placement == 1); // 面板在上面，箭头指下面
            arrowUp.gameObject.SetActive(placement == 2); // 面板在下面，箭头指上面

            // 2. 定位箭头 (使其指向宝箱)
            if (placement == 0)
            {
                // 面板在左边：arrowLeft 的 X 在面板右侧边缘，Y 跟着目标框走
                float arrowY = Mathf.Clamp(bounds.center.y - finalPos.y, -_panelHeight * 0.5f + 40f,
                    _panelHeight * 0.5f - 40f);
                // 注意：如果你的arrowLeft默认朝左，想让它朝右指着宝箱，可能需要翻转它的localScale.x = -1
                // 这里假设美术给的图已经是对应方向的
                arrowLeft.anchoredPosition = new Vector2(width * 0.5f, arrowY);
            }
            else if (placement == 1)
            {
                // 面板在上面：arrowDown 的 X 跟着目标框走，Y 在面板底部边缘
                float arrowX = Mathf.Clamp(bounds.center.x - finalPos.x, -width * 0.5f + 40f, width * 0.5f - 40f);
                arrowDown.anchoredPosition = new Vector2(arrowX, arrowDown.anchoredPosition.y);
            }
            else if (placement == 2)
            {
                // 面板在下面：arrowUp 的 X 跟着目标框走，Y 在面板顶部边缘
                float arrowX = Mathf.Clamp(bounds.center.x - finalPos.x, -width * 0.5f + 40f, width * 0.5f - 40f);
                arrowUp.anchoredPosition = new Vector2(arrowX, arrowUp.anchoredPosition.y);
            }
        }
    }
}