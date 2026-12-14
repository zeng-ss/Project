#if UNITY_EDITOR
using CasualGame;
using CasualGame.CoffeeAway;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameEditorTools
{
    /// <summary>
    /// 顶部主工具栏（Window > General > Main Toolbar）上的调试按钮 + 调试小窗口。
    ///
    /// 说明：Game 视图的工具栏没法直接挂自定义元素 —— Unity 的 GameView 类型是 internal，
    /// 写 [EditorToolbarElement(id, typeof(GameView))] 会直接编译报错（CS0122）。
    /// 所以这里走 Unity 6 公开的 MainToolbar 接口，按钮在 Play 按钮同一条工具条上，切换场景/Game 视图都在。
    /// </summary>
    internal static class GameDebugState
    {
        private const string LevelKey = "CoffeeAway.Debug.Level";

        public static float Level
        {
            get => SessionState.GetFloat(LevelKey, 1f);
            set => SessionState.SetFloat(LevelKey, Mathf.Max(1f, value));
        }

        public static int LevelInt => Mathf.Max(1, Mathf.RoundToInt(Level));

        public static bool Playing => Application.isPlaying;

        public static void SyncLevelFromGame()
        {
            if (!Playing) return;
            Level = ProxyManager.UserProxy.GameLevel + 1;
            MainToolbar.Refresh("CoffeeAway/Level");
        }

        public static void JumpToLevel()
        {
            if (!Playing) return;

            ProxyManager.UserProxy.SetGameLevel(LevelInt - 1);
            SceneHelper.LoadGameScene();
            MainToolbar.Refresh("CoffeeAway/Level");
        }

        public static void RestartLevel()
        {
            if (!Playing) return;
            SceneHelper.LoadGameScene();
        }

        public static void AddCoins(int count)
        {
            if (!Playing) return;

            ProxyManager.UserProxy.AddItem((int)ItemType.Coin, count);
            ProxyManager.UserProxy.NotifyCurrency((int)ItemType.Coin);
        }

        public static void AddEnergy(int count)
        {
            if (!Playing) return;
            EnergyManager.AddEnergy(count);
        }
    }

    // ---------------------------------------------------------------- 主工具栏元素

    [InitializeOnLoad]
    internal static class GameDebugToolbar
    {
        private static readonly string[] ElementPaths =
        {
            "CoffeeAway/Level", "CoffeeAway/Go", "CoffeeAway/Restart", "CoffeeAway/Coin"
        };

        static GameDebugToolbar()
        {
            // Play 状态变了要重刷，按钮的 enabled / 关卡号都是建元素时取的
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode) GameDebugState.SyncLevelFromGame();
                else if (state == PlayModeStateChange.ExitingPlayMode) { }
                foreach (string path in ElementPaths) MainToolbar.Refresh(path);
            };
        }

        [MainToolbarElement("CoffeeAway/Level", defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement LevelButton()
        {
            var content = new MainToolbarContent($"Lv {GameDebugState.LevelInt}", "调试关卡：点击打开调试窗口");
            return new MainToolbarButton(content, () => GameDebugWindow.OpenAndFocus());
        }

        [MainToolbarElement("CoffeeAway/Go", defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement GoButton()
        {
            var content = new MainToolbarContent("跳关", "按当前关卡号重开（Play 模式生效）");
            return new MainToolbarButton(content, GameDebugState.JumpToLevel) { enabled = GameDebugState.Playing };
        }

        [MainToolbarElement("CoffeeAway/Restart", defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement RestartButton()
        {
            var content = new MainToolbarContent("重开", "重开当前关卡（Play 模式生效）");
            return new MainToolbarButton(content, GameDebugState.RestartLevel) { enabled = GameDebugState.Playing };
        }

        [MainToolbarElement("CoffeeAway/Coin", defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement CoinButton()
        {
            var content = new MainToolbarContent("+100 金", "调试：加 100 金币（Play 模式生效）");
            return new MainToolbarButton(content, () => GameDebugState.AddCoins(100)) { enabled = GameDebugState.Playing };
        }
    }

    // ---------------------------------------------------------------- 调试窗口

    internal class GameDebugWindow : EditorWindow
    {
        private string _levelText;

        [MenuItem("Tools/调试/游戏调试窗口 %#G")]
        public static void OpenAndFocus()
        {
            var window = GetWindow<GameDebugWindow>("调试");
            window.minSize = new Vector2(260f, 150f);
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            _levelText = GameDebugState.LevelInt.ToString();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            GameDebugState.SyncLevelFromGame();
            _levelText = GameDebugState.LevelInt.ToString();
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField(Application.isPlaying ? "运行中" : "非运行状态（按钮不生效）");

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("关卡", GUILayout.Width(36f));
            _levelText = EditorGUILayout.TextField(_levelText);
            if (GUILayout.Button("跳转", GUILayout.Width(56f)))
            {
                ApplyLevel();
                GameDebugState.JumpToLevel();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("重开本关")) GameDebugState.RestartLevel();
            if (GUILayout.Button("← 上一关")) StepLevel(-1);
            if (GUILayout.Button("下一关 →")) StepLevel(1);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4f);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("金币 +100")) GameDebugState.AddCoins(100);
            if (GUILayout.Button("金币 +1000")) GameDebugState.AddCoins(1000);
            if (GUILayout.Button("能量 +30")) GameDebugState.AddEnergy(30);
            EditorGUILayout.EndHorizontal();
        }

        private void ApplyLevel()
        {
            if (!int.TryParse(_levelText, out int level)) return;

            GameDebugState.Level = Mathf.Max(1, level);
            _levelText = GameDebugState.LevelInt.ToString();
            MainToolbar.Refresh("CoffeeAway/Level");
        }

        private void StepLevel(int delta)
        {
            if (Application.isPlaying)
            {
                if (delta < 0) ProxyManager.UserProxy.SetGameLevel(Mathf.Max(0, ProxyManager.UserProxy.GameLevel - 1));
                else ProxyManager.UserProxy.AddGameLevel();
                GameDebugState.SyncLevelFromGame();
                SceneHelper.LoadGameScene();
                _levelText = GameDebugState.LevelInt.ToString();
                return;
            }

            ApplyLevel();
            int next = Mathf.Max(1, GameDebugState.LevelInt + delta);
            GameDebugState.Level = next;
            _levelText = next.ToString();
            MainToolbar.Refresh("CoffeeAway/Level");
        }
    }
}
#endif
