using System;
using ColossalFramework;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        private static int s_cargoReportCounter;

        internal static void TickCargoDiagnostics()
        {
            if (!Singleton<SimulationManager>.exists) return;
            s_cargoReportCounter++;
            if (s_cargoReportCounter < 7200) return;
            s_cargoReportCounter = 0;
            Singleton<SimulationManager>.instance.AddAction(WriteCargoReport);
        }

        private static void WriteCargoReport()
        {
            try
            {
                int trucks = 0;
                int ships = 0;
                int trains = 0;
                int planes = 0;
                int spawned = 0;
                int waitingPath = 0;
                int waitingSpace = 0;
                int waitingTarget = 0;
                int waitingLoading = 0;
                int noPath = 0;
                int cargoTotal = 0;
                VehicleManager manager = Singleton<VehicleManager>.instance;
                if (manager == null) return;
                Vehicle[] buffer = manager.m_vehicles.m_buffer;
                for (int i = 1; i < buffer.Length; i++)
                {
                    Vehicle data = buffer[i];
                    if ((data.m_flags & Vehicle.Flags.Created) == (Vehicle.Flags)0) continue;
                    VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(data.m_infoIndex);
                    if (info == null || info.m_vehicleAI == null) continue;
                    string ai = info.m_vehicleAI.GetType().Name;
                    bool cargo = ai.IndexOf("Cargo", StringComparison.Ordinal) >= 0
                        || ai.IndexOf("Freight", StringComparison.Ordinal) >= 0;
                    if (!cargo) continue;
                    if (info.m_vehicleType == VehicleInfo.VehicleType.Ship) ships++;
                    else if (info.m_vehicleType == VehicleInfo.VehicleType.Train) trains++;
                    else if (info.m_vehicleType == VehicleInfo.VehicleType.Plane) planes++;
                    else trucks++;
                    if ((data.m_flags & Vehicle.Flags.Spawned) != 0) spawned++;
                    if ((data.m_flags & Vehicle.Flags.WaitingPath) != 0) waitingPath++;
                    if ((data.m_flags & Vehicle.Flags.WaitingSpace) != 0) waitingSpace++;
                    if ((data.m_flags & Vehicle.Flags.WaitingTarget) != 0) waitingTarget++;
                    if ((data.m_flags & Vehicle.Flags.WaitingLoading) != 0) waitingLoading++;
                    if (data.m_path == 0u) noPath++;
                    cargoTotal += data.m_transferSize;
                }
                Debug.Log("[CarBanPolicy] 货运诊断：货车=" + trucks + " 货船=" + ships + " 货运火车=" + trains
                    + " 货机=" + planes + "，已生成=" + spawned + "，等路径=" + waitingPath
                    + " 等空间=" + waitingSpace + " 等目标=" + waitingTarget + " 等装卸=" + waitingLoading
                    + " 无PathID=" + noPath + "，货物总量=" + cargoTotal
                    + "；库存作弊=" + On(NoGoodsFlowCheat) + "，无服务需求=" + On(NoServiceProblems));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 货运诊断失败: " + e.Message);
            }
        }
    }
}
