using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using ColossalFramework;
using HarmonyLib;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        internal const float SPEED_TO_KMH = 6.25f;
        private static int s_speedPatchCount;
        private static int s_capacityRefreshQueued;
        private static MethodInfo s_ensureVehicleUnits;
        private static readonly Dictionary<object, int> s_originalPassengerCapacity = new Dictionary<object, int>();
        private static readonly Dictionary<VehicleInfo, float> s_speedTargetCache = new Dictionary<VehicleInfo, float>();
        internal static bool s_speedControlActive;

        internal static void RegisterVehicleRuntimePatches(Harmony harmony)
        {
            s_speedPatchCount = 0;
            var limitPrefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("VehicleSpeedLimitPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            var postfix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("VehicleSpeedFinalPostfix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (Type type in types)
                {
                    if (type == null || !typeof(VehicleAI).IsAssignableFrom(type)) continue;
                    MethodInfo[] methods;
                    try { methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); }
                    catch { continue; }
                    foreach (MethodInfo method in methods)
                    {
                        if (method.Name != "CalculateTargetSpeed" || method.ReturnType != typeof(float)) continue;
                        ParameterInfo[] ps = method.GetParameters();
                        if (ps.Length != 4 || ps[2].ParameterType != typeof(float) || ps[3].ParameterType != typeof(float)) continue;
                        // 只放宽 speedLimit；不覆盖最终结果，也不需要为嵌套调用维护线程静态深度。
                        if (SafePatch(harmony, method, limitPrefix, postfix)) s_speedPatchCount++;
                    }
                }
            }
            Debug.Log("[CarBanPolicy] 最终速度计算补丁挂钩 " + s_speedPatchCount + " 个方法；只放宽道路限速项，不覆盖弯道等最终限制。");
        }

        private static void VehicleSpeedLimitPrefix(VehicleAI __instance, ref float speedLimit)
        {
            if (!s_speedControlActive || __instance == null) return;
            float target = TargetInternalSpeedKmh(__instance.m_info);
            if (target <= 0f) return;
            // VehicleAI 基础公式取 min(curveLimit, 8 * speedLimit, m_maxSpeed)。
            // 只提高 m_maxSpeed 时，普通道路仍可能被 8 * speedLimit 限制。
            float requiredLimit = target / 8f;
            if (speedLimit >= 0f && speedLimit < requiredLimit) speedLimit = requiredLimit;
        }

        private static void VehicleSpeedFinalPostfix(VehicleAI __instance, ref float __result)
        {
            if (!s_speedControlActive || s_speedSampleLogged || __instance == null) return;
            try
            {
                VehicleInfo info = __instance.m_info;
                float target = TargetInternalSpeedKmh(info);
                if (target <= 0f) return;
                if (!s_speedSampleLogged)
                {
                    s_speedSampleLogged = true;
                    Debug.Log("[CarBanPolicy] 速度首次采样：" + info.name + " / " + __instance.GetType().Name
                        + "，分类=" + CategoryOf(info) + "，设定=" + (target * SPEED_TO_KMH) + " km/h"
                        + "，m_maxSpeed=" + info.m_maxSpeed + "，原计算目标速度=" + __result);
                }
                // 不修改 __result：m_maxSpeed 与 speedLimit 已按目标放开，
                // 原版仍会对弯道和专用 AI 的安全限制取最小值。
            }
            catch (Exception e)
            {
                if (!s_speedWarned)
                {
                    s_speedWarned = true;
                    Debug.LogWarning("[CarBanPolicy] 最终速度处理失败（仅警告一次）: " + e.Message);
                }
            }
        }

        private static bool s_speedWarned;
        private static bool s_speedSampleLogged;

        private static string SpeedText(SavedInt setting)
        {
            return setting != null ? setting.value.ToString() : "0";
        }

        private static void SetSpeed(SavedInt setting, string text, bool apply)
        {
            int kmh;
            if (setting == null || !int.TryParse(text, out kmh)) return;
            kmh = Math.Max(0, Math.Min(2000, kmh));
            setting.value = kmh;
            if (!apply) return;
            Debug.Log("[CarBanPolicy] 车速设置 -> " + kmh + " km/h");
            ReapplyVehicleSpeedOnly();
        }

        /// <summary>0 私家车 1 公共交通 2 特种 3 货运 4 其它 5 固定翼飞机</summary>
        private static int CategoryOf(VehicleInfo info)
        {
            string n = info.m_vehicleAI.GetType().Name;
            VehicleInfo.VehicleType type = info.m_vehicleType;
            if (type == VehicleInfo.VehicleType.Plane || n.Contains("Plane")) return 5;
            if (n.Contains("Police") || n.Contains("Ambulance") || n.Contains("FireTruck") || n.Contains("Hearse")
                || n.Contains("Garbage") || n.Contains("Maintenance") || n.Contains("Snow") || n.Contains("Disaster")
                || n.Contains("PostVan") || n.Contains("WaterTruck") || n.Contains("ParkMaintenance")) return 2;
            if (n.Contains("Cargo") || n.Contains("Truck") || n.Contains("Van")) return 3;
            if (n.Contains("PassengerCar") || n.Contains("Taxi")) return 0;
            if (type == VehicleInfo.VehicleType.Metro || type == VehicleInfo.VehicleType.Monorail
                || type == VehicleInfo.VehicleType.Train || type == VehicleInfo.VehicleType.Tram
                || type == VehicleInfo.VehicleType.Trolleybus || type == VehicleInfo.VehicleType.Ferry
                || type == VehicleInfo.VehicleType.Ship || type == VehicleInfo.VehicleType.Blimp
                || type == VehicleInfo.VehicleType.Helicopter || type == VehicleInfo.VehicleType.CableCar
                || type == VehicleInfo.VehicleType.Balloon
                || n.Contains("Bus") || n.Contains("PassengerTrain") || n.Contains("Metro")
                || n.Contains("Monorail") || n.Contains("PassengerShip") || n.Contains("PassengerFerry")
                || n.Contains("PassengerBlimp") || n.Contains("PassengerHelicopter")
                || n.Contains("CableCar") || n.Contains("Balloon")) return 1;
            return 4;
        }

        private static SavedInt KmhSettingFor(VehicleInfo info)
        {
            switch (CategoryOf(info))
            {
                case 0: return KmhCar;
                case 1: return KmhPT;
                case 2: return KmhService;
                case 3: return KmhCargo;
                case 5: return KmhPlane;
                default: return KmhOther;
            }
        }

        /// <summary>AVO 已核实：显示 km/h = 游戏内部 m_maxSpeed × 6.25。</summary>
        internal static float TargetInternalSpeedKmh(VehicleInfo info)
        {
            if (info == null) return 0f;
            float cached;
            if (s_speedTargetCache.TryGetValue(info, out cached)) return cached;
            SavedInt setting = KmhSettingFor(info);
            float target = setting == null || setting.value <= 0
                ? 0f
                : Mathf.Clamp(setting.value, 1, 2000) / SPEED_TO_KMH;
            s_speedTargetCache[info] = target;
            return target;
        }

        internal static void InvalidateSpeedCache()
        {
            s_speedTargetCache.Clear();
            s_speedSampleLogged = false;
            UpdateSpeedControlActive();
        }

        internal static void UpdateSpeedControlActive()
        {
            s_speedControlActive = (KmhCar != null && KmhCar.value > 0)
                || (KmhPT != null && KmhPT.value > 0)
                || (KmhService != null && KmhService.value > 0)
                || (KmhCargo != null && KmhCargo.value > 0)
                || (KmhOther != null && KmhOther.value > 0)
                || (KmhPlane != null && KmhPlane.value > 0);
        }

        /// <summary>IL 核实这些 AI 会在 SimulationStep 或专用 CalculateTargetSpeed 中直接读 m_maxSpeed。
        /// 它们走字段倍率；其余载具只在最终目标速度上乘一次，避免平方放大。</summary>
        internal static bool UsesDirectMaxSpeed(VehicleInfo info)
        {
            if (info == null || info.m_vehicleAI == null) return false;
            VehicleInfo.VehicleType type = info.m_vehicleType;
            string n = info.m_vehicleAI.GetType().Name;
            return type == VehicleInfo.VehicleType.Plane
                || type == VehicleInfo.VehicleType.Helicopter
                || type == VehicleInfo.VehicleType.Blimp
                || type == VehicleInfo.VehicleType.Balloon
                || type == VehicleInfo.VehicleType.Ship
                || type == VehicleInfo.VehicleType.Ferry
                || type == VehicleInfo.VehicleType.CableCar
                || type == VehicleInfo.VehicleType.Train
                || n.Contains("Aircraft") || n.Contains("Blimp") || n.Contains("Helicopter")
                || n.Contains("Balloon") || n.Contains("ShipAI") || n.Contains("TrainAI")
                || n.Contains("CableCar") || n.Contains("RaceCar")
                || n.Contains("PoliceCar") || n.Contains("Ambulance")
                || n.Contains("FireTruck") || n.Contains("DisasterResponseVehicle");
        }

        internal static void RememberOriginalCapacity(object target, int value)
        {
            if (!s_originalPassengerCapacity.ContainsKey(target)) s_originalPassengerCapacity[target] = value;
        }

        internal static void ClearVehicleRuntimeCaches()
        {
            s_originalPassengerCapacity.Clear();
            s_speedTargetCache.Clear();
            s_ensureVehicleUnits = null;
            s_speedSampleLogged = false;
            s_capacityRefreshQueued = 0;
        }

        private static int GetOriginalCapacity(FieldInfo field, object target)
        {
            int cached;
            if (s_originalPassengerCapacity.TryGetValue(target, out cached)) return cached;
            for (int i = 0; i < s_backup.Count; i++)
            {
                Backup rec = s_backup[i];
                if (rec.Field == field && rec.Target == target) return Convert.ToInt32(rec.Original);
            }
            return -1;
        }

        internal static void RequestExistingVehicleCapacityRefresh()
        {
            if (!Singleton<SimulationManager>.exists) return;
            if (Interlocked.Exchange(ref s_capacityRefreshQueued, 1) != 0) return;
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                s_capacityRefreshQueued = 0;
                RefreshExistingVehicleCapacities();
            });
        }

        /// <summary>旧载具在 CreateVehicle 时按当时容量创建乘客单元；改预制体不会自动扩容。
        /// VehicleAI.EnsureCitizenUnits 会扣除已有乘客单元，只为差额 CreateUnits，因此可安全重复调用。</summary>
        private static void RefreshExistingVehicleCapacities()
        {
            try
            {
                VehicleManager manager = Singleton<VehicleManager>.instance;
                if (manager == null) return;
                Vehicle[] vehicles = manager.m_vehicles.m_buffer;
                int touched = 0;
                int expanded = 0;
                int passengerUnits = 0;
                for (int i = 1; i < vehicles.Length; i++)
                {
                    Vehicle data = vehicles[i];
                    if ((data.m_flags & Vehicle.Flags.Created) == (Vehicle.Flags)0) continue;
                    VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(data.m_infoIndex);
                    if (info == null || info.m_vehicleAI == null) continue;
                    int category = CapacityCategoryOf(info);
                    if (category < 0) continue;
                    SavedInt setting = CapacitySettings[category];
                    if (setting == null || setting.value <= 0) continue;
                    FieldInfo capacityField = FindField(info.m_vehicleAI.GetType(), "m_passengerCapacity", FFlags);
                    if (capacityField == null) continue;
                    int targetCapacity = setting.value > 0 ? setting.value : GetOriginalCapacity(capacityField, info.m_vehicleAI);
                    if (s_ensureVehicleUnits == null)
                    {
                        s_ensureVehicleUnits = typeof(VehicleAI).GetMethod("EnsureCitizenUnits",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    }
                    if (s_ensureVehicleUnits == null || targetCapacity <= 0) continue;
                    uint before = data.m_citizenUnits;
                    object[] args = new object[] { (ushort)i, data, targetCapacity };
                    s_ensureVehicleUnits.Invoke(info.m_vehicleAI, args);
                    // ref Vehicle 的装箱副本必须写回数组，否则 m_citizenUnits 链头不会保存。
                    data = (Vehicle)args[1];
                    vehicles[i] = data;
                    if (data.m_citizenUnits != before) expanded++;
                    uint unit = data.m_citizenUnits;
                    int guard = 0;
                    while (unit != 0u && guard++ < 1024)
                    {
                        CitizenUnit cu = Singleton<CitizenManager>.instance.m_units.m_buffer[unit];
                        if ((cu.m_flags & CitizenUnit.Flags.Vehicle) != 0) passengerUnits++;
                        unit = cu.m_nextUnit;
                    }
                    touched++;
                }
                Debug.Log("[CarBanPolicy] 已有载具乘客单元刷新完成：检查 " + touched + " 辆，链头变化 " + expanded
                    + " 辆，当前 Passenger 单元链节点 " + passengerUnits + " 个（每节点约 5 人）；只补差额，不释放已占用单元。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 已有载具容量刷新失败: " + e);
            }
        }
    }
}
