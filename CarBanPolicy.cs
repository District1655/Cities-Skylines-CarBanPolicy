using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using ColossalFramework;
using ColossalFramework.Math;
using ICities;
using UnityEngine;
using HarmonyLib;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod : IUserMod
    {
        // ===== 设置键 =====
        internal const string KEY_BAN = "CarBanPolicy_BanPrivateCars";
        internal const string KEY_SHOP = "CarBanPolicy_ShopJobs3";
        internal const string KEY_IND = "CarBanPolicy_IndustryCap3";
        internal const string KEY_OFF_EN = "CarBanPolicy_OfficeEnabled";
        internal const string KEY_OFF_VAL = "CarBanPolicy_OfficeJobs";
        internal const string KEY_RES_EN = "CarBanPolicy_ResidentialEnabled";
        internal const string KEY_RES_VAL = "CarBanPolicy_Households";
        internal const string KEY_RADII = "CarBanPolicy_MaxRadii";
        internal const string KEY_NOUTIL = "CarBanPolicy_NoUtilities";
        internal const string KEY_NOGARB = "CarBanPolicy_NoGarbage";
        internal const string KEY_NOPOLL = "CarBanPolicy_NoPollution";
        internal const string KEY_NOCRIME = "CarBanPolicy_NoCrime";
        internal const string KEY_NODEATH = "CarBanPolicy_NoDeath";
        internal const string KEY_STOP_HEARSE = "CarBanPolicy_StopHearseRequests";
        internal const string KEY_NOPROB = "CarBanPolicy_NoServiceProblems";
        internal const string KEY_NO_GOODS_FLOW = "CarBanPolicy_NoGoodsFlowCheat";
        internal const string KEY_FULLDEMAND = "CarBanPolicy_FullDemand";
        internal const string KEY_BANARCHY = "CarBanPolicy_BuildingAnarchy";
        internal const string KEY_NOCOLL = "CarBanPolicy_VehicleNoCollision";
        internal const string KEY_VCAP = "CarBanPolicy_VehicleCapacity";
        internal const string KEY_SCAP = "CarBanPolicy_SchoolCapacity";
        internal const string KEY_HCAP = "CarBanPolicy_HealthCapacity";
        internal const string KEY_SPD_CAR = "CarBanPolicy_SpeedCar";
        internal const string KEY_SPD_PT = "CarBanPolicy_SpeedPT";
        internal const string KEY_SPD_SVC = "CarBanPolicy_SpeedService";
        internal const string KEY_SPD_CARGO = "CarBanPolicy_SpeedCargo";
        internal const string KEY_SPD_OTHER = "CarBanPolicy_SpeedOther";
        internal const string KEY_KMH_CAR = "CarBanPolicy_SpeedKmhCar";
        internal const string KEY_KMH_PT = "CarBanPolicy_SpeedKmhPT";
        internal const string KEY_KMH_SVC = "CarBanPolicy_SpeedKmhService";
        internal const string KEY_KMH_CARGO = "CarBanPolicy_SpeedKmhCargo";
        internal const string KEY_KMH_OTHER = "CarBanPolicy_SpeedKmhOther";
        internal const string KEY_KMH_PLANE = "CarBanPolicy_SpeedKmhPlane";
        internal const string KEY_NOFIRE = "CarBanPolicy_NoFire";
        internal const string KEY_AUTOBULL = "CarBanPolicy_AutoBulldoze";
        internal const string KEY_UNLOCK = "CarBanPolicy_UnlockEverything";
        internal const string KEY_ROADSPD = "CarBanPolicy_RoadNoLimit";
        internal const string KEY_ROADSPD_VAL = "CarBanPolicy_RoadSpeed";
        internal const string KEY_RANDCIT = "CarBanPolicy_RandomCitizens";
        internal const string KEY_NOCITDEATH = "CarBanPolicy_NoCitizenDeath";
        internal const string KEY_PROPTREE_FREE = "CarBanPolicy_PropTreeFree";
        internal const string KEY_TAX_RES = "CarBanPolicy_TaxResidential";
        internal const string KEY_TAX_COM = "CarBanPolicy_TaxCommercial";
        internal const string KEY_TAX_IND = "CarBanPolicy_TaxIndustrial";
        internal const string KEY_TAX_OFF = "CarBanPolicy_TaxOffice";

        internal static SavedBool BanPrivateCars;
        internal static SavedBool ShopJobs3;
        internal static SavedBool IndustryCap3;
        internal static SavedBool OfficeEnabled;
        internal static SavedInt OfficeJobs;
        internal static SavedBool ResidentialEnabled;
        internal static SavedInt Households;
        internal static SavedBool MaxRadii;
        internal static SavedBool NoUtilities;
        internal static SavedBool NoGarbage;
        internal static SavedBool NoPollution;
        internal static SavedBool NoCrime;
        internal static SavedBool NoDeath;
        internal static SavedBool StopHearseRequests;
        internal static SavedBool NoServiceProblems;
        internal static SavedBool NoGoodsFlowCheat;
        internal static SavedBool FullDemand;
        internal static SavedBool BuildingAnarchy;
        internal static SavedBool VehicleNoCollision;
        internal static SavedInt VehicleCapacity;
        internal static SavedInt SchoolCapacity;
        internal static SavedInt HealthCapacity;
        internal static SavedInt SpeedCar;
        internal static SavedInt SpeedPT;
        internal static SavedInt SpeedService;
        internal static SavedInt SpeedCargo;
        internal static SavedInt SpeedOther;
        internal static SavedInt KmhCar;
        internal static SavedInt KmhPT;
        internal static SavedInt KmhService;
        internal static SavedInt KmhCargo;
        internal static SavedInt KmhOther;
        internal static SavedInt KmhPlane;
        internal static SavedBool NoFire;
        internal static SavedBool AutoBulldoze;
        internal static SavedBool UnlockEverything;
        internal static SavedBool RoadNoLimit;
        internal static SavedInt RoadSpeed;
        internal static SavedBool RandomCitizens;
        internal static SavedBool NoCitizenDeath;
        internal static SavedBool PropTreeFree;
        internal static SavedInt TaxResidential;
        internal static SavedInt TaxCommercial;
        internal static SavedInt TaxIndustrial;
        internal static SavedInt TaxOffice;

        private const int VALUE_MAX = 50000;
        private const float RADIUS_MAX = 2000f;

        private static readonly string[] RadiusFieldNames = new string[]
        {
            "m_educationRadius", "m_healthCareRadius", "m_policeDepartmentRadius",
            "m_fireDepartmentRadius", "m_deathCareRadius", "m_collectRadius",
            "m_libraryRadius", "m_maintenanceRadius", "m_serviceRadius"
        };

        private class Backup
        {
            public FieldInfo Field;
            public object Target;
            public object Original;
        }

        private sealed class BackupKey
        {
            public readonly object Target;
            public readonly FieldInfo Field;
            public BackupKey(object target, FieldInfo field) { Target = target; Field = field; }
            public override bool Equals(object obj)
            {
                BackupKey other = obj as BackupKey;
                return other != null && ReferenceEquals(Target, other.Target) && Field == other.Field;
            }
            public override int GetHashCode()
            {
                return RuntimeHelpers.GetHashCode(Target) ^ Field.GetHashCode();
            }
        }

        private static readonly List<Backup> s_backup = new List<Backup>();
        private static readonly HashSet<BackupKey> s_backupKeys = new HashSet<BackupKey>();
        private static Harmony s_harmony;
        private static readonly BindingFlags FFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly HashSet<string> s_appliedPatchKeys = new HashSet<string>();
        private static FieldInfo s_infoField;
        private static int s_diagLeft = 4;
        internal static CarBanPolicyTicker Ticker;
        internal static bool s_modEnabled = true;

        public CarBanPolicyMod()
        {
            BanPrivateCars = new SavedBool(KEY_BAN, Settings.gameSettingsFile, false, true);
            ShopJobs3 = new SavedBool(KEY_SHOP, Settings.gameSettingsFile, false, true);
            IndustryCap3 = new SavedBool(KEY_IND, Settings.gameSettingsFile, false, true);
            OfficeEnabled = new SavedBool(KEY_OFF_EN, Settings.gameSettingsFile, false, true);
            OfficeJobs = new SavedInt(KEY_OFF_VAL, Settings.gameSettingsFile, 12, true);
            ResidentialEnabled = new SavedBool(KEY_RES_EN, Settings.gameSettingsFile, false, true);
            Households = new SavedInt(KEY_RES_VAL, Settings.gameSettingsFile, 4, true);
            MaxRadii = new SavedBool(KEY_RADII, Settings.gameSettingsFile, false, true);
            NoUtilities = new SavedBool(KEY_NOUTIL, Settings.gameSettingsFile, false, true);
            NoGarbage = new SavedBool(KEY_NOGARB, Settings.gameSettingsFile, false, true);
            NoPollution = new SavedBool(KEY_NOPOLL, Settings.gameSettingsFile, false, true);
            NoCrime = new SavedBool(KEY_NOCRIME, Settings.gameSettingsFile, false, true);
            NoDeath = new SavedBool(KEY_NODEATH, Settings.gameSettingsFile, false, true);
            StopHearseRequests = new SavedBool(KEY_STOP_HEARSE, Settings.gameSettingsFile, false, true);
            NoServiceProblems = new SavedBool(KEY_NOPROB, Settings.gameSettingsFile, false, true);
            NoGoodsFlowCheat = new SavedBool(KEY_NO_GOODS_FLOW, Settings.gameSettingsFile, false, true);
            FullDemand = new SavedBool(KEY_FULLDEMAND, Settings.gameSettingsFile, false, true);
            BuildingAnarchy = new SavedBool(KEY_BANARCHY, Settings.gameSettingsFile, false, true);
            VehicleNoCollision = new SavedBool(KEY_NOCOLL, Settings.gameSettingsFile, false, true);
            VehicleCapacity = new SavedInt(KEY_VCAP, Settings.gameSettingsFile, 0, true);
            SchoolCapacity = new SavedInt(KEY_SCAP, Settings.gameSettingsFile, 0, true);
            HealthCapacity = new SavedInt(KEY_HCAP, Settings.gameSettingsFile, 0, true);
            SpeedCar = new SavedInt(KEY_SPD_CAR, Settings.gameSettingsFile, 0, true);
            SpeedPT = new SavedInt(KEY_SPD_PT, Settings.gameSettingsFile, 0, true);
            SpeedService = new SavedInt(KEY_SPD_SVC, Settings.gameSettingsFile, 0, true);
            SpeedCargo = new SavedInt(KEY_SPD_CARGO, Settings.gameSettingsFile, 0, true);
            SpeedOther = new SavedInt(KEY_SPD_OTHER, Settings.gameSettingsFile, 0, true);
            KmhCar = new SavedInt(KEY_KMH_CAR, Settings.gameSettingsFile, 0, true);
            KmhPT = new SavedInt(KEY_KMH_PT, Settings.gameSettingsFile, 0, true);
            KmhService = new SavedInt(KEY_KMH_SVC, Settings.gameSettingsFile, 0, true);
            KmhCargo = new SavedInt(KEY_KMH_CARGO, Settings.gameSettingsFile, 0, true);
            KmhOther = new SavedInt(KEY_KMH_OTHER, Settings.gameSettingsFile, 0, true);
            KmhPlane = new SavedInt(KEY_KMH_PLANE, Settings.gameSettingsFile, 0, true);
            NoFire = new SavedBool(KEY_NOFIRE, Settings.gameSettingsFile, false, true);
            AutoBulldoze = new SavedBool(KEY_AUTOBULL, Settings.gameSettingsFile, false, true);
            UnlockEverything = new SavedBool(KEY_UNLOCK, Settings.gameSettingsFile, false, true);
            RoadNoLimit = new SavedBool(KEY_ROADSPD, Settings.gameSettingsFile, false, true);
            RoadSpeed = new SavedInt(KEY_ROADSPD_VAL, Settings.gameSettingsFile, 50, true);
            RandomCitizens = new SavedBool(KEY_RANDCIT, Settings.gameSettingsFile, false, true);
            NoCitizenDeath = new SavedBool(KEY_NOCITDEATH, Settings.gameSettingsFile, false, true);
            PropTreeFree = new SavedBool(KEY_PROPTREE_FREE, Settings.gameSettingsFile, false, true);
            TaxResidential = new SavedInt(KEY_TAX_RES, Settings.gameSettingsFile, 100, true);
            TaxCommercial = new SavedInt(KEY_TAX_COM, Settings.gameSettingsFile, 100, true);
            TaxIndustrial = new SavedInt(KEY_TAX_IND, Settings.gameSettingsFile, 100, true);
            TaxOffice = new SavedInt(KEY_TAX_OFF, Settings.gameSettingsFile, 100, true);
            InitReviewSettings();
        }

        public string Name
        {
            get { return "城市禁车政策 v1.16"; }
        }

        public string Description
        {
            get
            {
                return "自建整合模组：禁私家车、商店/工业/办公/住宅岗位人数、学校与医疗养老容量、公交载客量、水电垃圾污染犯罪死亡全免、覆盖范围最大化、建筑无碰撞、车辆无碰撞、加钱。全部局内即时生效。\n源码与更新：https://github.com/District1655/Cities-Skylines-CarBanPolicy";
            }
        }

        public void OnEnabled()
        {
            s_modEnabled = true;
            TryPatch();
        }

        public void OnDisabled()
        {
            s_modEnabled = false;
            try
            {
                RestoreAll();
                if (s_harmony != null) s_harmony.UnpatchAll("CarBanPolicy.patches");
                s_appliedPatchKeys.Clear();
                Debug.Log("[CarBanPolicy] 已禁用并恢复预制体数值、撤销补丁。");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 禁用恢复时出现异常: " + e.Message);
            }
        }

        // ================= 设置界面 =================
        // 设置界面已拆分到 SettingsUI.cs。

        internal static void EnableAll(bool v)
        {
            SavedBool[] all = new SavedBool[]
            {
                BanPrivateCars, ShopJobs3, IndustryCap3, OfficeEnabled, ResidentialEnabled,
                MaxRadii, NoUtilities, NoGarbage, NoPollution, NoCrime, NoDeath,
                BuildingAnarchy, VehicleNoCollision, NoFire, AutoBulldoze,
                RoadNoLimit, RandomCitizens, NoCitizenDeath, PropTreeFree, NoServiceProblems, FullDemand
            };
            foreach (var b in all)
            {
                if (b != null)
                {
                    b.value = v;
                }
            }
            if (!v)
            {
                ResetNumericSettingsForFullDisable();
            }
            InvalidateSpeedCache();
            ReapplyAll();
            if (!v) RequestExistingVehicleCapacityRefresh();
            s_householdsDirty = true;
            Debug.Log("[CarBanPolicy] 一键" + (v ? "开启功能" : "关闭功能") + "完成（重开设置页可看到勾选状态）。");
        }

        internal static bool s_unlockPending;
        internal static bool s_householdsDirty;

        internal static void DoUnlockAll()
        {
            s_unlockPending = true;
            Debug.Log("[CarBanPolicy] 解锁请求已排队，下一帧在主线程执行。");
        }

        internal static void DoUnlockAllNow()
        {
            UnlockManager um = Singleton<UnlockManager>.instance;
            if (um == null)
            {
                Debug.LogWarning("[CarBanPolicy] UnlockManager 不存在，解锁跳过。");
                return;
            }
            try { um.UnlockAllProgressionMilestones(); } catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 解锁里程碑失败: " + e.Message); }
            try { um.UnlockAllMonumentMilestones(); } catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 解锁独特建筑失败: " + e.Message); }
            try { um.UnlockAllWonderMilestones(); } catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 解锁奇观失败: " + e.Message); }
            try { um.UnlockFishingBuildings(); } catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 解锁渔业失败: " + e.Message); }
            try { um.UnlockHotels(); } catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 解锁酒店失败: " + e.Message); }
            Debug.Log("[CarBanPolicy] 解锁流程执行完毕。");
        }

        // 速度输入、分类与应用在 VehicleRuntimePatches.cs / NumericRules.cs。

        internal static string s_toastText;
        internal static float s_toastExpire;

        /// <summary>屏幕提示 + 提示音：在画面顶部弹一条 2.5 秒的文字，并播一声短促蜂鸣。</summary>
        internal static void Notify(string msg, float pitch)
        {
            s_toastText = msg;
            s_toastExpire = Time.realtimeSinceStartup + 2.5f;
            Debug.Log("[CarBanPolicy] " + msg);
            if (Ticker != null)
            {
                Ticker.Beep(pitch);
            }
        }

        private static string MoneyText(int amount)
        {
            if (amount >= 100000000)
            {
                return (amount / 100000000) + " 亿";
            }
            if (amount >= 10000)
            {
                return (amount / 10000) + " 万";
            }
            return amount.ToString();
        }

        internal static void AddMoney(int amount)        {
            try
            {
                Singleton<EconomyManager>.instance.AddResource(
                    EconomyManager.Resource.PublicIncome, amount,
                    ItemClass.Service.None, ItemClass.SubService.None, ItemClass.Level.None);
                Notify("已加 " + MoneyText(amount), 1.0f);
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 加钱失败: " + e);
            }
        }

        internal static void ToggleBuildingAnarchy()
        {
            if (BuildingAnarchy == null)
            {
                return;
            }
            BuildingAnarchy.value = !BuildingAnarchy.value;
            Notify(BuildingAnarchy.value ? "建筑无碰撞：开" : "建筑无碰撞：关", BuildingAnarchy.value ? 1.3f : 0.7f);
        }

        // Harmony 注册与通用安全包装在 PatchRegistration.cs。

        private static void CreateCitizenPostfix(CitizenManager __instance, ref uint citizen)
        {
            if (RandomCitizens == null || !RandomCitizens.value || __instance == null || citizen == 0)
            {
                return;
            }
            Citizen[] buf = __instance.m_citizens.m_buffer;
            int idx = (int)citizen;
            if (idx <= 0 || idx >= buf.Length)
            {
                return;
            }
            int age = buf[idx].Age;
            int level;
            if (age < 20)
            {
                level = 0;
            }
            else
            {
                int r = UnityEngine.Random.Range(0, 100);
                level = r < 40 ? 0 : (r < 70 ? 1 : (r < 90 ? 2 : 3));
            }
            buf[idx].Education1 = level >= 1;
            buf[idx].Education2 = level >= 2;
            buf[idx].Education3 = level >= 3;
        }

        private static bool DiePrefix()
        {
            return !(NoCitizenDeath != null && NoCitizenDeath.value);
        }

        private static bool PlacementFreePrefix(ref ToolBase.ToolErrors __result)
        {
            if (PropTreeFree != null && PropTreeFree.value)
            {
                __result = ToolBase.ToolErrors.None;
                return false;
            }
            return true;
        }

        private static bool PlacementFreeVoidPrefix()
        {
            return !(PropTreeFree != null && PropTreeFree.value);
        }

        private static int PercentOf(ItemClass.Service service)
        {
            if (TaxResidential == null)
            {
                return 100;
            }
            switch (service)
            {
                case ItemClass.Service.Residential:
                    return TaxResidential.value;
                case ItemClass.Service.Commercial:
                    return TaxCommercial.value;
                case ItemClass.Service.Industrial:
                    return TaxIndustrial.value;
                case ItemClass.Service.Office:
                    return TaxOffice.value;
                default:
                    return 100;
            }
        }

        // 住宅单元重建与税收在 PopulationPatches.cs。
        private static void TaxIncomeServicePrefix(EconomyManager.Resource resource, ref int amount, ItemClass.Service service)
        {
            if (resource != EconomyManager.Resource.PublicIncome || amount <= 0)
            {
                return;
            }
            int pct = PercentOf(service);
            if (pct == 100)
            {
                return;
            }
            amount = (int)((long)amount * pct / 100L);
        }

        private static bool s_tmpeWarned;

        /// <summary>Harmony 兜底器：吞掉 TM:PE 每帧入口抛出的异常，避免一帧报错中断整帧模拟。只警告一次。</summary>
        private static Exception TmpeFrameFinalizer(Exception __exception)
        {
            if (__exception != null && !s_tmpeWarned)
            {
                s_tmpeWarned = true;
                Debug.LogWarning("[CarBanPolicy] 拦截到 TM:PE 帧异常并已吞掉（不影响存档）: " + __exception.Message);
            }
            return null;
        }

        // 需求常满：三类需求计算入口直接把 demand 顶到 100 并跳过原计算。
        private static bool FullDemandPrefix(ref int demand)
        {
            if (FullDemand != null && FullDemand.value)
            {
                demand = 100;
                return false;
            }
            return true;
        }

        /// <summary>无垃圾：直接从产生源头归零（GetGarbageRate / GetGarbageAmount），垃圾永远不产生，
        /// 不再是"长了再清"的刷子式做法。</summary>
        private static bool ZeroGarbagePrefix(ref int __result)
        {
            if (s_cachedNoGarbage || s_cachedNoProblems)
            {
                __result = 0;
                return false;
            }
            return true;
        }

        // 建筑服务需求、犯罪/尸体/工人处理在 BuildingServicePatches.cs。
        // 污染、建筑/车辆无碰撞与禁私家车概率补丁在 VehicleAndPlacementPatches.cs。
        // 工作岗位、RICO 与住宅单元补丁在 WorkplaceResidentialPatches.cs。
        // 数值应用、备份恢复和岗位分配在 NumericRules.cs。
        // BanState、Ticker 和 Loading 在 RuntimeLifecycle.cs。
    }
}
