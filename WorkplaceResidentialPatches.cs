using System;
using System.Reflection;
using ColossalFramework;
using HarmonyLib;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static void AdjustWorkplacePostfix(BuildingAI __instance,
            ref int workPlaceCount0, ref int workPlaceCount1, ref int workPlaceCount2, ref int workPlaceCount3)
        {
            ApplyWorkplaceRules(__instance, ref workPlaceCount0, ref workPlaceCount1, ref workPlaceCount2, ref workPlaceCount3);
        }

        private static void CalcWorkplacePostfix(BuildingAI __instance,
            ref int level0, ref int level1, ref int level2, ref int level3)
        {
            ApplyWorkplaceRules(__instance, ref level0, ref level1, ref level2, ref level3);
        }

        private static void ApplyWorkplaceRules(BuildingAI ai, ref int a, ref int b, ref int c, ref int d)
        {
            if (ai == null)
            {
                return;
            }
            var service = ServiceOf(ai);
            if (service == ItemClass.Service.Commercial)
            {
                if (ShopJobs3 != null && ShopJobs3.value)
                {
                    SetTotal(ref a, ref b, ref c, ref d, 3, true);
                    LogSample(service, a, b, c, d);
                }
            }
            else if (service == ItemClass.Service.Industrial)
            {
                if (IndustryCap3 != null && IndustryCap3.value)
                {
                    SetTotal(ref a, ref b, ref c, ref d, 3, false);
                    LogSample(service, a, b, c, d);
                }
            }
            else if (service == ItemClass.Service.Office)
            {
                if (OfficeEnabled != null && OfficeEnabled.value)
                {
                    int n = OfficeJobs != null ? Mathf.Clamp(OfficeJobs.value, 1, VALUE_MAX) : 12;
                    SetTotal(ref a, ref b, ref c, ref d, n, true);
                    LogSample(service, a, b, c, d);
                }
            }
        }

        private static void LogSample(ItemClass.Service service, int a, int b, int c, int d)
        {
            if (s_diagLeft <= 0)
            {
                return;
            }
            s_diagLeft--;
            Debug.Log(string.Format("[CarBanPolicy] 采样 {0}: 岗位分布 {1}/{2}/{3}/{4}", service, a, b, c, d));
        }

        private static Type s_ricoUnits;
        private static MethodInfo s_ricoRecalc;

        /// <summary>RICO 住宅的 CalculateHomeCount 后缀：直接覆盖结果。
        /// RICO 的 UI 提示、单元重建都调这个方法，所以改这里 UI 上的户数上限会立刻变。</summary>
        private static void RicoHomeCountPostfix(ref int __result)
        {
            if (ResidentialEnabled != null && ResidentialEnabled.value)
            {
                __result = Mathf.Clamp(Households.value, 1, VALUE_MAX);
            }
        }

        /// <summary>RICO 的 CitizenUnitUtils.EnsureCitizenUnits 是静态方法，第一个参数叫 instance。</summary>
        private static void RicoEnsureCitizenUnitsPrefix(BuildingAI instance, ref int homeCount)
        {
            EnsureCitizenUnitsPrefix(instance, ref homeCount);
        }

        [HarmonyPriority(Priority.Last)]
        private static void EnsureCitizenUnitsPrefix(BuildingAI __instance, ref int homeCount)
        {
            if (ResidentialEnabled == null || !ResidentialEnabled.value || __instance == null)
            {
                return;
            }
            if (ServiceOf(__instance) != ItemClass.Service.Residential)
            {
                return;
            }
            int n = Households != null ? Mathf.Clamp(Households.value, 1, VALUE_MAX) : 4;
            homeCount = n;
            if (s_diagLeft > 0)
            {
                s_diagLeft--;
                Debug.Log("[CarBanPolicy] 采样住宅: 户数设为 " + n);
            }
        }

        /// <summary>真正落地的一刀：在 CitizenManager.CreateUnits 里把 homeCount 改成我们的值，
        /// 不管上游是原版 CalculateHomeCount 还是 Realistic Population 算的，最后都按这个建户。</summary>
        private static void CreateUnitsPrefix(ref int homeCount, ushort building)
        {
            if (ResidentialEnabled == null || !ResidentialEnabled.value || homeCount <= 0 || building == 0)
            {
                return;
            }
            BuildingManager bm = Singleton<BuildingManager>.instance;
            if (bm == null)
            {
                return;
            }
            Building[] buf = bm.m_buildings.m_buffer;
            if (building >= buf.Length)
            {
                return;
            }
            BuildingInfo info = buf[building].Info;
            if (info == null || info.m_class == null || info.m_class.m_service != ItemClass.Service.Residential)
            {
                return;
            }
            int n = Mathf.Clamp(Households.value, 1, VALUE_MAX);
            if (homeCount == n)
            {
                return;
            }
            homeCount = n;
            if (s_diagLeft > 0)
            {
                s_diagLeft--;
                Debug.Log("[CarBanPolicy] CreateUnits 户数改写为 " + n + "（建筑 " + building + "）");
            }
        }

        private static ItemClass.Service ServiceOf(BuildingAI ai)
        {
            if (s_infoField == null)
            {
                s_infoField = FindInfoField();
            }
            if (s_infoField == null)
            {
                return ItemClass.Service.None;
            }
            var info = s_infoField.GetValue(ai) as BuildingInfo;
            if (info == null || info.m_class == null)
            {
                return ItemClass.Service.None;
            }
            return info.m_class.m_service;
        }

    }
}