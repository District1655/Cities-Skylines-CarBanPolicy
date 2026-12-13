using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using HarmonyLib;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static int s_pollutionPatchCount;
        private static int s_noisePatchCount;
        private static int s_waterPatchCount;
        private static int s_pollutionApplyCounter;
        private static bool s_pollutionCleanupQueued;

        private static readonly BindingFlags PollutionMethodFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        internal static void RegisterPollutionPatches(Harmony harmony)
        {
            s_pollutionPatchCount = 0;
            s_noisePatchCount = 0;
            s_waterPatchCount = 0;

            var ratesPrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroPollutionRatesPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (Type type in GetLoadedBuildingTypes())
            {
                MethodInfo[] methods;
                try { methods = type.GetMethods(PollutionMethodFlags | BindingFlags.DeclaredOnly); }
                catch { continue; }

                foreach (MethodInfo method in methods)
                {
                    try
                    {
                        if (method.Name == "GetPollutionRates" && method.ReturnType == typeof(void))
                        {
                            if (SafePatch(harmony, method, ratesPrefix)) s_pollutionPatchCount++;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[CarBanPolicy] 污染产生率扫描跳过 " + type.FullName + "::" + method.Name + ": " + e.Message);
                    }
                }
            }

            var netNoisePrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroNetNoisePrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (string typeName in new string[] { "NetAI", "RoadBaseAI", "TrainTrackBaseAI", "MetroTrackBaseAI" })
            {
                Type type = typeof(BuildingAI).Assembly.GetType(typeName);
                if (type == null) continue;
                foreach (MethodInfo method in type.GetMethods(PollutionMethodFlags | BindingFlags.DeclaredOnly))
                {
                    if (method.Name != "GetNoiseAccumulation" || method.ReturnType != typeof(void)) continue;
                    if (SafePatch(harmony, method, netNoisePrefix)) s_noisePatchCount++;
                }
            }

            var vehicleNoisePrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroVehicleNoisePrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (Type type in GetLoadedVehicleTypes())
            {
                MethodInfo method = type.GetMethod("GetNoiseLevel", PollutionMethodFlags | BindingFlags.DeclaredOnly);
                if (method != null && method.ReturnType == typeof(int))
                {
                    if (SafePatch(harmony, method, vehicleNoisePrefix)) s_noisePatchCount++;
                }
            }

            var eventNoisePrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroEventNoisePrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (Type type in GetLoadedEventTypes())
            {
                MethodInfo method = type.GetMethod("ModifyNoise", PollutionMethodFlags | BindingFlags.DeclaredOnly);
                if (method != null && method.ReturnType == typeof(void))
                {
                    if (SafePatch(harmony, method, eventNoisePrefix)) s_noisePatchCount++;
                }
            }

            var waterPollutionPrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroWaterPollutionRefPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            MethodInfo fetchWater = typeof(WaterManager).GetMethod("TryFetchWater", PollutionMethodFlags, null,
                new Type[] { typeof(ushort), typeof(int), typeof(int), typeof(byte).MakeByRefType() }, null);
            if (SafePatch(harmony, fetchWater, null, waterPollutionPrefix)) s_waterPatchCount++;

            MethodInfo checkWater = typeof(WaterManager).GetMethod("CheckWater", PollutionMethodFlags, null,
                new Type[] { typeof(Vector3), typeof(bool).MakeByRefType(), typeof(bool).MakeByRefType(), typeof(byte).MakeByRefType() }, null);
            if (SafePatch(harmony, checkWater, null, waterPollutionPrefix)) s_waterPatchCount++;

            Debug.Log("[CarBanPolicy] 污染扩展补丁：建筑产生率 " + s_pollutionPatchCount
                + "，道路/车辆/活动噪音 " + s_noisePatchCount + "，水体污染读数 " + s_waterPatchCount + "。");
        }

        private static IEnumerable<Type> GetLoadedBuildingTypes()
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type == null || typeof(BuildingAI).IsAssignableFrom(type)) yield return type;
                }
            }
        }

        private static IEnumerable<Type> GetLoadedVehicleTypes()
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type == null || typeof(VehicleAI).IsAssignableFrom(type)) yield return type;
                }
            }
        }

        private static IEnumerable<Type> GetLoadedEventTypes()
        {
            Type eventAIType = typeof(EventAI);
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type != null && eventAIType.IsAssignableFrom(type)) yield return type;
                }
            }
        }

        private static bool NoPollutionActive()
        {
            return s_cachedNoPollution || s_cachedNoProblems;
        }

        private static bool ZeroPollutionRatesPrefix(ref int groundPollution, ref int noisePollution)
        {
            if (NoPollutionActive())
            {
                groundPollution = 0;
                noisePollution = 0;
                return false;
            }
            return true;
        }

        private static bool ZeroNetNoisePrefix(ref int noiseAccumulation, ref float noiseRadius)
        {
            if (NoPollutionActive())
            {
                noiseAccumulation = 0;
                noiseRadius = 0f;
                return false;
            }
            return true;
        }

        private static bool ZeroVehicleNoisePrefix(ref int __result)
        {
            if (NoPollutionActive())
            {
                __result = 0;
                return false;
            }
            return true;
        }

        private static bool ZeroEventNoisePrefix(ref int accumulation, ref float range)
        {
            if (NoPollutionActive())
            {
                accumulation = 0;
                range = 0f;
                return false;
            }
            return true;
        }

        private static void ZeroWaterPollutionRefPrefix(ref byte waterPollution)
        {
            if (NoPollutionActive()) waterPollution = 0;
        }

        /// <summary>限频提高游戏自身的污染净化速率。Game Anarchy 对地面/水体使用同样入口。
        /// 不直接修改模拟线程正在读写的水体 Cell，也不阻断污水排放。</summary>
        internal static void TickPollutionCleanup()
        {
            if (!NoPollutionActive()) return;
            s_pollutionApplyCounter++;
            if (s_pollutionApplyCounter < 300 || s_pollutionCleanupQueued || !Singleton<SimulationManager>.exists) return;
            s_pollutionApplyCounter = 0;
            s_pollutionCleanupQueued = true;
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                s_pollutionCleanupQueued = false;
                ApplyPollutionCleanupOnSimulationThread();
            });
        }

        private static void ApplyPollutionCleanupOnSimulationThread()
        {
            if (!NoPollutionActive()) return;
            try
            {
                NaturalResourceManager natural = Singleton<NaturalResourceManager>.instance;
                if (natural != null) natural.AddPollutionDisposeRate(127);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 地面污染净化速率设置失败: " + e.Message);
            }

            try
            {
                TerrainManager terrain = Singleton<TerrainManager>.instance;
                if (terrain != null && terrain.WaterSimulation != null)
                {
                    terrain.WaterSimulation.AddPollutionDisposeRate(127);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 水体污染净化速率设置失败: " + e.Message);
            }

            try
            {
                ImmaterialResourceManager immaterial = Singleton<ImmaterialResourceManager>.instance;
                if (immaterial != null)
                {
                    immaterial.AddResource(ImmaterialResourceManager.Resource.NoisePollution, -100000);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 噪音资源清理失败: " + e.Message);
            }
        }
    }
}
