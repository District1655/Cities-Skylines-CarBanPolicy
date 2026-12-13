using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static int s_consumptionPatchCount;
        private static int s_firePatchCount;

        internal static void RegisterConsumptionAndFirePatches(Harmony harmony)
        {
            s_consumptionPatchCount = 0;
            s_firePatchCount = 0;
            var consumptionPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroConsumptionRatesPostfix", BindingFlags.Static | BindingFlags.NonPublic));
            var rateZeroPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroIntResultPostfix", BindingFlags.Static | BindingFlags.NonPublic));
            var firePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroFireParametersPostfix", BindingFlags.Static | BindingFlags.NonPublic));

            foreach (Type type in GetLoadedBuildingTypes())
            {
                MethodInfo[] methods;
                try { methods = type.GetMethods(PollutionMethodFlags | BindingFlags.DeclaredOnly); }
                catch { continue; }

                foreach (MethodInfo method in methods)
                {
                    try
                    {
                        if (method.Name == "GetConsumptionRates" && method.ReturnType == typeof(void))
                        {
                            if (SafePatch(harmony, method, null, consumptionPre)) s_consumptionPatchCount++;
                        }
                        else if ((method.Name == "GetElectricityRate" || method.Name == "GetWaterRate" || method.Name == "GetGarbageRate")
                            && method.ReturnType == typeof(int))
                        {
                            if (SafePatch(harmony, method, null, rateZeroPost)) s_consumptionPatchCount++;
                        }
                        else if (method.Name == "GetFireParameters" && method.ReturnType == typeof(bool))
                        {
                            if (SafePatch(harmony, method, null, firePre)) s_firePatchCount++;
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[CarBanPolicy] 消耗/火灾补丁扫描跳过 " + type.FullName + "::" + method.Name + ": " + e.Message);
                    }
                }
            }

            Debug.Log("[CarBanPolicy] 水电/污水/垃圾实际产生与请求入口挂钩 " + s_consumptionPatchCount
                + " 个方法，火灾参数挂钩 " + s_firePatchCount + " 个方法。");
        }

        private static bool NoUtilitiesActive()
        {
            return s_cachedNoUtilities || s_cachedNoProblems;
        }

        private static void ZeroConsumptionRatesPostfix(
            ref int electricityConsumption,
            ref int waterConsumption,
            ref int sewageAccumulation,
            ref int garbageAccumulation)
        {
            // 在原算法写完引用参数后清零；收入、邮件等无关结果保持原样。
            if (NoUtilitiesActive())
            {
                electricityConsumption = 0;
                waterConsumption = 0;
                sewageAccumulation = 0;
            }
            if (s_cachedNoGarbage || s_cachedNoProblems)
            {
                garbageAccumulation = 0;
            }
        }

        private static void ZeroIntResultPostfix(MethodBase __originalMethod, ref int __result)
        {
            string name = __originalMethod.Name;
            if ((name == "GetElectricityRate" || name == "GetWaterRate") && NoUtilitiesActive())
            {
                __result = 0;
            }
            else if (name == "GetGarbageRate" && (s_cachedNoGarbage || s_cachedNoProblems))
            {
                __result = 0;
            }
        }

        private static void ZeroFireParametersPostfix(ref int fireHazard)
        {
            if (s_cachedNoFire) fireHazard = 0;
        }
    }
}
