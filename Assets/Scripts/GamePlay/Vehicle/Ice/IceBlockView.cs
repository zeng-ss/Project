using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 单个杯子的冰块外观：半透明冰壳 + 头顶数字。
    /// </summary>
    public class IceBlockView : AttachPoolPrefabBase
    {
        [SerializeField] private MeshFilter iceFilter;
        [SerializeField] private MeshRenderer iceRenderer;
        [SerializeField] private TextMeshPro countText;

        [Tooltip("数字浮在冰面之上的高度")] [SerializeField]
        private float textHeight = 0.55f;

        private static Material _sharedMaterial;

        private Material _material;
        private Material _sourceMaterial; // 预制体上的 MAT_IceBlock（实例材质从它复制）
        private Tween _meltTween;

        private float _textLocalY;
        private bool _textStyled;
        private bool _hasOffset;
        private Vector3 _numberOffset;

        /// <summary>正在播融化动画。</summary>
        public bool IsMelting { get; private set; }

        #region 生命周期

        private void EnsureRefs()
        {
            if (iceFilter == null)
            {
                Transform ice = transform.Find("Ice");
                if (ice != null) iceFilter = ice.GetComponent<MeshFilter>();
            }

            if (iceRenderer == null)
            {
                Transform ice = transform.Find("Ice");
                if (ice != null) iceRenderer = ice.GetComponent<MeshRenderer>();
            }

            if (countText == null) countText = GetComponentInChildren<TextMeshPro>(true);

            // 预制体里字体的 atlas 材质不一定对得上，强制用字体自带的那份，否则数字渲染不出来
            if (countText != null && countText.font != null && countText.fontSharedMaterial != countText.font.material)
            {
                countText.fontSharedMaterial = countText.font.material;
            }
        }

        public override void Spawn()
        {
            base.Spawn();
            EnsureRefs();
            ResetView();
        }

        public override void DeSpawn()
        {
            base.DeSpawn();
            ResetView();
        }

        private void ResetView()
        {
            _meltTween?.Kill();
            _meltTween = null;
            IsMelting = false;
            transform.localScale = Vector3.one;
            _hasOffset = false;

            countText.text = string.Empty;
            countText.gameObject.SetActive(true);

            Destroy(_material);
            _material = null;

            iceRenderer.sharedMaterial = _sourceMaterial;
        }

        #endregion

        #region 显示

        /// <summary>贴到杯子上：size 为冰块尺寸，localCenter 为相对杯子原点的中心。</summary>
        public void Fit(Vector3 localCenter, Vector3 size, int count)
        {
            EnsureRefs();

            transform.localPosition = localCenter;
            transform.localRotation = Quaternion.identity;

            iceFilter.sharedMesh = IceBlockMesh.Get(size);

            // 用预制体上配好的 MAT_IceBlock 做实例（淡出要改 alpha，不能污染共用材质）
            if (_sourceMaterial == null) _sourceMaterial = iceRenderer.sharedMaterial;
            _material ??= new Material(_sourceMaterial != null ? _sourceMaterial : GetSharedMaterial());
            iceRenderer.sharedMaterial = _material;
            iceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            iceRenderer.receiveShadows = false;

            _textLocalY = size.y * 0.5f + textHeight;
            countText.transform.localPosition = new Vector3(0f, _textLocalY, 0f);

            SetCount(count);
        }

        public void SetCount(int count)
        {
            countText.text = count > 0 ? count.ToString() : string.Empty;
            countText.ForceMeshUpdate();
        }

        /// <summary>
        /// 数字相对杯子的偏移（同排两只都冰冻时，两边各挪半格到中点，看起来合并成一个）。
        /// 用局部偏移而不是世界坐标，容器补位/整排前移时数字会跟着走。
        /// </summary>
        public void SetNumberOffset(Vector3? localOffset)
        {
            _hasOffset = localOffset.HasValue;
            _numberOffset = localOffset ?? Vector3.zero;
        }

        /// 解冻
        public void PlayMelt()
        {
            if (IsMelting) return;
            IsMelting = true;
            SetCount(0);

            _meltTween = DOTween.Sequence()
                .Append(transform.DOScale(1.12f, 0.12f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(0f, 0.22f).SetEase(Ease.InBack))
                .OnComplete(() =>
                {
                    _meltTween = null;
                    SpawnFactory.HolderPool.DeSpawn(this);
                });
        }

        private void LateUpdate()
        {
            if (countText == null) return;

            Camera cam = Camera.main;
            if (cam != null) countText.transform.rotation = cam.transform.rotation;

            // 数字锚点：默认在自己头顶，合并时按局部偏移挪到两只杯子的中点
            Vector3 localAnchor = new Vector3(_hasOffset ? _numberOffset.x : 0f, _textLocalY,
                _hasOffset ? _numberOffset.z : 0f);
            Vector3 anchor = transform.TransformPoint(localAnchor);

            // TMP 的字形不一定落在锚点上，按实际包围盒把数字摆到锚点中心
            Vector3 center = countText.transform.TransformPoint(countText.bounds.center);
            countText.transform.position += anchor - center;
        }

        #endregion

        #region 样式

        private static Material GetSharedMaterial()
        {
            if (_sharedMaterial != null) return _sharedMaterial;

            Shader shader = Shader.Find("Casual/IceBlock");
            if (shader == null)
            {
                Log.Error("[IceBlockView] 找不到 Casual/IceBlock，退回 Standard。");
                shader = Shader.Find("Standard");
            }

            _sharedMaterial = new Material(shader) { name = "IceBlock(Runtime)" };
            return _sharedMaterial;
        }

        #endregion
    }
}