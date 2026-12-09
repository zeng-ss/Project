using System;
using System.Collections.Generic;
using System.Reflection;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 玩法注册表：扫描所有带 [VehicleTrait] 的类，按 state.type 建索引。
    /// 新增一个玩法 = 新增一个 Trait 文件，这里和 SpawnFactory 都不用改。
    /// </summary>
    public static class VehicleTraitRegistry
    {
        private static Dictionary<int, Type> s_Map;

        public static void AttachFromStates(Vehicle vehicle, List<GameUnitStateData> states)
        {
            if (vehicle == null || states == null || states.Count == 0) return;

            EnsureMap();

            foreach (var state in states)
            {
                int id = state.Type != 0 ? state.Type : state.Id?.StateType ?? 0;
                if (!s_Map.TryGetValue(id, out Type traitType)) continue;

                var trait = (VehicleTrait)Activator.CreateInstance(traitType);
                trait.Init(vehicle, state);
                vehicle.AddTrait(trait);
            }
        }

        /// <summary>玩法要不要专用模型：返回第一个声明了 PrefabIndex 的玩法的池索引，没有就 -1。</summary>
        public static int GetPrefabIndex(List<GameUnitStateData> states)
        {
            if (states == null || states.Count == 0) return -1;

            EnsureMap();

            foreach (var state in states)
            {
                int id = state.Type != 0 ? state.Type : state.Id?.StateType ?? 0;
                if (!s_Map.TryGetValue(id, out Type traitType)) continue;

                var attr = traitType.GetCustomAttribute<VehicleTraitAttribute>();
                if (attr != null && attr.PrefabIndex >= 0) return attr.PrefabIndex;
            }

            return -1;
        }

        private static void EnsureMap()
        {
            if (s_Map != null) return;

            s_Map = new Dictionary<int, Type>();
            foreach (var type in typeof(VehicleTrait).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(VehicleTrait).IsAssignableFrom(type)) continue;

                var attr = type.GetCustomAttribute<VehicleTraitAttribute>();
                if (attr == null) continue;

                s_Map[attr.StateType] = type;
            }
        }
    }
}