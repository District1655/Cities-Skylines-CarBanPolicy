using System.Reflection;
using HarmonyLib;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        /// <summary>无污染无噪音：源头归零，建筑根本不往外吐污染/噪音。</summary>
        private static bool ZeroPollutionPrefix(ref int ground, ref int noise)
        {
            if (s_cachedNoPollution || s_cachedNoProblems)
            {
                ground = 0;
                noise = 0;
                return false;
            }
            return true;
        }

        private static bool BuildingAnarchyPrefix(ref bool __result)
        {
            if (BuildingAnarchy != null && BuildingAnarchy.value)
            {
                __result = true;
                return false;
            }
            return true;
        }

        private static bool VehicleSkipPrefix()
        {
            return !s_cachedVehicleNoCollision;
        }

        /// <summary>DisableCollisionCheck 返回 true = 关掉碰撞检测，所以无碰撞时要给 true。</summary>
        private static bool VehicleCollisionPrefix(ref bool __result)
        {
            if (s_cachedVehicleNoCollision)
            {
                __result = true;
                return false;
            }
            return true;
        }

        /// <summary>CheckOverlap 返回 true = 前方有重叠(有车) → 车会停下等待。
        /// 无碰撞时必须给 false，否则全城车辆都以为被挡住、原地卡死，路径单元只借不还，把 262144 池子吃满。</summary>
        private static bool VehicleNoOverlapPrefix(ref bool __result)
        {
            if (s_cachedVehicleNoCollision)
            {
                __result = false;
                return false;
            }
            return true;
        }

        private static void PatchProbability(Harmony harmony, string methodName)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var prefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ProbabilityPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (var m in typeof(ResidentAI).GetMethods(flags))
            {
                if (m.Name != methodName || m.ReturnType != typeof(int))
                {
                    continue;
                }
                SafePatch(harmony,m, prefix, null);
            }
        }

        private static bool ProbabilityPrefix(ref int __result)
        {
            if (BanState.Active)
            {
                __result = 0;
                return false;
            }
            return true;
        }

    }
}