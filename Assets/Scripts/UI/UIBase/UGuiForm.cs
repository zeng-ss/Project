using System.Collections.Generic;
using System.Threading;
using Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    public abstract class UGuiForm : UIFormBase, IShowMaskInterface
    {
        private readonly List<IUGUIChild> _uguiChildren = new List<IUGUIChild>();
        private UIFormType _mFormType = UIFormType.Undefined;

        protected Canvas MCachedCanvas;
        protected CanvasGroup MCanvasGroup;
        protected UGUIParams MParams;
        protected Transform Panel;
        protected readonly AtlasLoader AtlasLoader = new();

        /// <summary>用于取消异步任务，界面关闭时自动取消。</summary>
        protected CancellationTokenSource CancellationTokenSource;

        [Header("展示黑色遮罩")] [SerializeField] public bool showMask = true;
        [Header("展示资源栏")] [SerializeField] public bool showCurrency = false;

        public bool ShowMask => showMask;
        public bool ShowCurrency => showCurrency;

        public virtual bool UIAnimationFinish { get; set; }

        public int OriginalDepth { get; private set; }

        private RectTransform _mRect;
        public RectTransform Rect => _mRect;

        public int MaskDepth => MCachedCanvas != null ? MCachedCanvas.sortingOrder : 0;

        protected UIFormType UIType
        {
            get
            {
                if (_mFormType != UIFormType.Undefined) return _mFormType;

                string objName = gameObject.name;
                int hash = objName.LastIndexOf('#');
                if (hash < 0) return _mFormType;

                int dot = objName.LastIndexOf('.');
                if (dot < 0) dot = objName.Length;

                if (int.TryParse(objName.Substring(hash + 1, dot - hash - 1), out int assetId))
                {
                    _mFormType = (UIFormType)assetId;
                }

                return _mFormType;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            Panel = transform.Find("Panel");

            MCachedCanvas = gameObject.GetOrAddComponent<Canvas>();
            MCachedCanvas.overrideSorting = true;
            OriginalDepth = MCachedCanvas.sortingOrder;

            _mRect = GetComponent<RectTransform>();
            _mRect.anchorMin = Vector2.zero;
            _mRect.anchorMax = Vector2.one;
            _mRect.anchoredPosition = Vector2.zero;
            _mRect.sizeDelta = Vector2.zero;

            gameObject.GetOrAddComponent<GraphicRaycaster>();

            GameRoot.Config?.GetTable<DRUIForm>()?.GetDataById((int)UIType);

            GetComponentsInChildren<IUGUIChild>(true, _uguiChildren);
            foreach (IUGUIChild child in _uguiChildren)
            {
                child.OnInit();
            }

            if (Panel != null)
            {
                MCanvasGroup = Panel.gameObject.GetOrAddComponent<CanvasGroup>();
            }

            OnInit(null);
            OnDepthChanged(0, 0);
        }

        private void Update()
        {
            OnUpdate(Time.deltaTime, Time.unscaledDeltaTime);

            foreach (IUGUIChild child in _uguiChildren)
            {
                child.OnUpdate(Time.deltaTime, Time.unscaledDeltaTime);
            }
        }

        private void OnDestroy()
        {
            AtlasLoader?.Dispose();

            if (CancellationTokenSource == null) return;
            CancellationTokenSource.Cancel();
            CancellationTokenSource.Dispose();
            CancellationTokenSource = null;
        }

        #region 生命周期

        protected virtual void OnInit(object userData)
        {
        }

        protected virtual void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
        }

        protected virtual void OnDepthChanged(int uiGroupDepth, int depthInUIGroup)
        {
        }

        protected virtual void OnOpenCallback()
        {
            MParams?.OnOpenCallback?.Invoke(this);
        }

        #endregion

        public override void Open(object userData)
        {
            MParams = userData as UGUIParams;
            CancellationTokenSource = new CancellationTokenSource();
            UIAnimationFinish = true;

            StopAllCoroutines();

            base.Open(userData);

            foreach (IUGUIChild child in _uguiChildren)
            {
                child.OnOpen();
            }

            OnOpenCallback();

            // 货币栏 / 屏幕遮罩跟随界面层级
            UGuiScreenMaskHelper.OnDepthChanged(this);
            CasualCurrencyGroup.OnDepthChanged(this);
        }

        protected override void OnClose(bool isShutdown, object userData)
        {
            base.OnClose(isShutdown, userData);

            if (MParams != null)
            {
                MParams.OnCloseCallback?.Invoke();
                MParams = null;
            }

            foreach (IUGUIChild child in _uguiChildren)
            {
                child.OnClose();
            }

            AtlasLoader?.Cancel();

            CancellationTokenSource?.Cancel();
            CancellationTokenSource?.Dispose();
            CancellationTokenSource = null;

            UIAnimationFinish = false;

            UGuiScreenMaskHelper.CloseUI(this);
            CasualCurrencyGroup.CloseUI(this);
        }
    }
}