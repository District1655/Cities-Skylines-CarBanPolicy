using System;
using System.Reflection;
using ColossalFramework;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static MethodInfo s_commercialCapacity;
        private static MethodInfo s_industrialIncoming;
        internal static bool s_cachedNoProblems;
        internal static bool s_cachedNoGarbage;
        internal static bool s_cachedNoCrime;
        internal static bool s_cachedNoDeath;
        internal static bool s_cachedNoUtilities;
        internal static bool s_cachedNoPollution;
        internal static bool s_cachedGoodsCheat;
        internal static bool s_cachedStopHearse;
        internal static bool s_cachedNoFire;
        internal static bool s_cachedBanPrivateCars;
        internal static bool s_cachedVehicleNoCollision;
        private static int s_settingsFrame;

        internal static void RefreshHotSettingCache()
        {
            s_cachedNoProblems = On(NoServiceProblems);
            s_cachedNoGarbage = On(NoGarbage);
            s_cachedNoCrime = On(NoCrime);
            s_cachedNoDeath = On(NoDeath);
            s_cachedNoUtilities = On(NoUtilities);
            s_cachedNoPollution = On(NoPollution);
            s_cachedGoodsCheat = On(NoGoodsFlowCheat);
            s_cachedStopHearse = On(StopHearseRequests);
            s_cachedNoFire = On(NoFire);
            s_cachedBanPrivateCars = On(BanPrivateCars);
            s_cachedVehicleNoCollision = On(VehicleNoCollision);
            UpdateSpeedControlActive();
            s_settingsFrame = 0;
        }

        internal static void TickHotSettingCache()
        {
            if (++s_settingsFrame < 30) return;
            RefreshHotSettingCache();
        }

        /// <summary>在原模拟产生收运/服务请求前先清空对应缓冲，避免请求和图标先生成再被清。</summary>
        private static void ServiceSimulationPrefix(ref Building buildingData)
        {
            bool all = s_cachedNoProblems;
            if (!all && !s_cachedNoGarbage && !s_cachedNoCrime && !s_cachedStopHearse && !s_cachedNoUtilities) return;
            if ((all || s_cachedNoGarbage) && buildingData.m_garbageBuffer != 0)
            {
                buildingData.m_garbageBuffer = 0;
            }
            if ((all || s_cachedNoCrime) && buildingData.m_crimeBuffer != 0)
            {
                buildingData.m_crimeBuffer = 0;
            }
            if (s_cachedStopHearse && buildingData.m_deathProblemTimer != 0)
            {
                buildingData.m_deathProblemTimer = 0;
            }
            if (all || s_cachedNoUtilities)
            {
                if (buildingData.m_waterProblemTimer != 0) buildingData.m_waterProblemTimer = 0;
                if (buildingData.m_electricityProblemTimer != 0) buildingData.m_electricityProblemTimer = 0;
                if (buildingData.m_heatingProblemTimer != 0) buildingData.m_heatingProblemTimer = 0;
                if (buildingData.m_waterBuffer != 255) buildingData.m_waterBuffer = 255;
                if (buildingData.m_electricityBuffer != 255) buildingData.m_electricityBuffer = 255;
                if (buildingData.m_sewageBuffer != 0) buildingData.m_sewageBuffer = 0;
            }
        }

        /// <summary>每个商业/工业/办公建筑自己的模拟调用结束后立即执行，不靠全城定时刷。
        /// 商业补货并清未售出积压；工业补原料并清产品积压；办公清服务输出积压。</summary>
        private static void ServiceSimulationDataPrefix(ref Building data)
        {
            ServiceSimulationPrefix(ref data);
        }

        private static void ServiceSimulationDataPostfix(BuildingAI __instance, ushort buildingID, ref Building data)
        {
            ServiceSimulationPostfix(__instance, buildingID, ref data);
        }

        private static void ServiceSimulationPostfix(BuildingAI __instance, ushort buildingID, ref Building buildingData)
        {
            bool all = s_cachedNoProblems;
            if (__instance == null || (!all && !s_cachedNoGarbage && !s_cachedNoCrime && !s_cachedNoDeath && !s_cachedNoUtilities && !s_cachedNoPollution && !s_cachedGoodsCheat))
            {
                return;
            }
            try
            {
                // 库存补满/产品清零会消除进货/出货 Transfer 请求，导致货车、货轮、货运火车无货可运。
                // 默认关闭；只有用户明确开启“无缺货/无积压（停止货物流转）”时才执行。
                if (s_cachedGoodsCheat)
                {
                    CommercialBuildingAI commercial = __instance as CommercialBuildingAI;
                if (commercial != null)
                {
                    if (s_commercialCapacity != null)
                    {
                        object[] args = new object[] { buildingID, buildingData };
                        int cap = (int)s_commercialCapacity.Invoke(commercial, args);
                        buildingData = (Building)args[1];
                        buildingData.m_customBuffer1 = (ushort)Mathf.Clamp(cap, 1, 65535);
                    }
                    buildingData.m_customBuffer2 = 0;
                }
                else if (__instance is IndustrialExtractorAI)
                {
                    buildingData.m_customBuffer2 = 0;
                }
                else if (__instance is IndustrialBuildingAI)
                {
                    if (s_industrialIncoming != null)
                    {
                        ParameterInfo[] incomingParams = s_industrialIncoming.GetParameters();
                        object[] incomingArgs = incomingParams.Length == 0 ? new object[0] : new object[] { buildingID };
                        TransferManager.TransferReason reason = (TransferManager.TransferReason)s_industrialIncoming.Invoke(__instance, incomingArgs);
                        int amount;
                        int max;
                        ((IndustrialBuildingAI)__instance).GetMaterialAmount(buildingID, ref buildingData, reason, out amount, out max);
                        buildingData.m_customBuffer1 = (ushort)Mathf.Clamp(max, 1, 65535);
                    }
                    buildingData.m_customBuffer2 = 0;
                }
                else if (__instance is OfficeBuildingAI)
                {
                    buildingData.m_customBuffer2 = 0;
                }
                }
                if (all)
                {
                    if (buildingData.m_garbageBuffer != 0) buildingData.m_garbageBuffer = 0;
                    if (buildingData.m_crimeBuffer != 0) buildingData.m_crimeBuffer = 0;
                    if (s_cachedStopHearse && buildingData.m_deathProblemTimer != 0) buildingData.m_deathProblemTimer = 0;
                    if (buildingData.m_problems.IsNotNone)
                    {
                        buildingData.m_problems = RemoveServiceProblems(buildingData.m_problems);
                    }
                    if (buildingData.m_incomingProblemTimer != 0) buildingData.m_incomingProblemTimer = 0;
                    if (buildingData.m_outgoingProblemTimer != 0) buildingData.m_outgoingProblemTimer = 0;
                    if (buildingData.m_workerProblemTimer != 0) buildingData.m_workerProblemTimer = 0;
                    if (buildingData.m_serviceProblemTimer != 0) buildingData.m_serviceProblemTimer = 0;
                    if (buildingData.m_healthProblemTimer != 0) buildingData.m_healthProblemTimer = 0;
                    if (buildingData.m_taxProblemTimer != 0) buildingData.m_taxProblemTimer = 0;
                    if (buildingData.m_majorProblemTimer != 0) buildingData.m_majorProblemTimer = 0;
                }
                else if (buildingData.m_problems.IsNotNone)
                {
                    if (s_cachedNoGarbage)
                    {
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems,
                            Notification.Problem1.Garbage | Notification.Problem1.LandfillFull | Notification.Problem1.WasteTransferFacilityFull);
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems,
                            Notification.Problem2.NoGarbageServicePoint | Notification.Problem2.PedestrianZoneHighGarbageTraffic);
                    }
                    if (s_cachedNoCrime)
                    {
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.Crime);
                    }
                    if (s_cachedNoDeath)
                    {
                        if (s_cachedStopHearse && buildingData.m_deathProblemTimer != 0) buildingData.m_deathProblemTimer = 0;
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.Death);
                    }
                    if (s_cachedNoUtilities)
                    {
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems,
                            Notification.Problem1.Electricity | Notification.Problem1.Water | Notification.Problem1.DirtyWater
                            | Notification.Problem1.Sewage | Notification.Problem1.Heating | Notification.Problem1.HeatingNotConnected);
                    }
                    if (s_cachedNoPollution)
                    {
                        buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems,
                            Notification.Problem1.Pollution | Notification.Problem1.Noise);
                    }
                }
            }
            catch (Exception e)
            {
                if (!s_serviceWarned)
                {
                    s_serviceWarned = true;
                    Debug.LogWarning("[CarBanPolicy] 服务需求源头处理异常（仅警告一次）: " + e.Message);
                }
            }
        }

        /// <summary>直接阻止警车请求。游戏原参数名是 data，不能写成 buildingData。</summary>
        private static bool HandleCrimePrefix(ref Building data)
        {
            if (s_cachedNoProblems || s_cachedNoCrime)
            {
                data.m_crimeBuffer = 0;
                data.m_problems = Notification.RemoveProblems(data.m_problems, Notification.Problem1.Crime);
                return false;
            }
            return true;
        }

        /// <summary>直接阻止灵车请求。</summary>
        private static bool HandleCrimeDataPrefix(ref Building data)
        {
            return HandleCrimePrefix(ref data);
        }

        private static bool HandleDeadPrefix(ref Building buildingData)
        {
            if (s_cachedStopHearse)
            {
                buildingData.m_deathProblemTimer = 0;
                buildingData.m_problems = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.Death);
                return false;
            }
            // 默认必须放行原 HandleDead：它生成运尸 Transfer 订单，火葬场才能收走遗体。
            return true;
        }

        private static bool HandleDeadDataPrefix(ref Building data)
        {
            return HandleDeadPrefix(ref data);
        }

        private static Notification.ProblemStruct RemoveServiceProblems(Notification.ProblemStruct problems)
        {
            problems = Notification.RemoveProblems(problems,
                Notification.Problem1.Garbage | Notification.Problem1.LandfillFull
                | Notification.Problem1.WasteTransferFacilityFull | Notification.Problem1.Crime
                | Notification.Problem1.Death | Notification.Problem1.Electricity
                | Notification.Problem1.Water | Notification.Problem1.DirtyWater
                | Notification.Problem1.Sewage | Notification.Problem1.Heating
                | Notification.Problem1.HeatingNotConnected | Notification.Problem1.ElectricityNotConnected
                | Notification.Problem1.WaterNotConnected | Notification.Problem1.NoCustomers
                | Notification.Problem1.NoResources | Notification.Problem1.NoGoods
                | Notification.Problem1.NoPlaceforGoods | Notification.Problem1.NoWorkers
                | Notification.Problem1.NoEducatedWorkers | Notification.Problem1.NoInputProducts
                | Notification.Problem1.TaxesTooHigh | Notification.Problem1.TooFewServices
                | Notification.Problem1.Pollution | Notification.Problem1.Noise);
            problems = Notification.RemoveProblems(problems,
                Notification.Problem2.NoGarbageServicePoint | Notification.Problem2.NoCargoServicePoint
                | Notification.Problem2.PedestrianZoneHighGarbageTraffic);
            return problems;
        }

        /// <summary>缺工人/缺高学历工人的问题在 HandleWorkers 内刚生成就移除，不修改真实员工数。</summary>
        private static void WorkersProblemPostfix(ref Building data)
        {
            if (!s_cachedNoProblems)
            {
                return;
            }
            if (data.m_problems.IsNotNone)
            {
                data.m_problems = Notification.RemoveProblems(data.m_problems,
                    Notification.Problem1.NoWorkers | Notification.Problem1.NoEducatedWorkers);
            }
            if (data.m_workerProblemTimer != 0) data.m_workerProblemTimer = 0;
        }

        private static void WorkersProblemBuildingPostfix(ref Building buildingData)
        {
            WorkersProblemPostfix(ref buildingData);
        }

        private static bool s_serviceWarned;
    }
}