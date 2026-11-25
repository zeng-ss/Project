using System;
using System.Collections;
using CasualGame;
using Custom.Activity;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace Framework
{
    /// <summary>
    /// 游戏启动与场景切换流程。
    /// </summary>
    public class GameFlow : Singleton<GameFlow>
    {
        /// <summary>当前所在场景名（对应 Constant.Scene）。</summary>
        public static string CurrentSceneName { get; private set; } = string.Empty;

        public static string PreviousSceneName { get; private set; } = string.Empty;

        /// <summary>流程是否正在跑，防止重复启动。</summary>
        public bool IsBooting { get; private set; }

        private MonoBehaviour _runner;

        // 对局场景（Additive 加载）的句柄，回主界面时要卸掉，否则下次进来还是上一局的残局
        private AsyncOperationHandle<SceneInstance> _gameSceneHandle;

        /// <summary>由 GameRoot 在 Awake 里调用一次。</summary>
        public void Boot(MonoBehaviour runner)
        {
            _runner = runner;

            if (IsBooting) return;
            IsBooting = true;
            _runner.StartCoroutine(BootRoutine());
        }

        private IEnumerator BootRoutine()
        {
            Application.targetFrameRate = 60;

            // 1. 语言、音量
            LocalizationMgr.Instance.Load(SettingMgr.Instance.GetString(Constant.Setting.Language, null));
            GameRoot.Sound.SetVolume("Music", 1f);
            GameRoot.Sound.SetVolume("Sound", 1f);

            // 1.5 TMP 设置：必须在任何界面打开之前注入，否则 TMP 文本初始化不完整（文字不显示）
            TMPHelper.LoadSettingsDefault();

            // 2. 启动页
            LaunchPage.ChangeLaunchState(LaunchStatus.Launch);

            // 3. 预载
            yield return PreloadRoutine();

            // 4. 预载完成，把启动页进度条推到满，等动画播完
            LaunchPage.SetLaunchFullProcess();
            while (!LaunchPage.IsLaunchAnimationFinish())
            {
                yield return null;
            }

            // 5. 进入游戏
            GameManager.Instance.StartGame();
            LaunchPage.CloseUI();
            PlaySoundManager.Instance.Init();
            PlaySoundManager.Instance.PlayBgm();
            DateTimeHelper.Login();
            TopcoverForm.InitForm();

            CurrentSceneName = Constant.Scene.Home;

            UIMgr.Instance.OpenUIForm(UIFormType.UIMainForm);

            IsBooting = false;
        }

        /// 预载配置表、资源 ID 表、预热池与玩家数据
        private IEnumerator PreloadRoutine()
        {
            // 配置表
            GameRoot.Config.LoadAll();
            AvatarCatalog.LoadInstanceAsync().Forget();

            // 资源 ID 表：音效、界面等都靠它把 id 映射成资源路径
            bool done = false;
            GameRoot.Res.LoadAssetAsync<TextAsset>("Assets/Game/Configs/ResourcesIdentification.bytes", asset =>
            {
                if (asset == null)
                {
                    Debug.LogError("[GameFlow] 资源 ID 表加载失败，音效/界面路径将无法解析。");
                }
                else
                {
                    ResourceIdentificationTool.Instance.InitResourceIdentificationInfos(asset);
                }

                done = true;
            });
            while (!done) yield return null;

            // 预热对象池
            done = false;
            GameRoot.Res.LoadAssetAsync<PrewarmPoolData>("Assets/Game/Configs/PrewarmPoolData.asset", asset =>
            {
                PrewarmPoolHandler.Instance.InitPrewarmPool(asset);
                done = true;
            });
            while (!done) yield return null;

            // 玩家数据
            done = false;
            ProxyManager.Instance.InitProxy(() => done = true);
            while (!done) yield return null;

            ActivityManager.Instance.Initialize();
            ProxyManager.Instance.OnDataTableLoaded();

            Debug.Log("[GameFlow] 预载完成。");
        }

        /// <summary>切换场景并记录场景名。</summary>
        public void SwitchScene(string sceneName, Action onComplete = null)
        {
            if (CurrentSceneName == sceneName)
            {
                onComplete?.Invoke();
                return;
            }

            _runner.StartCoroutine(SwitchSceneRoutine(sceneName, onComplete));
        }

        private IEnumerator SwitchSceneRoutine(string sceneName, Action onComplete)
        {
            PreviousSceneName = CurrentSceneName;
            var handle = Addressables.LoadSceneAsync(sceneName,
                sceneName == Constant.Scene.MyGame ? LoadSceneMode.Additive : LoadSceneMode.Single);
            yield return handle;

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[SceneMgr] 场景加载失败: {sceneName} - {handle.OperationException}");
                onComplete?.Invoke();
                yield break;
            }

            if (sceneName == Constant.Scene.MyGame) _gameSceneHandle = handle;

            CurrentSceneName = sceneName;
            Resources.UnloadUnusedAssets();
            onComplete?.Invoke();
        }

        /// <summary>
        /// 卸载 Additive 加载的对局场景。回主界面时调用，保证下次进对局是全新的一关
        /// （否则容器/道路上的杯子会保留上一局的中间状态）。
        /// </summary>
        public void UnloadScene(string sceneName, Action onComplete = null)
        {
            if (CurrentSceneName != sceneName)
            {
                onComplete?.Invoke();
                return;
            }

            if (_runner == null)
            {
                onComplete?.Invoke();
                return;
            }

            _runner.StartCoroutine(UnloadSceneRoutine(onComplete));
        }

        private IEnumerator UnloadSceneRoutine(Action onComplete)
        {
            if (_gameSceneHandle.IsValid())
            {
                var handle = Addressables.UnloadSceneAsync(_gameSceneHandle);
                yield return handle;
                _gameSceneHandle = default;
            }

            CurrentSceneName = string.Empty;
            Resources.UnloadUnusedAssets();
            onComplete?.Invoke();
        }
    }
}