using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

namespace CasualGame
{
    public class EffectPool : BaseUnitObject
    {
        [SerializeField] private Image m_icon;
        [SerializeField] private UiParticleGraphic m_Trail, m_Bao;
        [SerializeField] private TextMeshProUGUI m_txt;
        private ItemData _itemData;
        public Image Icon => m_icon;

        /// <summary>数字相对特效根节点的位置（ChangeSize 会把它挪到图标下沿）。</summary>
        public Vector2 TxtOffset => m_txt != null ? m_txt.rectTransform.anchoredPosition : Vector2.zero;

        private readonly AtlasLoader _atlasLoader = new();

        private void OnDestroy()
        {
            _atlasLoader.Dispose();
        }

        public override void OnDeSpawn(PrefabPool ppm)
        {
            base.OnDeSpawn(ppm);
            _atlasLoader.Cancel();
            ClearParticles();
        }

        private void ClearParticles()
        {
            if (m_Trail != null) m_Trail.StopAndClear();
            if (m_Bao != null) m_Bao.StopAndClear();
        }

        /// <summary>图标原始尺寸，粒子特效按 size / 这个值 等比缩放。</summary>
        private const float BaseSize = 90f;

        public void ChangeSize(float size)
        {
            m_icon.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

            // 拖尾 / 爆炸粒子跟着效果大小一起缩放
            float particleScale = size / BaseSize;
            if (m_Trail != null) m_Trail.SetSizeScale(particleScale);
            if (m_Bao != null) m_Bao.SetSizeScale(particleScale);

            // 数字跟着图标一起放大、贴到图标下沿，不然放大后数字会压在图标里
            if (m_txt == null) return;

            m_txt.rectTransform.anchoredPosition = new Vector2(0f, -size * 0.5f - 28f);
            m_txt.fontSize = Mathf.Max(24f, size * 0.3f);
        }

        public void SetData(ItemData itemData, bool showTxt = false)
        {
            _itemData = itemData;
            ClearParticles();
            m_icon.gameObject.SetActive(true);
            // 对象池复用时，上一次飞行可能把图标淡到了 0.3，这里要还原，否则第二次出现是半透明的
            m_icon.color = new Color(m_icon.color.r, m_icon.color.g, m_icon.color.b, 1f);
            m_icon.rectTransform.localScale = Vector3.one;
            m_txt.gameObject.SetActive(showTxt);
            if (showTxt)
            {
                m_txt.text = itemData.StyleNum();
            }

            // 飞行特效一律用单枚图标，别用按数量分档的大堆金币
            _atlasLoader.LoadSprite(m_icon, _itemData.GetSingleSpritePath());
        }

        public void SetTxt(int num)
        {
            _itemData.SetNum(num);
            m_txt.text = _itemData.StyleNum();
        }

        public Tween DoPunchScaleTxt()
        {
            return m_txt.transform.DOPunchScale(Vector3.one * 0.5f, 0.5f, 5, 0.5f);
        }

        /// <summary>飞行途中：开始喷拖尾粒子（m_Trail）。</summary>
        public void PlayTrailParticle()
        {
            if (m_Trail != null) m_Trail.Play();
        }

        /// <summary>到达目标点：停拖尾，放爆炸（m_Bao），图标本身藏掉由爆炸接替。</summary>
        public void PlayBaoParticle()
        {
            if (m_Trail != null) m_Trail.StopAndClear();
            if (m_Bao != null) m_Bao.Play();
            m_icon.gameObject.SetActive(false);
        }
    }
}