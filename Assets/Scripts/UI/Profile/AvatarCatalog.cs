using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Framework;
using UnityEngine;

namespace CasualGame
{
    [CreateAssetMenu(fileName = "AvatarCatalog", menuName = "CoffeeSort/Avatar Catalog")]
    public class AvatarCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public int id;
            public Sprite sprite;
            public int unlockLevel = 1;
            public bool IsUnlocked(int playerLevel) => playerLevel >= unlockLevel;
        }

        [SerializeField] private List<Entry> avatars = new();
        [SerializeField] private List<Entry> badges = new();

        public IReadOnlyList<Entry> Avatars => avatars;
        public IReadOnlyList<Entry> Badges => badges;

        public Entry GetAvatar(int id) => Find(avatars, id);
        public Entry GetBadge(int id) => Find(badges, id);

        public Sprite GetAvatarSprite(int id) => GetAvatar(id)?.sprite;
        public Sprite GetBadgeSprite(int id) => GetBadge(id)?.sprite;

        public int DefaultAvatarId => avatars.Count > 0 ? avatars[0].id : 0;

        private static Entry Find(List<Entry> list, int id) => list.FirstOrDefault(entry => entry.id == id);

        private static AvatarCatalog _instance;

        public static AvatarCatalog Instance => _instance;

        private static UniTask<AvatarCatalog> _loadTask; // 用于防止并发重复加载

        /// <summary>
        /// 异步加载并初始化单例（带防并发处理）
        /// </summary>
        public static async UniTaskVoid LoadInstanceAsync()
        {
            // 如果已经有了，直接返回
            if (_instance != null) return;

            // 如果正在加载中，等待那个任务完成，避免并发重复加载
            if (_loadTask.Status != UniTaskStatus.Pending)
            {
                _loadTask = GameRoot.Res.LoadAsset<AvatarCatalog>("AvatarCatalog");
            }

            _instance = await _loadTask;
        }
    }
}