using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 星空杯换色：一套材质，按 Vehicle.ColorType 写 _BaseColor，换色不换模型/材质。
    /// 挂在杯子根节点，targetRenderers 填杯身和杯身色带。
    /// </summary>
    [DisallowMultipleComponent]
    public class StarCupTint : MonoBehaviour
    {
        [SerializeField] private Renderer[] targetRenderers;
        [SerializeField] private Color[] palette = new Color[19];

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Vehicle _vehicle;
        private MaterialPropertyBlock _mpb;
        private int _applied = int.MinValue;

        private void Awake()
        {
            _vehicle = GetComponentInParent<Vehicle>();
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _applied = int.MinValue;
        }

        private void Update()
        {
            if (_vehicle == null) return;

            int key = (int)_vehicle.ColorType;
            if (key == _applied) return;

            Apply(key);
        }

        /// <summary>按 ColorType 索引写基色（也允许外部直接调）。</summary>
        public void Apply(int colorKey)
        {
            _applied = colorKey;
            if (targetRenderers == null) return;

            Color color = colorKey >= 0 && colorKey < palette.Length ? palette[colorKey] : Color.white;
            if (color.a <= 0.001f) color = Color.white;

            _mpb ??= new MaterialPropertyBlock();
            foreach (Renderer r in targetRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}