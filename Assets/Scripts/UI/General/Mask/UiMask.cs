using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// 全局遮罩：盖住整屏，但可以指定哪些对象保持在遮罩之上（依然看得见）。
    ///
    /// 用法：
    ///   UiMask.Show(0f, 0f);                          // 先把遮罩建好（透明）
    ///   UiMask.KeepVisible(bar.gameObject);           // 横条不被压暗
    ///   UiMask.KeepVisible(effect.gameObject, UiMask.VisibleSortingOrder + 1);
    ///   UiMask.Hide();                                // 收起，层级自动还原
    /// </summary>
    public static class UiMask
    {
        /// <summary>保持在遮罩之上的默认层级。</summary>
        public const int VisibleSortingOrder = 1001;

        private class VisibleEntry
        {
            public GameObject Target;
            public Canvas Canvas;
            public bool CanvasAdded;
            public bool OldOverride;
            public int OldOrder;
        }

        private static readonly List<VisibleEntry> Visibles = new();

        private static Image _mask;

        /// <summary>遮罩当前是不是亮着。</summary>
        public static bool IsShowing => _mask != null && _mask.gameObject.activeSelf;

        /// <summary>显示全屏遮罩。duration = 0 表示直接显示，不做淡入。</summary>
        public static Image Show(float alpha = 0.95f, float duration = 0.12f)
        {
            Image mask = GetOrCreate();
            if (mask == null) return null;

            mask.DOKill();
            mask.gameObject.SetActive(true);
            mask.color = new Color(0f, 0f, 0f, mask.color.a);

            if (duration > 0f) mask.DOFade(alpha, duration).SetEase(Ease.OutQuad);
            else mask.color = new Color(0f, 0f, 0f, alpha);

            return mask;
        }

        /// <summary>收起遮罩，并把保持在上面的对象还原回原来的层级。</summary>
        public static void Hide(float duration = 0.18f)
        {
            ReleaseAllVisible();

            if (_mask == null || !_mask.gameObject.activeSelf) return;

            _mask.DOKill();
            if (duration > 0f)
            {
                _mask.DOFade(0f, duration).OnComplete(() =>
                {
                    if (_mask != null) _mask.gameObject.SetActive(false);
                });

                return;
            }

            _mask.gameObject.SetActive(false);
        }

        /// <summary>让某个对象保持在遮罩之上（看得见）。</summary>
        public static void KeepVisible(GameObject target, int sortingOrder = VisibleSortingOrder)
        {
            if (target == null) return;

            VisibleEntry entry = Visibles.Find(e => e.Target == target);
            if (entry == null)
            {
                Canvas canvas = target.GetComponent<Canvas>();
                bool added = false;
                if (canvas == null)
                {
                    canvas = target.AddComponent<Canvas>();
                    added = true;
                }

                entry = new VisibleEntry
                {
                    Target = target,
                    Canvas = canvas,
                    CanvasAdded = added,
                    OldOverride = canvas.overrideSorting,
                    OldOrder = canvas.sortingOrder
                };
                Visibles.Add(entry);
            }

            // 注意：不能把 Canvas 组件 enabled=false，那样这个对象自己的 Graphic 也不渲染了
            entry.Canvas.overrideSorting = true;
            entry.Canvas.sortingOrder = sortingOrder;
        }

        /// <summary>单独把某个对象从"遮罩之上"放下来。</summary>
        public static void ReleaseVisible(GameObject target)
        {
            VisibleEntry entry = Visibles.Find(e => e.Target == target);
            if (entry == null) return;

            Restore(entry);
            Visibles.Remove(entry);
        }

        private static void ReleaseAllVisible()
        {
            for (int i = Visibles.Count - 1; i >= 0; i--)
            {
                Restore(Visibles[i]);
                Visibles.RemoveAt(i);
            }
        }

        private static void Restore(VisibleEntry entry)
        {
            if (entry == null || entry.Canvas == null) return;

            if (entry.CanvasAdded)
            {
                // 加上去的 Canvas 直接删掉，恢复原来的渲染层级
                Object.Destroy(entry.Canvas);
                return;
            }

            entry.Canvas.overrideSorting = entry.OldOverride;
            entry.Canvas.sortingOrder = entry.OldOrder;
        }

        /// <summary>遮罩挂在 TopcoverForm 上（它是最上层那个分组），所以能盖住所有界面。</summary>
        private static Image GetOrCreate()
        {
            if (_mask != null) return _mask;

            RectTransform root = TopcoverForm.Instance != null ? TopcoverForm.Instance.Rect : null;
            if (root == null) return null;

            var go = new GameObject("UiMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();

            _mask = go.GetComponent<Image>();
            _mask.color = new Color(0f, 0f, 0f, 0f);
            _mask.raycastTarget = false;
            return _mask;
        }
    }
}