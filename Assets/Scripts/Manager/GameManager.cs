//------------------------------------------------------------
// File : GameManager.cs
// Desc : 
//------------------------------------------------------------

using UnityEngine;
using CasualGame.CoffeeAway;

namespace CasualGame
{
    public partial class GameManager : MonoSingleton<GameManager>
    {
        public long pastTimeMillTime;
        private bool _isInit = false;
        private float _timeTick = 0f;
        private double _timeAccumulator;

        private void Awake()
        {
            gameObject.GetOrAddComponent<ExceptionHelper>();
        }

        private void Update()
        {
            if (!_isInit || pastTimeMillTime <= 0) return;

            // 调试倍速：只影响本次运行，退出播放就恢复
            _timeAccumulator += Time.unscaledDeltaTime * 1000.0 * DebugTime.Speed;
            long wholeMs = (long)_timeAccumulator;
            if (wholeMs != 0)
            {
                pastTimeMillTime += wholeMs;
                _timeAccumulator -= wholeMs;
            }

            if (_timeTick > 1f)
            {
                _timeTick = 0f;
                EnergyManager.UpdateEnergyTimeStamp();
            }
            else
            {
                _timeTick += Time.deltaTime;
            }
        }

        private void InitSoundSettings()
        {
            Framework.GameRoot.Sound.Mute("Music", ProxyManager.UserProxy.IsMediaMuted((int)Media.music));
            Framework.GameRoot.Sound.Mute("Sound", ProxyManager.UserProxy.IsMediaMuted((int)Media.voice));
        }

        public void StartGame()
        {
            _isInit = true;
            InitSoundSettings();
        }

        public void SetServerTime(long timeStamp)
        {
            pastTimeMillTime = timeStamp > 0 ? timeStamp : TimeUtils.GetTimeStampOfMilliseconds();
        }

        public int GetTimeStampOfSeconds()
        {
            // 没有服务器时间时用 DebugTime 的虚拟时钟兜底（它带倍速），偏移统一在这里叠加
            long nowMs = pastTimeMillTime > 0 ? pastTimeMillTime : DebugTime.NowMilliseconds;
            return (int)(nowMs / 1000 + DebugTime.OffsetSeconds);
        }
    }
}