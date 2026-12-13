using System;
using System.Reflection;
using ColossalFramework;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static int s_aviationSnapshotDelay = 600;
        private static bool s_aviationReportedOnce;
        private static bool s_aviationReportQueued;

        internal static void RequestAviationReport()
        {
            s_aviationReportQueued = true;
            Debug.Log("[CarBanPolicy] 航空诊断已排队，将在模拟线程读取线路和车辆汇总。");
        }

        internal static void TickAviationDiagnostics()
        {
            if (!s_aviationReportedOnce && Singleton<SimulationManager>.exists)
            {
                s_aviationSnapshotDelay--;
                if (s_aviationSnapshotDelay <= 0)
                {
                    s_aviationReportedOnce = true;
                    s_aviationReportQueued = true;
                }
            }

            if (!s_aviationReportQueued || !Singleton<SimulationManager>.exists) return;
            s_aviationReportQueued = false;
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                try { WriteAviationReport(); }
                catch (Exception e) { Debug.LogWarning("[CarBanPolicy] 航空诊断失败: " + e.Message); }
            });
        }

        private static void WriteAviationReport()
        {
            int planePrefabs = 0;
            int passengerPrefabs = 0;
            int cargoPrefabs = 0;
            int privatePrefabs = 0;
            int totalVehiclePrefabs = PrefabCollection<VehicleInfo>.LoadedCount();
            for (uint i = 0; i < (uint)totalVehiclePrefabs; i++)
            {
                VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(i);
                if (info == null || info.m_vehicleAI == null) continue;
                string name = info.m_vehicleAI.GetType().Name;
                if (info.m_vehicleType != VehicleInfo.VehicleType.Plane && name.IndexOf("Plane", StringComparison.Ordinal) < 0) continue;
                planePrefabs++;
                if (name.IndexOf("Passenger", StringComparison.Ordinal) >= 0) passengerPrefabs++;
                else if (name.IndexOf("Cargo", StringComparison.Ordinal) >= 0) cargoPrefabs++;
                else privatePrefabs++;
            }

            int airplaneLines = 0;
            int helicopterLines = 0;
            int blimpLines = 0;
            int balloonLines = 0;
            int airplaneTarget = 0;
            int airplaneActual = 0;
            int airplaneZeroLength = 0;
            int airplaneZeroBudget = 0;
            int airplaneWithStops = 0;
            int airplaneInfoMissing = 0;

            TransportManager transport = Singleton<TransportManager>.instance;
            if (transport != null)
            {
                TransportLine[] lines = transport.m_lines.m_buffer;
                int count = transport.m_lineCount;
                if (count > lines.Length) count = lines.Length;
                for (int i = 0; i < count; i++)
                {
                    TransportLine line = lines[i];
                    TransportInfo info = line.Info;
                    if (info == null)
                    {
                        if (line.m_stops != 0) airplaneInfoMissing++;
                        continue;
                    }
                    bool isPlane = info.m_transportType == TransportInfo.TransportType.Airplane;
                    bool isHeli = info.m_transportType == TransportInfo.TransportType.Helicopter;
                    bool isBlimp = info.m_transportType == TransportInfo.TransportType.Bus && info.m_vehicleType == VehicleInfo.VehicleType.Blimp;
                    bool isBalloon = info.m_transportType == TransportInfo.TransportType.HotAirBalloon;
                    if (!isPlane && !isHeli && !isBlimp && !isBalloon) continue;

                    if (isPlane)
                    {
                        airplaneLines++;
                        airplaneActual += line.m_vehicles;
                        if (line.m_stops != 0) airplaneWithStops++;
                        if (line.m_totalLength <= 0.001f) airplaneZeroLength++;
                        if (line.m_budget == 0) airplaneZeroBudget++;
                        try { airplaneTarget += line.CalculateTargetVehicleCount(); }
                        catch { }
                    }
                    else if (isHeli) helicopterLines++;
                    else if (isBlimp) blimpLines++;
                    else balloonLines++;
                }
            }

            int planeVehicles = 0;
            int spawned = 0;
            int flying = 0;
            int takingOff = 0;
            int landing = 0;
            int waitingPath = 0;
            int waitingSpace = 0;
            int waitingLoading = 0;
            int waitingTarget = 0;
            int noPath = 0;
            int deleted = 0;
            int maxWait = 0;
            int passengerCapacity = 0;
            int transferSize = 0;

            VehicleManager vehicles = Singleton<VehicleManager>.instance;
            if (vehicles != null)
            {
                Vehicle[] buffer = vehicles.m_vehicles.m_buffer;
                for (int i = 1; i < buffer.Length; i++)
                {
                    Vehicle data = buffer[i];
                    if ((data.m_flags & Vehicle.Flags.Created) == (Vehicle.Flags)0) continue;
                    VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(data.m_infoIndex);
                    if (info == null || info.m_vehicleAI == null) continue;
                    string name = info.m_vehicleAI.GetType().Name;
                    if (info.m_vehicleType != VehicleInfo.VehicleType.Plane && name.IndexOf("Plane", StringComparison.Ordinal) < 0) continue;

                    planeVehicles++;
                    if ((data.m_flags & Vehicle.Flags.Spawned) != (Vehicle.Flags)0) spawned++;
                    if ((data.m_flags & Vehicle.Flags.Flying) != (Vehicle.Flags)0) flying++;
                    if ((data.m_flags & Vehicle.Flags.TakingOff) != (Vehicle.Flags)0) takingOff++;
                    if ((data.m_flags & Vehicle.Flags.Landing) != (Vehicle.Flags)0) landing++;
                    if ((data.m_flags & Vehicle.Flags.WaitingPath) != (Vehicle.Flags)0) waitingPath++;
                    if ((data.m_flags & Vehicle.Flags.WaitingSpace) != (Vehicle.Flags)0) waitingSpace++;
                    if ((data.m_flags & Vehicle.Flags.WaitingLoading) != (Vehicle.Flags)0) waitingLoading++;
                    if ((data.m_flags & Vehicle.Flags.WaitingTarget) != (Vehicle.Flags)0) waitingTarget++;
                    if (data.m_path == 0u) noPath++;
                    if ((data.m_flags & Vehicle.Flags.Deleted) != (Vehicle.Flags)0) deleted++;
                    if (data.m_waitCounter > maxWait) maxWait = data.m_waitCounter;
                    transferSize += data.m_transferSize;
                    if (info.m_vehicleAI is PassengerPlaneAI)
                    {
                        passengerCapacity += ((PassengerPlaneAI)info.m_vehicleAI).m_passengerCapacity;
                    }
                }
            }

            Debug.Log("[CarBanPolicy] 航空诊断：预制体 飞机=" + planePrefabs + "（客机=" + passengerPrefabs
                + " 货机=" + cargoPrefabs + " 其他=" + privatePrefabs + "）。"
                + "航空线路=" + airplaneLines + "（有站点=" + airplaneWithStops + " 长度0=" + airplaneZeroLength
                + " 预算0=" + airplaneZeroBudget + " Info缺失=" + airplaneInfoMissing + "），"
                + "目标车数=" + airplaneTarget + "，线路记录车辆=" + airplaneActual + "。"
                + "直升机线=" + helicopterLines + "，飞艇线=" + blimpLines + "，热气球线=" + balloonLines + "。");
            Debug.Log("[CarBanPolicy] 飞机实例=" + planeVehicles + "（已生成=" + spawned + " 飞行=" + flying
                + " 起飞=" + takingOff + " 降落=" + landing + " 等路径=" + waitingPath
                + " 等空间=" + waitingSpace + " 等装卸=" + waitingLoading + " 等目标=" + waitingTarget
                + " 无PathID=" + noPath + " 删除标记=" + deleted + " 最大等待计数=" + maxWait
                + " 乘客/货物计数=" + transferSize + " 客机容量合计=" + passengerCapacity + "）。"
                + "速度设置(km/h)：固定翼=" + (KmhPlane == null ? 0 : KmhPlane.value)
                + "，货运=" + (KmhCargo == null ? 0 : KmhCargo.value)
                + "，公共交通=" + (KmhPT == null ? 0 : KmhPT.value)
                + "，载客统一旧值=" + (VehicleCapacity == null ? 0 : VehicleCapacity.value) + "。");
        }
    }
}
