using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ICities;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        internal const string KEY_CAP_MIGRATED = "CarBanPolicy_CapacitySplitMigrated";
        internal const string KEY_CAP_BUS = "CarBanPolicy_CapacityBus";
        internal const string KEY_CAP_TROLLEY = "CarBanPolicy_CapacityTrolleybus";
        internal const string KEY_CAP_TRAM = "CarBanPolicy_CapacityTram";
        internal const string KEY_CAP_METRO = "CarBanPolicy_CapacityMetro";
        internal const string KEY_CAP_TRAIN = "CarBanPolicy_CapacityTrain";
        internal const string KEY_CAP_MONORAIL = "CarBanPolicy_CapacityMonorail";
        internal const string KEY_CAP_FERRY = "CarBanPolicy_CapacityFerry";
        internal const string KEY_CAP_SHIP = "CarBanPolicy_CapacityShip";
        internal const string KEY_CAP_PLANE = "CarBanPolicy_CapacityPlane";
        internal const string KEY_CAP_HELI = "CarBanPolicy_CapacityHelicopter";
        internal const string KEY_CAP_BLIMP = "CarBanPolicy_CapacityBlimp";
        internal const string KEY_CAP_CABLE = "CarBanPolicy_CapacityCableCar";
        internal const string KEY_CAP_BALLOON = "CarBanPolicy_CapacityBalloon";
        internal const string KEY_CAP_TAXI = "CarBanPolicy_CapacityTaxi";
        internal const string KEY_CAP_OTHER = "CarBanPolicy_CapacityOther";
        internal const string KEY_SPD_PLANE = "CarBanPolicy_SpeedPlane";

        internal static SavedBool CapacityMigrated;
        internal static SavedInt CapacityBus;
        internal static SavedInt CapacityTrolley;
        internal static SavedInt CapacityTram;
        internal static SavedInt CapacityMetro;
        internal static SavedInt CapacityTrain;
        internal static SavedInt CapacityMonorail;
        internal static SavedInt CapacityFerry;
        internal static SavedInt CapacityShip;
        internal static SavedInt CapacityPlane;
        internal static SavedInt CapacityHeli;
        internal static SavedInt CapacityBlimp;
        internal static SavedInt CapacityCable;
        internal static SavedInt CapacityBalloon;
        internal static SavedInt CapacityTaxi;
        internal static SavedInt CapacityOther;
        internal static SavedInt SpeedPlane;

        private static readonly string[] CapacityCategoryNames = new string[]
        {
            "公交", "无轨电车", "电车/有轨", "地铁", "火车", "单轨",
            "渡船", "客船", "固定翼飞机", "直升机", "飞艇", "缆车",
            "热气球", "出租车", "其他载客载具"
        };

        private static readonly SavedInt[] CapacitySettings = new SavedInt[15];

        internal void InitReviewSettings()
        {
            CapacityMigrated = new SavedBool(KEY_CAP_MIGRATED, Settings.gameSettingsFile, false, true);
            CapacityBus = new SavedInt(KEY_CAP_BUS, Settings.gameSettingsFile, 0, true);
            CapacityTrolley = new SavedInt(KEY_CAP_TROLLEY, Settings.gameSettingsFile, 0, true);
            CapacityTram = new SavedInt(KEY_CAP_TRAM, Settings.gameSettingsFile, 0, true);
            CapacityMetro = new SavedInt(KEY_CAP_METRO, Settings.gameSettingsFile, 0, true);
            CapacityTrain = new SavedInt(KEY_CAP_TRAIN, Settings.gameSettingsFile, 0, true);
            CapacityMonorail = new SavedInt(KEY_CAP_MONORAIL, Settings.gameSettingsFile, 0, true);
            CapacityFerry = new SavedInt(KEY_CAP_FERRY, Settings.gameSettingsFile, 0, true);
            CapacityShip = new SavedInt(KEY_CAP_SHIP, Settings.gameSettingsFile, 0, true);
            CapacityPlane = new SavedInt(KEY_CAP_PLANE, Settings.gameSettingsFile, 0, true);
            CapacityHeli = new SavedInt(KEY_CAP_HELI, Settings.gameSettingsFile, 0, true);
            CapacityBlimp = new SavedInt(KEY_CAP_BLIMP, Settings.gameSettingsFile, 0, true);
            CapacityCable = new SavedInt(KEY_CAP_CABLE, Settings.gameSettingsFile, 0, true);
            CapacityBalloon = new SavedInt(KEY_CAP_BALLOON, Settings.gameSettingsFile, 0, true);
            CapacityTaxi = new SavedInt(KEY_CAP_TAXI, Settings.gameSettingsFile, 0, true);
            CapacityOther = new SavedInt(KEY_CAP_OTHER, Settings.gameSettingsFile, 0, true);
            SpeedPlane = new SavedInt(KEY_SPD_PLANE, Settings.gameSettingsFile, 0, true);

            CapacitySettings[0] = CapacityBus;
            CapacitySettings[1] = CapacityTrolley;
            CapacitySettings[2] = CapacityTram;
            CapacitySettings[3] = CapacityMetro;
            CapacitySettings[4] = CapacityTrain;
            CapacitySettings[5] = CapacityMonorail;
            CapacitySettings[6] = CapacityFerry;
            CapacitySettings[7] = CapacityShip;
            CapacitySettings[8] = CapacityPlane;
            CapacitySettings[9] = CapacityHeli;
            CapacitySettings[10] = CapacityBlimp;
            CapacitySettings[11] = CapacityCable;
            CapacitySettings[12] = CapacityBalloon;
            CapacitySettings[13] = CapacityTaxi;
            CapacitySettings[14] = CapacityOther;

            if (!CapacityMigrated.value)
            {
                if (VehicleCapacity != null && VehicleCapacity.value > 0)
                {
                    for (int i = 0; i < CapacitySettings.Length; i++)
                    {
                        if (CapacitySettings[i].value == 0)
                        {
                            CapacitySettings[i].value = VehicleCapacity.value;
                        }
                    }
                }
                CapacityMigrated.value = true;
                Debug.Log("[CarBanPolicy] 旧统一载客量设置已迁移为分类设置。");
            }
        }

        internal static void AddVehicleCapacityUI(UIHelperBase caps)
        {
            caps.AddGroup("载客量按载具分类（0 = 恢复该类原容量；只改 m_passengerCapacity，不连带改速度/道路）");
            AddCapacityField(caps, "公交", CapacityBus);
            AddCapacityField(caps, "无轨电车", CapacityTrolley);
            AddCapacityField(caps, "电车 / 有轨电车", CapacityTram);
            AddCapacityField(caps, "地铁", CapacityMetro);
            AddCapacityField(caps, "火车 / 客运列车", CapacityTrain);
            AddCapacityField(caps, "单轨", CapacityMonorail);
            AddCapacityField(caps, "渡船 / 渡轮", CapacityFerry);
            AddCapacityField(caps, "客船", CapacityShip);
            AddCapacityField(caps, "固定翼客机", CapacityPlane);
            AddCapacityField(caps, "直升机", CapacityHeli);
            AddCapacityField(caps, "飞艇", CapacityBlimp);
            AddCapacityField(caps, "缆车", CapacityCable);
            AddCapacityField(caps, "热气球", CapacityBalloon);
            AddCapacityField(caps, "出租车", CapacityTaxi);
            AddCapacityField(caps, "其他载客载具（含 MOD 载具）", CapacityOther);
            caps.AddGroup("提示：容量按游戏规则约每 5 名乘客占一个居民单元；不要给超大容量，尤其是已有线路和外部连接载具。");
        }

        private static void AddCapacityField(UIHelperBase parent, string label, SavedInt setting)
        {
            parent.AddTextfield(label + "（0-5000，0=不改）", setting.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    setting.value = Mathf.Clamp(n, 0, 5000);
                    ReapplyVehicleCapacityOnly();
                }
            });
        }

        /// <summary>0 bus,1 trolley,2 tram,3 metro,4 train,5 monorail,6 ferry,7 ship,
        /// 8 plane,9 helicopter,10 blimp,11 cable car,12 balloon,13 taxi,14 other.</summary>
        internal static bool IsCargoVehicleAI(VehicleInfo info)
        {
            if (info == null || info.m_vehicleAI == null) return false;
            string n = info.m_vehicleAI.GetType().Name;
            return n.Contains("Cargo") || n.Contains("Freight");
        }

        internal static int CapacityCategoryOf(VehicleInfo info)
        {
            if (info == null || info.m_vehicleAI == null) return 14;
            if (IsCargoVehicleAI(info)) return -1;
            VehicleInfo.VehicleType type = info.m_vehicleType;
            string n = info.m_vehicleAI.GetType().Name;

            if (n.Contains("Taxi")) return 13;
            if (type == VehicleInfo.VehicleType.Plane || n.Contains("Plane")) return n.Contains("Cargo") ? 14 : 8;
            if (type == VehicleInfo.VehicleType.Helicopter || n.Contains("Helicopter")) return 9;
            if (type == VehicleInfo.VehicleType.Blimp || n.Contains("Blimp")) return 10;
            if (type == VehicleInfo.VehicleType.CableCar || n.Contains("CableCar")) return 11;
            if (type == VehicleInfo.VehicleType.Balloon || n.Contains("Balloon")) return 12;
            if (type == VehicleInfo.VehicleType.Monorail) return 5;
            if (type == VehicleInfo.VehicleType.Metro) return 3;
            if (type == VehicleInfo.VehicleType.Train) return 4;
            if (type == VehicleInfo.VehicleType.Ferry || n.Contains("Ferry")) return 6;
            if (type == VehicleInfo.VehicleType.Ship || n.Contains("Ship")) return 7;
            if (type == VehicleInfo.VehicleType.Tram || n.Contains("Tram")) return 2;
            if (type == VehicleInfo.VehicleType.Trolleybus || n.Contains("Trolleybus")) return 1;
            if (n.Contains("Bus")) return 0;
            return 14;
        }

        internal static void ApplyClassifiedCapacities()
        {
            int[] counts = new int[CapacitySettings.Length];
            int total = PrefabCollection<VehicleInfo>.LoadedCount();
            for (uint i = 0; i < (uint)total; i++)
            {
                VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(i);
                if (info == null || info.m_vehicleAI == null) continue;
                int category = CapacityCategoryOf(info);
                if (category < 0) continue;
                SavedInt setting = CapacitySettings[category];
                if (setting == null) continue;
                FieldInfo field = FindField(info.m_vehicleAI.GetType(), "m_passengerCapacity", FFlags);
                if (field == null) continue;
                RememberOriginalCapacity(info.m_vehicleAI, Convert.ToInt32(field.GetValue(info.m_vehicleAI)));
                if (setting.value <= 0) continue;
                SetNum(info.m_vehicleAI, "m_passengerCapacity", setting.value);
                counts[category]++;
            }

            List<string> active = new List<string>();
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] > 0 && CapacitySettings[i].value > 0)
                {
                    active.Add(CapacityCategoryNames[i] + "=" + CapacitySettings[i].value + "×" + counts[i]);
                }
            }
            Debug.Log("[CarBanPolicy] 分类载客容量应用完成：" + (active.Count == 0 ? "全部保持原容量" : string.Join("，", active.ToArray())));
            for (uint i = 0; i < (uint)total; i++)
            {
                VehicleInfo info = PrefabCollection<VehicleInfo>.GetLoaded(i);
                if (info == null || info.m_vehicleAI == null) continue;
                int category = CapacityCategoryOf(info);
                if (category < 0) continue;
                if ((category == 10 || category == 3 || category == 8) && CapacitySettings[category].value > 0)
                {
                    FieldInfo f = FindField(info.m_vehicleAI.GetType(), "m_passengerCapacity", FFlags);
                    if (f != null)
                    {
                        Debug.Log("[CarBanPolicy] 容量实测预制体：" + info.name + " / " + info.m_vehicleAI.GetType().Name
                            + " = " + f.GetValue(info.m_vehicleAI) + "，分类=" + CapacityCategoryNames[category]);
                    }
                }
            }
        }

        internal static void ResetNumericSettingsForFullDisable()
        {
            SchoolCapacity.value = 0;
            HealthCapacity.value = 0;
            VehicleCapacity.value = 0;
            SpeedCar.value = 0;
            SpeedPT.value = 0;
            SpeedService.value = 0;
            SpeedCargo.value = 0;
            SpeedOther.value = 0;
            SpeedPlane.value = 0;
            KmhCar.value = 0;
            KmhPT.value = 0;
            KmhService.value = 0;
            KmhCargo.value = 0;
            KmhOther.value = 0;
            KmhPlane.value = 0;
            StopHearseRequests.value = false;
            NoGoodsFlowCheat.value = false;
            for (int i = 0; i < CapacitySettings.Length; i++) CapacitySettings[i].value = 0;
            TaxResidential.value = 100;
            TaxCommercial.value = 100;
            TaxIndustrial.value = 100;
            TaxOffice.value = 100;
        }
    }
}
