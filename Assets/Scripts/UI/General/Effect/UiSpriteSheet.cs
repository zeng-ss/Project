using UnityEngine;
using UnityEngine.UI;

namespace CasualGame
{
    /// <summary>
    /// UI 版精灵表播放器：用 RawImage.uvRect 逐帧切换，不依赖材质，所以能直接排在 UI 层级里。
    /// 帧序和 HTSpriteSheet 一致：从左到右、从上到下。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class UiSpriteSheet : MonoBehaviour
    {
        [Tooltip("横向帧数")] [SerializeField] private int tileX = 8;
        [Tooltip("纵向帧数")] [SerializeField] private int tileY = 4;
        [SerializeField] private float fps = 26f;
        [SerializeField] private bool loop = true;

        private RawImage _image;
        private float _time;
        private int _frame = -1;

        public bool IsPlaying { get; private set; }

        private int FrameCount => Mathf.Max(1, tileX * tileY);

        private void Awake() => _image = GetComponent<RawImage>();

        private void OnDisable() => IsPlaying = false;

        /// <summary>从头播一遍。</summary>
        public void Play()
        {
            if (_image == null) _image = GetComponent<RawImage>();
            if (_image == null) return;

            _time = 0f;
            _frame = -1;
            IsPlaying = true;
            Apply(0);
        }

        public void Stop() => IsPlaying = false;

        private void Update()
        {
            if (!IsPlaying || _image == null) return;

            _time += Time.deltaTime;
            int frame = (int)(_time * fps);

            if (frame >= FrameCount)
            {
                if (!loop)
                {
                    frame = FrameCount - 1;
                    IsPlaying = false;
                }
                else
                {
                    _time -= FrameCount / Mathf.Max(1f, fps);
                    frame %= FrameCount;
                }
            }

            if (frame == _frame) return;

            _frame = frame;
            Apply(frame);
        }

        private void Apply(int frame)
        {
            int x = frame % tileX;
            int y = frame / tileX;
            _image.uvRect = new Rect(x / (float)tileX, 1f - (y + 1) / (float)tileY, 1f / tileX, 1f / tileY);
        }
    }
}
