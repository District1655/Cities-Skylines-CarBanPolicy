using System;
using ColossalFramework;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        /// <summary>由模拟线程 Action 队列调用，禁止从 Unity 主线程直接 ReleaseBuilding。</summary>
        internal static void MaintenanceSweep()
        {
            try
            {
                bool noCrime = On(NoCrime);
                bool noDeath = On(NoDeath);
                bool stopHearse = On(StopHearseRequests);
                bool noGarbage = On(NoGarbage);
                bool noUtil = On(NoUtilities);
                bool autoBull = On(AutoBulldoze);
                bool noProb = On(NoServiceProblems);
                if (!noCrime && !noDeath && !noGarbage && !noUtil && !autoBull && !noProb) return;

                BuildingManager manager = Singleton<BuildingManager>.instance;
                if (manager == null) return;
                Building[] buf = manager.m_buildings.m_buffer;
                for (int i = 0; i < buf.Length; i++)
                {
                    if (buf[i].m_flags == Building.Flags.None) continue;
                    if (autoBull && ((buf[i].m_flags & Building.Flags.Abandoned) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.BurnedDown) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.Collapsed) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.Flooded) != Building.Flags.None))
                    {
                        manager.ReleaseBuilding((ushort)i);
                        continue;
                    }
                    if (noCrime) buf[i].m_crimeBuffer = 0;
                    if (stopHearse) buf[i].m_deathProblemTimer = 0;
                    if (noGarbage) buf[i].m_garbageBuffer = 0;
                    if (noUtil)
                    {
                        buf[i].m_waterProblemTimer = 0;
                        buf[i].m_electricityProblemTimer = 0;
                        buf[i].m_waterBuffer = 255;
                        buf[i].m_electricityBuffer = 255;
                        buf[i].m_sewageBuffer = 0;
                    }
                    if (noProb)
                    {
                        buf[i].m_problems = RemoveServiceProblems(buf[i].m_problems);
                        buf[i].m_workerProblemTimer = 0;
                        buf[i].m_incomingProblemTimer = 0;
                        buf[i].m_outgoingProblemTimer = 0;
                        buf[i].m_serviceProblemTimer = 0;
                        buf[i].m_healthProblemTimer = 0;
                        buf[i].m_taxProblemTimer = 0;
                        buf[i].m_majorProblemTimer = 0;
                    }
                }
            }
            catch (Exception e)
            {
                DebugLogError("定时清理异常", e);
            }
        }

        private static void DebugLogError(string context, Exception e)
        {
            UnityEngine.Debug.LogError("[CarBanPolicy] " + context + ": " + e);
        }
    }
}
