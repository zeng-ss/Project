//------------------------------------------------------------
// File : PoolPrefabBase.cs
// Desc : 
//------------------------------------------------------------
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CasualGame
{

    public abstract class BaseUnitObject : MonoBehaviour
    {
        [HideInInspector] public int AssetId;

        public int PoolCount = 0;

        public virtual void OnInit(PrefabPool ppm)
        {
        }

        public virtual void OnSpawn(PrefabPool ppm)
        {
        }

        public virtual void OnDeSpawn(PrefabPool ppm)
        {
        }

        public int GetAssetIdByName()
        {
            var splits = name.Split("#");
            if (splits.Length == 2)
                return int.Parse(splits[1]);
            return 0;
        }
    }
}