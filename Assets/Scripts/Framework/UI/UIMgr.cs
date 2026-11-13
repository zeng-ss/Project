using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Framework
{
    public partial class UIMgr
    {
        private static UIMgr _instance;
        public static UIMgr Instance => _instance ??= new UIMgr();

        private static readonly (string Name, int Order)[] GroupDefs =
        {
            ("Default", 100),
            ("Dialog", 200),
            ("Loading", 999),
        };

        private readonly Dictionary<string, RectTransform> _groupRoots = new();

        private RectTransform Canvas { get; set; }
        public Canvas MainCanvas { get; private set; }

        /// <summary>UI 相机（Overlay 模式下回退主相机）。</summary>
        public Camera UICamera => MainCanvas != null && MainCanvas.worldCamera != null
            ? MainCanvas.worldCamera
            : Camera.main;

        private bool _initialized;

        public void Init()
        {
            if (_initialized && Canvas != null) return;

            var canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            MainCanvas = canvas;
            Canvas = canvasObj.transform as RectTransform;
            foreach ((string name, int order) in GroupDefs)
            {
                CreateGroup(name, order);
            }

            _initialized = true;
        }

        /// <summary>建一个分组 Canvas：独立排序、铺满父级。</summary>
        private void CreateGroup(string groupName, int order)
        {
            var obj = new GameObject(groupName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));

            var rect = (RectTransform)obj.transform;
            rect.SetParent(Canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var canvas = obj.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;

            _groupRoots[groupName] = rect;
        }

        /// <summary>取分组根节点，找不到回退 Default。</summary>
        private RectTransform GetGroupRoot(string groupName)
        {
            if (!string.IsNullOrEmpty(groupName) && _groupRoots.TryGetValue(groupName, out RectTransform root))
            {
                return root;
            }

            return _groupRoots.GetValueOrDefault("Default", Canvas);
        }

        /// <summary>分组的基础 sortingOrder，找不到回退 Default。</summary>
        private int GetGroupOrder(string groupName)
        {
            foreach ((string name, int order) in GroupDefs)
            {
                if (name == groupName) return order;
            }

            return GroupDefs[0].Order;
        }

        /// <summary>关服/切场景时销毁所有界面。</summary>
        public void DestroyAll()
        {
            CloseAllForms(true);
        }
    }
}
