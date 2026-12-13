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
        // ================= 补丁 =================
        private static bool SafePatch(Harmony harmony, MethodBase original, HarmonyMethod prefix = null,
            HarmonyMethod postfix = null, HarmonyMethod finalizer = null)
        {
            if (original == null) return false;
            string key = original.DeclaringType.FullName + "::" + original.Name + "("
                + string.Join(",", Array.ConvertAll(original.GetParameters(), p => p.ParameterType.FullName)) + ")"
                + "|pre=" + (prefix == null || prefix.method == null ? "" : prefix.method.Name)
                + "|post=" + (postfix == null || postfix.method == null ? "" : postfix.method.Name)
                + "|fin=" + (finalizer == null || finalizer.method == null ? "" : finalizer.method.Name);
            if (s_appliedPatchKeys.Contains(key)) return true;
            try
            {
                harmony.Patch(original, prefix, postfix, null, finalizer);
                s_appliedPatchKeys.Add(key);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 单独补丁失败，已跳过且不影响其他功能："
                    + original.DeclaringType.FullName + "::" + original.Name + " -> " + e.Message);
                return false;
            }
        }

        internal static void TryPatch()
        {
            // 不按 s_patched 直接返回：OnLevelLoaded 时 RICO/TMPE 等 MOD 程序集才已加载。
            // SafePatch 会按目标方法和补丁方法去重，因此重复调用不会重复挂同一个补丁。
            try
            {
                var harmony = s_harmony ?? (s_harmony = new Harmony("CarBanPolicy.patches"));
                RefreshHotSettingCache();

                PatchProbability(harmony, "GetCarProbability");
                PatchProbability(harmony, "GetElectricCarProbability");

                var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

                var adjustPatch = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("AdjustWorkplacePostfix", BindingFlags.Static | BindingFlags.NonPublic));
                var baseAdjust = typeof(PrivateBuildingAI).GetMethod("AdjustWorkplaceCount", flags);
                if (baseAdjust != null)
                {
                    SafePatch(harmony,baseAdjust, null, adjustPatch);
                }

                var calcPatch = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CalcWorkplacePostfix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (var t in new[] { typeof(CommercialBuildingAI), typeof(IndustrialBuildingAI), typeof(OfficeBuildingAI) })
                {
                    var m = t.GetMethod("CalculateWorkplaceCount", flags);
                    if (m != null)
                    {
                        SafePatch(harmony,m, null, calcPatch);
                    }
                }

                var ensure = typeof(BuildingAI).GetMethod("EnsureCitizenUnits", flags);
                var createUnits = typeof(CitizenManager).GetMethod("CreateUnits", flags);
                if (createUnits != null)
                {
                    var cuPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CreateUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                    SafePatch(harmony,createUnits, cuPre, null);
                    Debug.Log("[CarBanPolicy] 已挂钩 CitizenManager.CreateUnits（住宅户数最终生效点）。");
                }
                else
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 CitizenManager.CreateUnits。");
                }
                if (ensure != null)
                {
                    var pre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("EnsureCitizenUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                    SafePatch(harmony,ensure, pre, null);
                }

                // 建筑无碰撞
                var ignorePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("BuildingAnarchyPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var aiIgnore = typeof(BuildingAI).GetMethod("IgnoreBuildingCollision", flags);
                if (aiIgnore != null)
                {
                    SafePatch(harmony,aiIgnore, ignorePre, null);
                }
                var infoIgnore = typeof(BuildingInfo).GetMethod("IgnoreBuildingCollision", flags);
                if (infoIgnore != null)
                {
                    SafePatch(harmony,infoIgnore, ignorePre, null);
                }

                // 车辆无碰撞。注意两个 bool 方法语义相反：
                //   DisableCollisionCheck=true 表示"禁用检测"（无碰撞 → true）
                //   CheckOverlap=true 表示"检测到重叠"（无碰撞 → false，否则车辆会全部卡死）
                var collPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("VehicleCollisionPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var noOverlapPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("VehicleNoOverlapPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var collSkip = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("VehicleSkipPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var vehFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                int collCount = 0;
                foreach (var cm in typeof(CarAI).GetMethods(vehFlags))
                {
                    if (cm.Name != "DisableCollisionCheck" && cm.Name != "CheckOverlap")
                    {
                        continue;
                    }
                    try
                    {
                        if (cm.Name == "CheckOverlap")
                        {
                            if (cm.ReturnType == typeof(bool))
                            {
                                SafePatch(harmony,cm, noOverlapPre, null);
                            }
                            else
                            {
                                SafePatch(harmony,cm, collSkip, null);
                            }
                        }
                        else
                        {
                            SafePatch(harmony,cm, collPre, null);
                        }
                        collCount++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[CarBanPolicy] 挂 " + cm.Name + " 失败: " + e.Message);
                    }
                }
                Debug.Log("[CarBanPolicy] 车辆无碰撞补丁挂钩 " + collCount + " 个方法（CheckOverlap 返回 false=无重叠）。");
                RegisterVehicleRuntimePatches(harmony);

                // 市民：学历随机化 + 不死亡
                var createPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CreateCitizenPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                int citizenCreateHooks = 0;
                foreach (MethodInfo createMethod in typeof(CitizenManager).GetMethods(flags))
                {
                    if (createMethod.Name != "CreateCitizen") continue;
                    ParameterInfo[] cps = createMethod.GetParameters();
                    if (cps.Length != 4 && cps.Length != 5) continue;
                    if (cps[0].ParameterType != typeof(uint).MakeByRefType()) continue;
                    if (SafePatch(harmony, createMethod, null, createPost)) citizenCreateHooks++;
                }
                if (citizenCreateHooks == 0)
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 CitizenManager.CreateCitizen，学历随机化不可用。");
                }
                else
                {
                    Debug.Log("[CarBanPolicy] 学历随机化已挂钩 CreateCitizen " + citizenCreateHooks + " 个重载。");
                }

                var diePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("DiePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var die = typeof(ResidentAI).GetMethod("Die", flags);
                if (die != null)
                {
                    SafePatch(harmony,die, diePre, null);
                }
                else
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 ResidentAI.Die，市民不死亡不可用。");
                }

                var freePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("PlacementFreePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (var tt in new[] { typeof(PropTool), typeof(TreeTool) })
                {
                    var check = tt.GetMethod("CheckPlacementErrors", flags);
                    if (check != null && SafePatch(harmony, check, freePre))
                    {
                        Debug.Log("[CarBanPolicy] 已挂钩 " + tt.Name + ".CheckPlacementErrors");
                    }
                }
                var freeVoidPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("PlacementFreeVoidPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (var instanceType in new[] { typeof(PropInstance), typeof(TreeInstance) })
                {
                    var overlap = instanceType.GetMethod("CheckOverlap", flags);
                    if (overlap != null) SafePatch(harmony, overlap, freeVoidPre);
                }

                // 区域收入倍率：只挂 6 参的末端 AddResource——3/4/5 参重载内部都转调它，挂多了会重复放大
                var taxSvcPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("TaxIncomeServicePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                int taxHooks = 0;
                foreach (var am in typeof(EconomyManager).GetMethods(vehFlags))
                {
                    if (am.Name != "AddResource")
                    {
                        continue;
                    }
                    var ps = am.GetParameters();
                    if (ps.Length != 6 || !Array.Exists(ps, p => p.ParameterType == typeof(ItemClass.Service)))
                    {
                        continue;
                    }
                    try
                    {
                        SafePatch(harmony,am, taxSvcPre, null);
                        taxHooks++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[CarBanPolicy] 挂 AddResource 失败: " + e.Message);
                    }
                }
                Debug.Log("[CarBanPolicy] 收入倍率补丁挂钩 " + taxHooks + " 个方法（应为 1）。");

                // 给 TM:PE 的每帧入口加异常兜底：它自身偶发空引用会中断整帧模拟，这里吞掉并只警告一次
                try
                {
                    Type tmpeType = null;
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (asm.GetName().Name == "TrafficManager")
                        {
                            tmpeType = asm.GetType("TrafficManager.Lifecycle.ThreadingExtension");
                            break;
                        }
                    }
                    if (tmpeType != null)
                    {
                        var frame = tmpeType.GetMethod("OnBeforeSimulationFrame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (frame != null)
                        {
                            var fin = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("TmpeFrameFinalizer", BindingFlags.Static | BindingFlags.NonPublic));
                            SafePatch(harmony,frame, null, null, fin);
                            Debug.Log("[CarBanPolicy] 已给 TM:PE OnBeforeSimulationFrame 加异常兜底。");
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[CarBanPolicy] TM:PE 兜底补丁跳过: " + e.Message);
                }

                // 需求常满：把住宅/商业/办公工业三类需求计算直接顶到满值。
                int demandPatched = 0;
                var demandPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("FullDemandPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                string[] demandMethods = { "OnCalculateResidentialDemand", "OnCalculateCommercialDemand", "OnCalculateWorkplaceDemand" };
                foreach (string dn in demandMethods)
                {
                    MethodInfo dm = typeof(DemandWrapper).GetMethod(dn, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (dm != null)
                    {
                        SafePatch(harmony,dm, demandPre, null);
                        demandPatched++;
                    }
                }
                Debug.Log("[CarBanPolicy] 需求常满补丁挂钩 " + demandPatched + " 个方法（应为 3）。");

                // 无垃圾 / 无污染：挂到所有 BuildingAI 子类的产生源方法上，从根上不产生。
                int srcPatched = 0;
                var garbagePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroGarbagePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var pollPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ZeroPollutionPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (Type bt in typeof(BuildingAI).Assembly.GetTypes())
                {
                    if (bt == null || !typeof(BuildingAI).IsAssignableFrom(bt))
                    {
                        continue;
                    }
                    foreach (MethodInfo sm in bt.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        try
                        {
                            if ((sm.Name == "GetGarbageRate" || sm.Name == "GetGarbageAmount") && sm.ReturnType == typeof(int))
                            {
                                SafePatch(harmony,sm, garbagePre, null);
                                srcPatched++;
                            }
                            else if (sm.Name == "GetPollutionAccumulation" && sm.ReturnType == typeof(void))
                            {
                                SafePatch(harmony,sm, pollPre, null);
                                srcPatched++;
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                Debug.Log("[CarBanPolicy] 无垃圾/无污染源头补丁挂钩 " + srcPatched + " 个方法。");

                // 商业/工业/办公服务需求：在每次建筑模拟调用内直接处理库存、积压和报警。
                int servicePatched = 0;
                var servicePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ServiceSimulationPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var servicePost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ServiceSimulationPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] asmTypes;
                    try
                    {
                        asmTypes = asm.GetTypes();
                    }
                    catch
                    {
                        continue;
                    }
                    foreach (Type st in asmTypes)
                    {
                        if (st == null || !typeof(BuildingAI).IsAssignableFrom(st))
                        {
                            continue;
                        }
                        MethodInfo sim = st.GetMethod("SimulationStepActive", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                        if (sim == null)
                        {
                            continue;
                        }
                        try
                        {
                            ParameterInfo[] ps = sim.GetParameters();
                            bool usesData = ps.Length >= 2 && ps[1].Name == "data";
                            HarmonyMethod pre = usesData
                                ? new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ServiceSimulationDataPrefix", BindingFlags.Static | BindingFlags.NonPublic))
                                : servicePre;
                            HarmonyMethod post = usesData
                                ? new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ServiceSimulationDataPostfix", BindingFlags.Static | BindingFlags.NonPublic))
                                : servicePost;
                            if (SafePatch(harmony, sim, pre, post)) servicePatched++;
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning("[CarBanPolicy] 服务模拟补丁跳过 " + st.FullName + ": " + e.Message);
                        }
                    }
                }
                var workersPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("WorkersProblemPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                var workersBuildingPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("WorkersProblemBuildingPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                int workerPatched = 0;
                int commonRequestPatched = 0;
                var crimePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("HandleCrimePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var crimeDataPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("HandleCrimeDataPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var deadPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("HandleDeadPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var deadDataPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("HandleDeadDataPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (Type st in GetLoadedBuildingTypes())
                {
                    MethodInfo workers = st.GetMethod("HandleWorkers", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (workers != null)
                    {
                        ParameterInfo[] wps = workers.GetParameters();
                        bool workerUsesBuildingData = wps.Length >= 2 && wps[1].Name == "buildingData";
                        if (SafePatch(harmony, workers, null, workerUsesBuildingData ? workersBuildingPost : workersPost)) workerPatched++;
                    }

                    foreach (string requestName in new string[] { "HandleCrime", "HandleDead" })
                    {
                        MethodInfo request = st.GetMethod(requestName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                        if (request == null) continue;
                        ParameterInfo[] rps = request.GetParameters();
                        bool usesData = rps.Length >= 2 && rps[1].Name == "data";
                        if (requestName == "HandleCrime")
                        {
                            if (SafePatch(harmony, request, usesData ? crimeDataPre : crimePre)) commonRequestPatched++;
                        }
                        else
                        {
                            if (SafePatch(harmony, request, usesData ? deadDataPre : deadPre)) commonRequestPatched++;
                        }
                    }
                }
                s_commercialCapacity = typeof(CommercialBuildingAI).GetMethod("GetGoodsCapacity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                s_industrialIncoming = typeof(IndustrialBuildingAI).GetMethod("GetIncomingTransferReason", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Debug.Log("[CarBanPolicy] 全建筑服务需求源头补丁挂钩 " + servicePatched + " 个模拟方法，工人报警 " + workerPatched
                    + " 个方法，尸体/犯罪请求拦截 " + commonRequestPatched + " 个方法。");

                // RICO Revisited 适配：RICO 的建筑 AI 全是自己的子类（PloppableRICO.Growable*AI），
                // 户数走自己的 CalculateHomeCount、单元重建走 CitizenUnitUtils，原版补丁对它们不生效。
                try
                {
                    Type ricoResAI = null;
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        ricoResAI = asm.GetType("PloppableRICO.GrowableResidentialAI");
                        if (ricoResAI != null)
                        {
                            s_ricoUnits = asm.GetType("PloppableRICO.CitizenUnitUtils");
                            var homePost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("RicoHomeCountPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                            var ricoCalc = ricoResAI.GetMethod("CalculateHomeCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (ricoCalc != null)
                            {
                                SafePatch(harmony,ricoCalc, null, homePost);
                            }
                            if (s_ricoUnits != null)
                            {
                                s_ricoRecalc = s_ricoUnits.GetMethod("RecalculateCitizenUnits", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                var ricoEnsure = s_ricoUnits.GetMethod("EnsureCitizenUnits", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                if (ricoEnsure != null)
                                {
                                    SafePatch(harmony,ricoEnsure, new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("RicoEnsureCitizenUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic)), null);
                                }
                            }
                            int ricoWork = 0;
                            var workPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CalcWorkplacePostfix", BindingFlags.Static | BindingFlags.NonPublic));
                            string[] workNames = { "GrowableCommercialAI", "GrowableIndustrialAI", "GrowableOfficeAI", "GrowableExtractorAI" };
                            foreach (string wn in workNames)
                            {
                                Type wt = asm.GetType("PloppableRICO." + wn);
                                if (wt == null)
                                {
                                    continue;
                                }
                                MethodInfo wm = wt.GetMethod("CalculateWorkplaceCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                                if (wm != null)
                                {
                                    SafePatch(harmony,wm, null, workPost);
                                    ricoWork++;
                                }
                            }
                            Debug.Log("[CarBanPolicy] RICO 适配完成：住宅户数后缀 + 单元重建 " + (s_ricoRecalc != null ? "已接入" : "未找到") + "，岗位补丁 " + ricoWork + " 个。");
                            break;
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[CarBanPolicy] RICO 适配跳过: " + e.Message);
                }

                RegisterPollutionPatches(harmony);
                RegisterConsumptionAndFirePatches(harmony);

                s_infoField = FindInfoField();
                Debug.Log("[CarBanPolicy] v1.16 补丁注册流程完成。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 打补丁失败: " + e);
            }
        }
    }
}