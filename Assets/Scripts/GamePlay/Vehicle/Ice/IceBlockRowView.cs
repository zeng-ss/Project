using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 一整排的冰块：一块宽冰盖住同一排的两只杯子，只显示一个剩余次数。
    /// 挂在 PF_IceBlock 预制体上，从 HolderPool 里取用/归还，由 IceCoffee 驱动。
    /// </summary>
    public class IceBlockRowView : AttachPoolPrefabBase
    {
        [SerializeField] private MeshFilter iceFilter;
        [SerializeField] private MeshRenderer iceRenderer;
        [SerializeField] private TextMeshPro countText;

        [Tooltip("数字浮在冰面之上的高度")] [SerializeField]
        private float textHeight = 0.55f;

        private static Material s_SharedMaterial;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Material _material;
        private Material _sourceMaterial; // 预制体上的 MAT_IceBlock（实例材质从它复制）
        private float _textLocalY;
        private Tween _meltTween;

        /// <summary>正在播融化动画（同一排可能多个杯子同帧触发，只播一次）。</summary>
        public bool IsMelting { get; private set; }

        #region 生命周期

        private void Awake() => EnsureRefs();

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

            if (countText != null) SetupTextStyle();
        }

        public override void Spawn()
        {
            base.Spawn();
            EnsureRefs();
            ResetView();
        }

        private void CaptureSourceMaterial()
        {
            if (_sourceMaterial == null && iceRenderer != null) _sourceMaterial = iceRenderer.sharedMaterial;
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

            if (countText != null)
            {
                countText.text = string.Empty;
                countText.gameObject.SetActive(true);
            }

            if (_material != null)
            {
                Destroy(_material);
                _material = null;
            }

            if (iceRenderer != null && _sourceMaterial != null) iceRenderer.sharedMaterial = _sourceMaterial;
        }

        #endregion

        /// <summary>贴合某一排：size 为冰块尺寸，localCenter 为相对容器原点的中心。</summary>
        public void Fit(Vector3 localCenter, Vector3 size, int count)
        {
            EnsureRefs();

            transform.localPosition = localCenter;
            countText.transform.rotation = Camera.main.transform.rotation;

            if (iceFilter != null) iceFilter.sharedMesh = IceBlockMesh.Get(size);

            if (iceRenderer != null)
            {
                // 用预制体上配好的 MAT_IceBlock 做实例（淡出要改 alpha，不能污染共用材质）
                CaptureSourceMaterial();
                _material ??= new Material(_sourceMaterial != null ? _sourceMaterial : GetSharedMaterial());
                iceRenderer.sharedMaterial = _material;
                iceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                iceRenderer.receiveShadows = false;
            }

            if (countText != null)
            {
                _textLocalY = size.y * 0.5f + textHeight;
                countText.transform.localPosition = new Vector3(0f, _textLocalY, 0f);
            }

            SetCount(count);
        }

        // 冰面上的数字：居中 + 描边，浅色冰块上也能看清
        private void SetupTextStyle()
        {
            if (_textStyled) return;
            _textStyled = true;

            countText.alignment = TextAlignmentOptions.Center;
            countText.margin = Vector4.zero;

            // 3D TMP 直接用固定 rect + 自动字号控制世界大小，比拼 fontSize 和 scale 稳
            countText.rectTransform.sizeDelta = new Vector2(8f, 8f);
            countText.enableAutoSizing = true;
            countText.fontSizeMin = 8f;
            countText.fontSizeMax = 200f;
            countText.transform.localScale = Vector3.one * 0.25f;

            Material mat = countText.fontMaterial;
            if (mat != null)
            {
                if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.22f);
                if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.16f, 0.42f, 0.72f, 1f));
                if (mat.HasProperty("_FaceColor")) mat.SetColor("_FaceColor", Color.white);
            }
        }

        private bool _textStyled;

        private void SetCount(int count)
        {
            EnsureRefs();
            if (countText == null) return;

            countText.text = count > 0 ? count.ToString() : string.Empty;
            countText.ForceMeshUpdate();
            CenterText();
        }


        /// 解冻：胀一下再碎掉，回调里由调用方还池。
        // TMP 的字形不一定落在锚点上，按实际包围盒把数字摆到冰块正中间
        private void CenterText()
        {
            if (countText == null) return;

            Vector3 anchor = transform.TransformPoint(new Vector3(0f, _textLocalY, 0f));
            Vector3 center = countText.transform.TransformPoint(countText.bounds.center);
            countText.transform.position += anchor - center;
        }

        public void PlayMelt(Action onComplete)
        {
            SetCount(0);

            if (IsMelting) return;
            IsMelting = true;

            _meltTween?.Kill();
            _meltTween = DOTween.Sequence()
                .Append(transform.DOScale(1.12f, 0.12f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(0f, 0.22f).SetEase(Ease.InBack))
                .OnComplete(() => onComplete?.Invoke());
        }

        private static Material GetSharedMaterial()
        {
            if (s_SharedMaterial != null) return s_SharedMaterial;

            Shader shader = Shader.Find("Casual/IceBlock");
            if (shader == null)
            {
                Log.Error("[IceBlockRowView] 找不到 Casual/IceBlock，退回 Standard。");
                shader = Shader.Find("Standard");
            }

            s_SharedMaterial = new Material(shader) { name = "IceBlock(Runtime)" };
            return s_SharedMaterial;
        }
    }
}