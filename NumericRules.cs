using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        /// <summary>容量输入只恢复/重写载客容量，避免连带重应用道路、建筑、车速等无关规则。</summary>
        private static void ReapplyVehicleCapacityOnly()
        {
            try
            {
                RestoreBackedFields("m_passengerCapacity");
                ApplyClassifiedCapacities();
                RefreshHotSettingCache();
                RequestExistingVehicleCapacityRefresh();
                Debug.Log("[CarBanPolicy] 分类载客容量已独立应用；已有载具差额单元刷新已排队，未重写道路、建筑和车速。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 独立应用载客容量失败: " + e);
            }
        }

        /// <summary>速度输入只恢复/重写 m_maxSpeed，避免全量扫描建筑、道路和容量。</summary>
        internal static void ReapplyVehicleSpeedOnly()
        {
            try
            {
                int total;
                int changed = ApplyVehicleSpeeds(out total, true);
                RefreshHotSettingCache();
                Debug.Log("[CarBanPolicy] 车速 km/h 已独立应用到 " + changed + "/" + total + " 个载具预制体（0 的分类已恢复原速）。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 独立应用车速失败: " + e);
            }
        }

        // ================= 数值类开关统一应用 =================
        internal static void ReapplyAll()
        {
            try
            {
                RestoreAll();

                int bTotal = PrefabCollection<BuildingInfo>.LoadedCount();
                int touched = 0;
                for (uint i = 0; i < (uint)bTotal; i++)
                {
                    BuildingInfo info = PrefabCollection<BuildingInfo>.GetLoaded(i);
                    if (info == null || info.m_buildingAI == null)
                    {
                        continue;
                    }
                    BuildingAI ai = info.m_buildingAI;

                    if (On(NoUtilities) || On(NoServiceProblems))
                    {
                        SetNum(ai, "m_waterConsumption", 0f);
                        SetNum(ai, "m_sewageAccumulation", 0f);
                        SetNum(ai, "m_electricityConsumption", 0f);
                    }
                    if (On(NoGarbage) || On(NoServiceProblems))
                    {
                        SetNum(ai, "m_garbageAccumulation", 0f);
                    }
                    if (On(NoPollution))
                    {
                        SetNum(ai, "m_pollutionRadius", 0f);
                        SetNum(ai, "m_noiseRadius", 0f);
                    }
                    if (On(NoFire))
                    {
                        SetNum(ai, "m_fireHazard", 0f);
                    }
                    if (On(MaxRadii))
                    {
                        for (int k = 0; k < RadiusFieldNames.Length; k++)
                        {
                            SetNum(ai, RadiusFieldNames[k], RADIUS_MAX);
                        }
                    }
                    if (SchoolCapacity != null && SchoolCapacity.value > 0)
                    {
                        SetNum(ai, "m_studentCount", SchoolCapacity.value);
                    }
                    if (HealthCapacity != null && HealthCapacity.value > 0)
                    {
                        SetNum(ai, "m_patientCapacity", HealthCapacity.value);
                    }
                    touched++;
                }

                // 道路不限速：改每条车道的 m_speedLimit 与平均车道速
                int rTotal = 0;
                if (On(RoadNoLimit) && RoadSpeed != null)
                {
                    float roadSpeed = Mathf.Clamp(RoadSpeed.value / 10f, 0.5f, 20f);
                    int nTotal = PrefabCollection<NetInfo>.LoadedCount();
                    for (uint i = 0; i < (uint)nTotal; i++)
                    {
                        NetInfo ninfo = PrefabCollection<NetInfo>.GetLoaded(i);
                        if (ninfo == null || ninfo.m_lanes == null || ninfo.m_class == null
                            || ninfo.m_class.m_service != ItemClass.Service.Road)
                        {
                            continue;
                        }
                        for (int k = 0; k < ninfo.m_lanes.Length; k++)
                        {
                            if (ninfo.m_lanes[k] != null)
                            {
                                SetNum(ninfo.m_lanes[k], "m_speedLimit", roadSpeed);
                            }
                        }
                        SetNum(ninfo, "m_averageVehicleLaneSpeed", roadSpeed);
                        rTotal++;
                    }
                }

                int vTotal = PrefabCollection<VehicleInfo>.LoadedCount();
                ApplyVehicleSpeeds(out vTotal, false);
                int changedSpeedSamples = 0;
                for (uint i = 0; i < (uint)vTotal; i++)
                {
                    VehicleInfo vinfo = PrefabCollection<VehicleInfo>.GetLoaded(i);
                    if (vinfo == null || vinfo.m_vehicleAI == null)
                    {
                        continue;
                    }
                    float target = TargetInternalSpeedKmh(vinfo);
                    if (target > 0f)
                    {
                        // 所有载具统一设置绝对上限；CalculateTargetSpeed 前缀会同步放开道路限速项。
                        // 原版公式仍保留弯道最小值，避免覆盖物理/安全约束。
                        // 实际写入由 ApplyVehicleSpeeds 统一完成；这里只保留至多 6 条启动采样。
                        if (changedSpeedSamples < 6)
                        {
                            changedSpeedSamples++;
                            Debug.Log("[CarBanPolicy] 速度写入：" + vinfo.name + " / " + vinfo.m_vehicleAI.GetType().Name
                                + "，m_maxSpeed=" + vinfo.m_maxSpeed + "（显示约 " + (vinfo.m_maxSpeed * 6.25f) + " km/h）");
                        }
                    }
                }

                ApplyClassifiedCapacities();
                RefreshHotSettingCache();

                Debug.Log("[CarBanPolicy] 已应用数值规则到 " + touched + " 个建筑预制体、"
                    + vTotal + " 个车辆预制体、"
                    + rTotal + " 个道路预制体。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 应用数值规则失败: " + e);
            }
        }

        /// <summary>恢复指定字段的首次原值并移除备份键；用于单独重应用容量或速度。</summary>
        private static void RestoreBackedFields(string fieldName)
        {
            for (int i = s_backup.Count - 1; i >= 0; i--)
            {
                Backup rec = s_backup[i];
                if (rec.Field.Name != fieldName) continue;
                try { rec.Field.SetValue(rec.Target, rec.Original); } catch { }
                s_backupKeys.Remove(new BackupKey(rec.Target, rec.Field));
                s_backup.RemoveAt(i);
            }
        }

        /// <summary>所有速度写入的唯一入口。先恢复 m_maxSpeed，再按当前 km/h 设置写入，
        /// 这样某个分类改回 0 或一键全关时不会残留上一次的速度。</summary>
        private static int ApplyVehicleSpeeds(out int total, bool logSamples)
        {
            RestoreBackedFields("m_maxSpeed");
            InvalidateSpeedCache();
            total = PrefabCollection<VehicleInfo>.LoadedCount();
            int changed = 0;
            int samples = 0;
            for (uint i = 0; i < (uint)total; i++)
            {
                VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(i);
                if (info == null || info.m_vehicleAI == null) continue;
                float target = TargetInternalSpeedKmh(info);
                if (target <= 0f) continue;
                SetNum(info, "m_maxSpeed", target);
                changed++;
                if (logSamples && samples < 6)
                {
                    samples++;
                    Debug.Log("[CarBanPolicy] 速度写入：" + info.name + " / " + info.m_vehicleAI.GetType().Name
                        + "，分类=" + CategoryOf(info) + "，m_maxSpeed=" + info.m_maxSpeed
                        + "（显示约 " + (info.m_maxSpeed * SPEED_TO_KMH) + " km/h）");
                }
            }
            return changed;
        }

        private static bool On(SavedBool b)
        {
            return b != null && b.value;
        }

        private static void SetNum(object target, string fieldName, float value)
        {
            FieldInfo f = FindField(target.GetType(), fieldName, FFlags);
            if (f == null)
            {
                return;
            }
            BackupKey key = new BackupKey(target, f);
            if (!s_backupKeys.Contains(key))
            {
                Backup rec = new Backup();
                rec.Field = f;
                rec.Target = target;
                rec.Original = f.GetValue(target);
                s_backup.Add(rec);
                s_backupKeys.Add(key);
            }

            if (f.FieldType == typeof(int))
            {
                f.SetValue(target, (int)Math.Round(value));
            }
            else if (f.FieldType == typeof(float))
            {
                f.SetValue(target, value);
            }
            else if (f.FieldType == typeof(byte))
            {
                f.SetValue(target, (byte)Mathf.Clamp((int)value, 0, 255));
            }
        }

        private static float GetNum(object target, string fieldName, float fallback)
        {
            FieldInfo f = FindField(target.GetType(), fieldName, FFlags);
            if (f == null)
            {
                return fallback;
            }
            object v = f.GetValue(target);
            if (v is float)
            {
                return (float)v;
            }
            if (v is int)
            {
                return (int)v;
            }
            return fallback;
        }

        internal static void RestoreAll()
        {
            if (s_backup.Count == 0)
            {
                return;
            }
            for (int i = s_backup.Count - 1; i >= 0; i--)
            {
                Backup b = s_backup[i];
                try
                {
                    b.Field.SetValue(b.Target, b.Original);
                }
                catch
                {
                }
            }
            s_backup.Clear();
            s_backupKeys.Clear();
        }

        private static FieldInfo FindField(Type t, string name, BindingFlags flags)
        {
            for (Type cur = t; cur != null; cur = cur.BaseType)
            {
                FieldInfo f = cur.GetField(name, flags | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    return f;
                }
            }
            return null;
        }

        private static FieldInfo FindInfoField()
        {
            for (var t = typeof(BuildingAI); t != null; t = t.BaseType)
            {
                var f = t.GetField("m_info", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null)
                {
                    return f;
                }
            }
            return null;
        }

        /// <summary>把四个学历档岗位按比例改成目标总数（exact=true 强制等于，false 只在超过时压缩）。</summary>
        private static void SetTotal(ref int a, ref int b, ref int c, ref int d, int target, bool exact)
        {
            int total = a + b + c + d;
            if (target < 0)
            {
                return;
            }
            if (!exact && total <= target)
            {
                return;
            }
            if (total == target)
            {
                return;
            }
            if (total <= 0)
            {
                a = target;
                b = 0;
                c = 0;
                d = 0;
                return;
            }

            double ratio = (double)target / total;
            double[] raw = new double[4];
            raw[0] = a * ratio;
            raw[1] = b * ratio;
            raw[2] = c * ratio;
            raw[3] = d * ratio;

            int[] floors = new int[4];
            int sum = 0;
            for (int i = 0; i < 4; i++)
            {
                floors[i] = (int)Math.Floor(raw[i]);
                sum += floors[i];
            }

            int remain = target - sum;
            while (remain > 0)
            {
                int best = 0;
                double bestFrac = -1.0;
                for (int i = 0; i < 4; i++)
                {
                    double frac = raw[i] - floors[i];
                    if (frac > bestFrac)
                    {
                        bestFrac = frac;
                        best = i;
                    }
                }
                floors[best] = floors[best] + 1;
                remain--;
            }

            a = floors[0];
            b = floors[1];
            c = floors[2];
            d = floors[3];
        }
    }
}