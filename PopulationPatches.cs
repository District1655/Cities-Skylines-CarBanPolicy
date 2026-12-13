using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Math;
using HarmonyLib;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        /// <summary>在模拟线程上执行：对全城已有住宅立即重建居民单元，户数实时生效（关掉开关则恢复原版算法值）。</summary>
        internal static void RebuildResidentialUnits()
        {
            try
            {
                BuildingManager bm = Singleton<BuildingManager>.instance;
                if (bm == null)
                {
                    return;
                }
                bool custom = ResidentialEnabled != null && ResidentialEnabled.value;
                int n = custom ? Mathf.Clamp(Households.value, 1, VALUE_MAX) : 0;
                MethodInfo ensure = typeof(BuildingAI).GetMethod("EnsureCitizenUnits", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (ensure == null)
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 EnsureCitizenUnits，无法重算。");
                    return;
                }
                Building[] buf = bm.m_buildings.m_buffer;
                int touched = 0;
                List<BuildingInfo> ricoPrefabs = new List<BuildingInfo>();
                for (int i = 0; i < buf.Length; i++)
                {
                    if ((buf[i].m_flags & Building.Flags.Created) == Building.Flags.None)
                    {
                        continue;
                    }
                    BuildingInfo info = buf[i].Info;
                    if (info == null || info.m_class == null || info.m_class.m_service != ItemClass.Service.Residential)
                    {
                        continue;
                    }
                    BuildingAI ai = info.m_buildingAI;
                    if (ai == null)
                    {
                        continue;
                    }
                    bool isRico = s_ricoRecalc != null && ai.GetType().Namespace == "PloppableRICO";
                    if (isRico)
                    {
                        // 开关两边都要重建：关闭自定义后，CalculateHomeCount 后缀已放行原版值。
                        // RecalculateCitizenUnits 会按 BuildingInfo 扫描全城；同预制体只需调用一次。
                        if (!ricoPrefabs.Contains(info)) ricoPrefabs.Add(info);
                        touched++;
                        continue;
                    }
                    int homeCount = n;
                    if (!custom)
                    {
                        ResidentialBuildingAI rai = ai as ResidentialBuildingAI;
                        if (rai == null)
                        {
                            continue;
                        }
                        homeCount = rai.CalculateHomeCount((ItemClass.Level)buf[i].m_level, new Randomizer((uint)i), buf[i].Width, buf[i].Length);
                    }
                    ShrinkHomeUnits((ushort)i, buf, homeCount);
                    object[] args = new object[] { (ushort)i, buf[i], homeCount, 0, 0, 0, 0 };
                    ensure.Invoke(ai, args);
                    buf[i] = (Building)args[1];
                    touched++;
                }
                for (int k = 0; k < ricoPrefabs.Count; k++)
                {
                    s_ricoRecalc.Invoke(null, new object[] { ricoPrefabs[k], true });
                }
                Debug.Log("[CarBanPolicy] 住宅户数全城重算完成：处理 " + touched + " 栋，RICO 预制体重建 "
                    + ricoPrefabs.Count + " 种，模式=" + (custom ? ("自定义 " + n + " 户") : "恢复原版算法"));
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 住宅户数重算失败: " + e);
            }
        }

        /// <summary>原版 EnsureCitizenUnits 只补不减；这里只收缩空置 Home 单元。
        /// 已入住单元交给原版/RICO 的 preserveOccupied 重建流程，避免强迫市民搬迁。</summary>
        private static void ShrinkHomeUnits(ushort buildingID, Building[] buf, int target)
        {
            try
            {
                if (target < 0)
                {
                    return;
                }
                CitizenManager cm = Singleton<CitizenManager>.instance;
                CitizenUnit[] ubuf = cm.m_units.m_buffer;
                List<uint> empty = new List<uint>();
                List<uint> occupied = new List<uint>();
                uint cur = buf[buildingID].m_citizenUnits;
                while (cur != 0u)
                {
                    CitizenUnit u = ubuf[cur];
                    if ((u.m_flags & CitizenUnit.Flags.Home) != 0)
                    {
                        bool has = u.m_citizen0 != 0u || u.m_citizen1 != 0u || u.m_citizen2 != 0u
                            || u.m_citizen3 != 0u || u.m_citizen4 != 0u;
                        if (has)
                        {
                            occupied.Add(cur);
                        }
                        else
                        {
                            empty.Add(cur);
                        }
                    }
                    cur = u.m_nextUnit;
                }
                int surplus = empty.Count + occupied.Count - target;
                if (surplus <= 0)
                {
                    return;
                }
                List<uint> toRelease = new List<uint>();
                for (int k = 0; k < empty.Count && surplus > 0; k++, surplus--)
                {
                    toRelease.Add(empty[k]);
                }
                // 已有人入住的 Home 单元不能直接 ReleaseUnits：那会让市民数据/居住链悬空。
                // 剩余超额部分等市民自然迁出或原版重建处理，本轮只收缩空置单元。
                uint prevId = 0u;
                uint walk = buf[buildingID].m_citizenUnits;
                while (walk != 0u && toRelease.Count > 0)
                {
                    uint next = ubuf[walk].m_nextUnit;
                    if (toRelease.Contains(walk))
                    {
                        toRelease.Remove(walk);
                        if (prevId == 0u)
                        {
                            buf[buildingID].m_citizenUnits = next;
                        }
                        else
                        {
                            ubuf[prevId].m_nextUnit = next;
                        }
                        ubuf[walk].m_nextUnit = 0u;
                        cm.ReleaseUnits(walk);
                    }
                    else
                    {
                        prevId = walk;
                    }
                    walk = next;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 收缩住宅单元失败（跳过该楼）: " + e.Message);
            }
        }

    }
}