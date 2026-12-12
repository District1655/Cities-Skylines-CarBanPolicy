using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Math;
using ICities;
using UnityEngine;
using HarmonyLib;

namespace CarBanPolicy
{
    public class CarBanPolicyMod : IUserMod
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
        internal const string KEY_NOPROB = "CarBanPolicy_NoServiceProblems";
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
        internal static SavedBool NoServiceProblems;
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

        private static readonly List<Backup> s_backup = new List<Backup>();
        private static readonly BindingFlags FFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool s_patched;
        private static FieldInfo s_infoField;
        private static int s_diagLeft = 4;
        internal static CarBanPolicyTicker Ticker;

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
            NoServiceProblems = new SavedBool(KEY_NOPROB, Settings.gameSettingsFile, false, true);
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
        }

        public string Name
        {
            get { return "城市禁车政策 v1.6"; }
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
            TryPatch();
        }

        public void OnDisabled()
        {
        }

        // ================= 设置界面 =================
        public void OnSettingsUI(UIHelperBase helper)
        {
            UIHelperBase quick = helper.AddGroup("★ 快速操作（放在最上面，随手就能点）");
            quick.AddButton("✔ 一键开启功能（只开功能，不动解锁）", delegate { EnableAll(true); });
            quick.AddButton("✖ 一键关闭功能（全部关掉，恢复原版）", delegate { EnableAll(false); });
            quick.AddButton("🔓 一键解锁（里程碑 / 独特建筑 / 渔业 / 酒店）", delegate { DoUnlockAll(); });

            UIHelperBase city = helper.AddGroup("城市禁车政策 v1.4 —— 全部开关即时生效");

            city.AddCheckbox("① 禁止私家车出行（全城）", BanPrivateCars.value, delegate(bool v)
            {
                BanPrivateCars.value = v;
                Debug.Log(v ? "[CarBanPolicy] 开启全城禁私家车。" : "[CarBanPolicy] 关闭，私家车恢复。");
            });

            UIHelperBase jobs = helper.AddGroup("②-⑤ 岗位与户数");
            jobs.AddCheckbox("商店（商业）岗位固定 3 人", ShopJobs3.value, delegate(bool v) { ShopJobs3.value = v; });
            jobs.AddCheckbox("工业岗位上限 3 人", IndustryCap3.value, delegate(bool v) { IndustryCap3.value = v; });
            jobs.AddCheckbox("办公岗位使用自定义人数", OfficeEnabled.value, delegate(bool v) { OfficeEnabled.value = v; });
            jobs.AddTextfield("办公每栋岗位数（1-50000）", OfficeJobs.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    OfficeJobs.value = Mathf.Clamp(n, 1, VALUE_MAX);
                    Debug.Log("[CarBanPolicy] 办公岗位 = " + OfficeJobs.value);
                }
            });
            jobs.AddCheckbox("住宅户数使用自定义值（改动立即作用于全城已有住宅）", ResidentialEnabled.value, delegate(bool v)
            {
                ResidentialEnabled.value = v;
                s_householdsDirty = true;
            });
            jobs.AddTextfield("住宅每栋户数（1-50000，改完全城立即重算）", Households.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    Households.value = Mathf.Clamp(n, 1, VALUE_MAX);
                    s_householdsDirty = true;
                    Debug.Log("[CarBanPolicy] 住宅户数 = " + Households.value + "，已排队全城重算。");
                }
            });

            UIHelperBase caps = helper.AddGroup("⑥-⑦ 公共服务容量（0 = 不改）");
            caps.AddTextfield("学校容量（学生数）", SchoolCapacity.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    SchoolCapacity.value = Mathf.Clamp(n, 0, VALUE_MAX);
                    ReapplyAll();
                }
            });
            caps.AddTextfield("医院/医疗中心/养老/托儿 床位", HealthCapacity.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    HealthCapacity.value = Mathf.Clamp(n, 0, VALUE_MAX);
                    ReapplyAll();
                }
            });
            caps.AddTextfield("公交/电车/火车/船/飞机 载客量（0 = 不改）", VehicleCapacity.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    VehicleCapacity.value = Mathf.Clamp(n, 0, 5000);
                    ReapplyAll();
                }
            });

            UIHelperBase speed = helper.AddGroup("⑨-⑬ 车速倍率（按车辆大类；0 = 恢复原速，1 = 原速，3 = 3 倍速，0.5 = 半速；以游戏原速为基准缩放）");
            speed.AddTextfield("私家车（含出租车）", SpeedText(SpeedCar), delegate(string s) { SetSpeed(SpeedCar, s); });
            speed.AddTextfield("公共交通（公交/电车/地铁/火车/客船/客机）", SpeedText(SpeedPT), delegate(string s) { SetSpeed(SpeedPT, s); });
            speed.AddTextfield("特种车辆（警车/救护/消防/灵车/环卫/维护/灾难）", SpeedText(SpeedService), delegate(string s) { SetSpeed(SpeedService, s); });
            speed.AddTextfield("货运车辆（货车/货船/货机/货运列车）", SpeedText(SpeedCargo), delegate(string s) { SetSpeed(SpeedCargo, s); });
            speed.AddTextfield("其它车辆（未归类的一律归这里）", SpeedText(SpeedOther), delegate(string s) { SetSpeed(SpeedOther, s); });

            UIHelperBase clean = helper.AddGroup("⑧-⑪ 城市无忧（原版字段直接改，随时可关）");
            clean.AddCheckbox("免水电排污：不用水管/电线杆/排污管", NoUtilities.value, delegate(bool v) { NoUtilities.value = v; ReapplyAll(); });
            clean.AddCheckbox("无垃圾：建筑不再产生垃圾", NoGarbage.value, delegate(bool v) { NoGarbage.value = v; ReapplyAll(); });
            clean.AddCheckbox("无污染无噪音：归零建筑污染/噪音源半径", NoPollution.value, delegate(bool v) { NoPollution.value = v; ReapplyAll(); });
            clean.AddCheckbox("无犯罪 / 无尸体（每 2 秒清一次问题与堆积）", NoCrime.value, delegate(bool v)
            {
                NoCrime.value = v;
                NoDeath.value = v;
            });
            clean.AddCheckbox("无服务需求：商店无货/无买家/无工人/缺服务 等报警全清，不废弃", NoServiceProblems.value, delegate(bool v)
            {
                NoServiceProblems.value = v;
                Debug.Log("[CarBanPolicy] 无服务需求 = " + v);
            });
            clean.AddCheckbox("需求常满：住宅/商业/办公工业 RCI 需求顶满，随时可划区生长", FullDemand.value, delegate(bool v)
            {
                FullDemand.value = v;
                Debug.Log("[CarBanPolicy] 需求常满 = " + v);
            });

            UIHelperBase radius = helper.AddGroup("⑫ 覆盖范围");
            radius.AddCheckbox("学校/医院/警察/消防/殡葬/图书馆/维护/邮政 覆盖半径拉到 2000", MaxRadii.value, delegate(bool v)
            {
                MaxRadii.value = v;
                ReapplyAll();
            });

            UIHelperBase anarchy = helper.AddGroup("⑬-⑭ 无碰撞");
            anarchy.AddCheckbox("建筑放置无碰撞（随便叠）", BuildingAnarchy.value, delegate(bool v)
            {
                BuildingAnarchy.value = v;
                Debug.Log("[CarBanPolicy] 建筑无碰撞 = " + v);
            });
            anarchy.AddCheckbox("车辆无碰撞（不追尾、不堵车）", VehicleNoCollision.value, delegate(bool v)
            {
                VehicleNoCollision.value = v;
                Debug.Log("[CarBanPolicy] 车辆无碰撞 = " + v);
            });
            anarchy.AddGroup("快捷键 F3：一键开关「建筑无碰撞」。放渡船码头/学校这类要贴水贴路的建筑前，先按 F3 关掉，放好再按 F3 开回来。道路放置无碰撞仍由 Network Anarchy 负责，本模组没做。");

            UIHelperBase money = helper.AddGroup("⑮ 加钱");
            money.AddButton("加 10 万", delegate { AddMoney(100000); });
            money.AddButton("加 100 万", delegate { AddMoney(1000000); });
            money.AddButton("加 10 亿", delegate { AddMoney(1000000000); });
            money.AddGroup("快捷键：F2 加 100 万，F4 加 1000 万（F3 已改为开关建筑无碰撞）。");

            UIHelperBase misc = helper.AddGroup("⑰ 其它");
            misc.AddCheckbox("无火灾：建筑起火概率归零", NoFire.value, delegate(bool v)
            {
                NoFire.value = v;
                ReapplyAll();
            });
            misc.AddCheckbox("自动拆除：废弃/烧毁建筑每 2 秒自动清掉", AutoBulldoze.value, delegate(bool v)
            {
                AutoBulldoze.value = v;
            });
            misc.AddCheckbox("自动解锁：进城市后自动解锁全部里程碑与独特建筑", UnlockEverything.value, delegate(bool v)
            {
                UnlockEverything.value = v;
                if (v)
                {
                    DoUnlockAll();
                }
            });

            UIHelperBase roadspd = helper.AddGroup("⑱ 道路不限速");
            roadspd.AddCheckbox("所有道路不限速（改所有道路预制体的车道限速）", RoadNoLimit.value, delegate(bool v)
            {
                RoadNoLimit.value = v;
                ReapplyAll();
            });
            roadspd.AddTextfield("限速值（1.0 ≈ 50km/h，填 5.0 约 250km/h；请先关掉 TM:PE 的限速功能）",
                (RoadSpeed.value / 10f).ToString("0.0"), delegate(string s)
            {
                double d;
                if (double.TryParse(s, out d))
                {
                    d = Math.Max(0.5, Math.Min(20.0, d));
                    RoadSpeed.value = (int)Math.Round(d * 10.0);
                    ReapplyAll();
                }
            });

            UIHelperBase citizens = helper.AddGroup("⑲ 市民（接手 Lifecycle Rebalance 的部分功能）");
            citizens.AddCheckbox("迁入/新生市民学历随机化（按年龄分布，够龄才可能高学历）", RandomCitizens.value, delegate(bool v)
            {
                RandomCitizens.value = v;
                Debug.Log("[CarBanPolicy] 市民学历随机化 = " + v);
            });
            citizens.AddCheckbox("市民不死亡（拦截老死/病死，人口只增不减）", NoCitizenDeath.value, delegate(bool v)
            {
                NoCitizenDeath.value = v;
                Debug.Log("[CarBanPolicy] 市民不死亡 = " + v);
            });
            citizens.AddGroup("说明：原模组的“改变上下班出行方式”没有搬——那部分和 TM:PE 冲突，会刷 NullReferenceException，正是上次日志爆掉的原因。");

            UIHelperBase propTree = helper.AddGroup("⑳ 摆件与树木（接手 Prop Control / Tree Control 的无碰撞部分）");
            propTree.AddCheckbox("摆件 / 树木放置无碰撞（不检查碰撞与间距，可随意叠放）", PropTreeFree.value, delegate(bool v)
            {
                PropTreeFree.value = v;
                Debug.Log("[CarBanPolicy] 摆件与树木无碰撞 = " + v);
            });
            propTree.AddGroup("说明：这两个模组还有“摆件/树木属性自定义、随机旋转缩放到工具条上”的功能，属于编辑器 UI，没有搬。");

            UIHelperBase tax = helper.AddGroup("㉑ 区域收入倍率（100 = 原版；200 = 该区交上来的钱翻倍）");
            tax.AddTextfield("住宅区收入倍率（%）", TaxResidential.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    TaxResidential.value = Mathf.Clamp(n, 0, 1000);
                    Debug.Log("[CarBanPolicy] 住宅收入倍率 = " + TaxResidential.value + "%");
                }
            });
            tax.AddTextfield("商业区收入倍率（%）", TaxCommercial.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    TaxCommercial.value = Mathf.Clamp(n, 0, 1000);
                    Debug.Log("[CarBanPolicy] 商业收入倍率 = " + TaxCommercial.value + "%");
                }
            });
            tax.AddTextfield("工业区收入倍率（%）", TaxIndustrial.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    TaxIndustrial.value = Mathf.Clamp(n, 0, 1000);
                    Debug.Log("[CarBanPolicy] 工业收入倍率 = " + TaxIndustrial.value + "%");
                }
            });
            tax.AddTextfield("办公区收入倍率（%）", TaxOffice.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    TaxOffice.value = Mathf.Clamp(n, 0, 1000);
                    Debug.Log("[CarBanPolicy] 办公收入倍率 = " + TaxOffice.value + "%");
                }
            });
            tax.AddGroup("说明：这是放大“实际收到的税金”，不是改税率滑条——不会触发居民/商户的“税太高”抱怨，面板上的税率也还是原样。");

            UIHelperBase thanks = helper.AddGroup("致谢 —— 本模组的思路与兼容性来自这些模组作者");
            thanks.AddGroup("Cities Harmony（boformer）：所有补丁的底座，没有它这些 mod 都跑不起来。");
            thanks.AddGroup("81 Tiles 2：81 格，以及「免水管 / 电力走道路」的思路来源。");
            thanks.AddGroup("Game Anarchy：垃圾 / 尸体 / 犯罪 / 污染 / 噪音 / 加钱 / 无火 / 解锁这一整套开关的对照参考。");
            thanks.AddGroup("Collision Be Gone：车辆无碰撞的做法参考。");
            thanks.AddGroup("Network Anarchy：道路与建筑放置无碰撞的做法参考。");
            thanks.AddGroup("Advanced Vehicle Options：车速与载客量的编辑方式参考。");
            thanks.AddGroup("Electric Roads：道路输电的实现思路。");
            thanks.AddGroup("TM:PE、Realistic Population Revisited：分别管交通与人口，本模组刻意与它们对齐、不抢逻辑。");
            thanks.AddGroup("MoveIt、Find It!、Loading Screen Mod Revisited、Transfer Manager CE、IPT Essentials、Precision Engineering：日常建城和排障少不了的伙伴。");

            helper.AddGroup("说明：全部改动即时生效，无需重载城市；岗位/户数改动对已有建筑要等它重建或升级才重算。日志关键字 [CarBanPolicy]。");
        }

        internal static void EnableAll(bool v)
        {
            SavedBool[] all = new SavedBool[]
            {
                BanPrivateCars, ShopJobs3, IndustryCap3, OfficeEnabled, ResidentialEnabled,
                MaxRadii, NoUtilities, NoGarbage, NoPollution, NoCrime, NoDeath,
                BuildingAnarchy, VehicleNoCollision, NoFire, AutoBulldoze, UnlockEverything,
                RoadNoLimit, RandomCitizens, NoCitizenDeath, PropTreeFree, NoServiceProblems, FullDemand
            };
            foreach (var b in all)
            {
                if (b != null)
                {
                    b.value = v;
                }
            }
            ReapplyAll();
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

        private static string SpeedText(SavedInt s)
        {
            return ((s != null ? s.value : 0) / 10f).ToString("0.0");
        }

        private static void SetSpeed(SavedInt s, string text)
        {
            double d;
            if (double.TryParse(text, out d))
            {
                d = Math.Max(0.0, Math.Min(20.0, d));
                s.value = (int)Math.Round(d * 10.0);
                Debug.Log("[CarBanPolicy] 车速设置 -> " + (s.value / 10f));
                ReapplyAll();
            }
        }

        /// <summary>0 私家车 1 公共交通 2 特种 3 货运 4 其它</summary>
        private static int CategoryOf(VehicleInfo info)
        {
            string n = info.m_vehicleAI.GetType().Name;
            if (n.Contains("Cargo")) return 3;
            if (n.Contains("PassengerCar") || n.Contains("Taxi")) return 0;
            if (n.Contains("Bus") || n.Contains("Trolleybus") || n.Contains("PassengerTrain")
                || n.Contains("PassengerShip") || n.Contains("PassengerPlane") || n.Contains("PassengerFerry")
                || n.Contains("PassengerBlimp") || n.Contains("PassengerHelicopter")) return 1;
            if (n.Contains("Police") || n.Contains("Ambulance") || n.Contains("FireTruck") || n.Contains("Hearse")
                || n.Contains("Garbage") || n.Contains("Maintenance") || n.Contains("Snow") || n.Contains("Disaster")
                || n.Contains("PostVan") || n.Contains("WaterTruck") || n.Contains("ParkMaintenance")) return 2;
            return 4;
        }

        private static float SpeedFor(VehicleInfo info)
        {
            SavedInt s = null;
            switch (CategoryOf(info))
            {
                case 0: s = SpeedCar; break;
                case 1: s = SpeedPT; break;
                case 2: s = SpeedService; break;
                case 3: s = SpeedCargo; break;
                default: s = SpeedOther; break;
            }
            if (s == null || s.value <= 0)
            {
                return 0f;
            }
            return s.value / 10f;
        }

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

        // ================= 补丁 =================
        internal static void TryPatch()
        {
            if (s_patched)
            {
                return;
            }
            try
            {
                var harmony = new Harmony("CarBanPolicy.patches");

                PatchProbability(harmony, "GetCarProbability");
                PatchProbability(harmony, "GetElectricCarProbability");

                var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

                var adjustPatch = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("AdjustWorkplacePostfix", BindingFlags.Static | BindingFlags.NonPublic));
                var baseAdjust = typeof(PrivateBuildingAI).GetMethod("AdjustWorkplaceCount", flags);
                if (baseAdjust != null)
                {
                    harmony.Patch(baseAdjust, null, adjustPatch);
                }

                var calcPatch = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CalcWorkplacePostfix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (var t in new[] { typeof(CommercialBuildingAI), typeof(IndustrialBuildingAI), typeof(OfficeBuildingAI) })
                {
                    var m = t.GetMethod("CalculateWorkplaceCount", flags);
                    if (m != null)
                    {
                        harmony.Patch(m, null, calcPatch);
                    }
                }

                var ensure = typeof(BuildingAI).GetMethod("EnsureCitizenUnits", flags);
                var createUnits = typeof(CitizenManager).GetMethod("CreateUnits", flags);
                if (createUnits != null)
                {
                    var cuPre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CreateUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                    harmony.Patch(createUnits, cuPre, null);
                    Debug.Log("[CarBanPolicy] 已挂钩 CitizenManager.CreateUnits（住宅户数最终生效点）。");
                }
                else
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 CitizenManager.CreateUnits。");
                }
                if (ensure != null)
                {
                    var pre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("EnsureCitizenUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                    harmony.Patch(ensure, pre, null);
                }

                // 建筑无碰撞
                var ignorePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("BuildingAnarchyPrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var aiIgnore = typeof(BuildingAI).GetMethod("IgnoreBuildingCollision", flags);
                if (aiIgnore != null)
                {
                    harmony.Patch(aiIgnore, ignorePre, null);
                }
                var infoIgnore = typeof(BuildingInfo).GetMethod("IgnoreBuildingCollision", flags);
                if (infoIgnore != null)
                {
                    harmony.Patch(infoIgnore, ignorePre, null);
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
                                harmony.Patch(cm, noOverlapPre, null);
                            }
                            else
                            {
                                harmony.Patch(cm, collSkip, null);
                            }
                        }
                        else
                        {
                            harmony.Patch(cm, collPre, null);
                        }
                        collCount++;
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[CarBanPolicy] 挂 " + cm.Name + " 失败: " + e.Message);
                    }
                }
                Debug.Log("[CarBanPolicy] 车辆无碰撞补丁挂钩 " + collCount + " 个方法（CheckOverlap 返回 false=无重叠）。");

                // 市民：学历随机化 + 不死亡
                var createPost = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("CreateCitizenPostfix", BindingFlags.Static | BindingFlags.NonPublic));
                var createCitizen = typeof(CitizenManager).GetMethod("CreateCitizen", flags, null,
                    new Type[] { typeof(uint).MakeByRefType(), typeof(int), typeof(int), typeof(Randomizer).MakeByRefType() }, null);
                if (createCitizen != null)
                {
                    harmony.Patch(createCitizen, null, createPost);
                }
                else
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 CitizenManager.CreateCitizen，学历随机化不可用。");
                }

                var diePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("DiePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                var die = typeof(ResidentAI).GetMethod("Die", flags);
                if (die != null)
                {
                    harmony.Patch(die, diePre, null);
                }
                else
                {
                    Debug.LogWarning("[CarBanPolicy] 未找到 ResidentAI.Die，市民不死亡不可用。");
                }

                var freePre = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("PlacementFreePrefix", BindingFlags.Static | BindingFlags.NonPublic));
                foreach (var tt in new[] { typeof(PropTool), typeof(TreeTool) })
                {
                    var check = tt.GetMethod("CheckPlacementErrors", flags);
                    if (check != null)
                    {
                        harmony.Patch(check, freePre, null);
                        Debug.Log("[CarBanPolicy] 已挂钩 " + tt.Name + ".CheckPlacementErrors");
                    }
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
                        harmony.Patch(am, taxSvcPre, null);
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
                            harmony.Patch(frame, null, null, fin);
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
                        harmony.Patch(dm, demandPre, null);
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
                                harmony.Patch(sm, garbagePre, null);
                                srcPatched++;
                            }
                            else if (sm.Name == "GetPollutionAccumulation" && sm.ReturnType == typeof(void))
                            {
                                harmony.Patch(sm, pollPre, null);
                                srcPatched++;
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                Debug.Log("[CarBanPolicy] 无垃圾/无污染源头补丁挂钩 " + srcPatched + " 个方法。");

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
                                harmony.Patch(ricoCalc, null, homePost);
                            }
                            if (s_ricoUnits != null)
                            {
                                s_ricoRecalc = s_ricoUnits.GetMethod("RecalculateCitizenUnits", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                var ricoEnsure = s_ricoUnits.GetMethod("EnsureCitizenUnits", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                if (ricoEnsure != null)
                                {
                                    harmony.Patch(ricoEnsure, new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("RicoEnsureCitizenUnitsPrefix", BindingFlags.Static | BindingFlags.NonPublic)), null);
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
                                    harmony.Patch(wm, null, workPost);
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

                s_infoField = FindInfoField();
                s_patched = true;
                Debug.Log("[CarBanPolicy] v1.11 补丁已应用。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 打补丁失败: " + e);
            }
        }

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
                    if (s_ricoRecalc != null && ai.GetType().Namespace == "PloppableRICO")
                    {
                        // RICO 建筑走它自己的重建入口（内部会调 CalculateHomeCount，已被我们的后缀接管），
                        // preserveOccupied=true 尽量保留已入住居民。
                        s_ricoRecalc.Invoke(null, new object[] { info, true });
                        touched++;
                        continue;
                    }
                    object[] args = new object[] { (ushort)i, buf[i], homeCount, 0, 0, 0, 0 };
                    ensure.Invoke(ai, args);
                    buf[i] = (Building)args[1];
                    touched++;
                }
                Debug.Log("[CarBanPolicy] 住宅户数全城重算完成：处理 " + touched + " 栋，模式=" + (custom ? ("自定义 " + n + " 户") : "恢复原版算法"));
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 住宅户数重算失败: " + e);
            }
        }

        /// <summary>原版 EnsureCitizenUnits 只补不减；这里补上"拆减"半边：
        /// 把该住宅的 Home 单元收缩到目标数，优先释放空置单元，不够再释放有人住的（住户搬走/离开城市）。</summary>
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
                for (int k = 0; k < occupied.Count && surplus > 0; k++, surplus--)
                {
                    toRelease.Add(occupied[k]);
                }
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
            if (NoGarbage != null && NoGarbage.value)
            {
                __result = 0;
                return false;
            }
            return true;
        }

        /// <summary>无污染无噪音：源头归零，建筑根本不往外吐污染/噪音。</summary>
        private static bool ZeroPollutionPrefix(ref int ground, ref int noise)
        {
            if (NoPollution != null && NoPollution.value)
            {
                ground = 0;
                noise = 0;
                return false;
            }
            return true;
        }

        private static bool BuildingAnarchyPrefix(ref bool __result)
        {
            if (BuildingAnarchy != null && BuildingAnarchy.value)
            {
                __result = true;
                return false;
            }
            return true;
        }

        private static bool VehicleSkipPrefix()
        {
            return !(VehicleNoCollision != null && VehicleNoCollision.value);
        }

        /// <summary>DisableCollisionCheck 返回 true = 关掉碰撞检测，所以无碰撞时要给 true。</summary>
        private static bool VehicleCollisionPrefix(ref bool __result)
        {
            if (VehicleNoCollision != null && VehicleNoCollision.value)
            {
                __result = true;
                return false;
            }
            return true;
        }

        /// <summary>CheckOverlap 返回 true = 前方有重叠(有车) → 车会停下等待。
        /// 无碰撞时必须给 false，否则全城车辆都以为被挡住、原地卡死，路径单元只借不还，把 262144 池子吃满。</summary>
        private static bool VehicleNoOverlapPrefix(ref bool __result)
        {
            if (VehicleNoCollision != null && VehicleNoCollision.value)
            {
                __result = false;
                return false;
            }
            return true;
        }

        private static void PatchProbability(Harmony harmony, string methodName)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var prefix = new HarmonyMethod(typeof(CarBanPolicyMod).GetMethod("ProbabilityPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            foreach (var m in typeof(ResidentAI).GetMethods(flags))
            {
                if (m.Name != methodName || m.ReturnType != typeof(int))
                {
                    continue;
                }
                harmony.Patch(m, prefix, null);
            }
        }

        private static bool ProbabilityPrefix(ref int __result)
        {
            if (BanState.Active)
            {
                __result = 0;
                return false;
            }
            return true;
        }

        private static void AdjustWorkplacePostfix(BuildingAI __instance,
            ref int workPlaceCount0, ref int workPlaceCount1, ref int workPlaceCount2, ref int workPlaceCount3)
        {
            ApplyWorkplaceRules(__instance, ref workPlaceCount0, ref workPlaceCount1, ref workPlaceCount2, ref workPlaceCount3);
        }

        private static void CalcWorkplacePostfix(BuildingAI __instance,
            ref int level0, ref int level1, ref int level2, ref int level3)
        {
            ApplyWorkplaceRules(__instance, ref level0, ref level1, ref level2, ref level3);
        }

        private static void ApplyWorkplaceRules(BuildingAI ai, ref int a, ref int b, ref int c, ref int d)
        {
            if (ai == null)
            {
                return;
            }
            var service = ServiceOf(ai);
            if (service == ItemClass.Service.Commercial)
            {
                if (ShopJobs3 != null && ShopJobs3.value)
                {
                    SetTotal(ref a, ref b, ref c, ref d, 3, true);
                    LogSample(service, a, b, c, d);
                }
            }
            else if (service == ItemClass.Service.Industrial)
            {
                if (IndustryCap3 != null && IndustryCap3.value)
                {
                    SetTotal(ref a, ref b, ref c, ref d, 3, false);
                    LogSample(service, a, b, c, d);
                }
            }
            else if (service == ItemClass.Service.Office)
            {
                if (OfficeEnabled != null && OfficeEnabled.value)
                {
                    int n = OfficeJobs != null ? Mathf.Clamp(OfficeJobs.value, 1, VALUE_MAX) : 12;
                    SetTotal(ref a, ref b, ref c, ref d, n, true);
                    LogSample(service, a, b, c, d);
                }
            }
        }

        private static void LogSample(ItemClass.Service service, int a, int b, int c, int d)
        {
            if (s_diagLeft <= 0)
            {
                return;
            }
            s_diagLeft--;
            Debug.Log(string.Format("[CarBanPolicy] 采样 {0}: 岗位分布 {1}/{2}/{3}/{4}", service, a, b, c, d));
        }

        private static Type s_ricoUnits;
        private static MethodInfo s_ricoRecalc;

        /// <summary>RICO 住宅的 CalculateHomeCount 后缀：直接覆盖结果。
        /// RICO 的 UI 提示、单元重建都调这个方法，所以改这里 UI 上的户数上限会立刻变。</summary>
        private static void RicoHomeCountPostfix(ref int __result)
        {
            if (ResidentialEnabled != null && ResidentialEnabled.value)
            {
                __result = Mathf.Clamp(Households.value, 1, VALUE_MAX);
            }
        }

        /// <summary>RICO 的 CitizenUnitUtils.EnsureCitizenUnits 是静态方法，第一个参数叫 instance。</summary>
        private static void RicoEnsureCitizenUnitsPrefix(BuildingAI instance, ref int homeCount)
        {
            EnsureCitizenUnitsPrefix(instance, ref homeCount);
        }

        [HarmonyPriority(Priority.Last)]
        private static void EnsureCitizenUnitsPrefix(BuildingAI __instance, ref int homeCount)
        {
            if (ResidentialEnabled == null || !ResidentialEnabled.value || __instance == null)
            {
                return;
            }
            if (ServiceOf(__instance) != ItemClass.Service.Residential)
            {
                return;
            }
            int n = Households != null ? Mathf.Clamp(Households.value, 1, VALUE_MAX) : 4;
            homeCount = n;
            if (s_diagLeft > 0)
            {
                s_diagLeft--;
                Debug.Log("[CarBanPolicy] 采样住宅: 户数设为 " + n);
            }
        }

        /// <summary>真正落地的一刀：在 CitizenManager.CreateUnits 里把 homeCount 改成我们的值，
        /// 不管上游是原版 CalculateHomeCount 还是 Realistic Population 算的，最后都按这个建户。</summary>
        private static void CreateUnitsPrefix(ref int homeCount, ushort building)
        {
            if (ResidentialEnabled == null || !ResidentialEnabled.value || homeCount <= 0 || building == 0)
            {
                return;
            }
            BuildingManager bm = Singleton<BuildingManager>.instance;
            if (bm == null)
            {
                return;
            }
            Building[] buf = bm.m_buildings.m_buffer;
            if (building >= buf.Length)
            {
                return;
            }
            BuildingInfo info = buf[building].Info;
            if (info == null || info.m_class == null || info.m_class.m_service != ItemClass.Service.Residential)
            {
                return;
            }
            int n = Mathf.Clamp(Households.value, 1, VALUE_MAX);
            if (homeCount == n)
            {
                return;
            }
            homeCount = n;
            if (s_diagLeft > 0)
            {
                s_diagLeft--;
                Debug.Log("[CarBanPolicy] CreateUnits 户数改写为 " + n + "（建筑 " + building + "）");
            }
        }

        private static ItemClass.Service ServiceOf(BuildingAI ai)
        {
            if (s_infoField == null)
            {
                s_infoField = FindInfoField();
            }
            if (s_infoField == null)
            {
                return ItemClass.Service.None;
            }
            var info = s_infoField.GetValue(ai) as BuildingInfo;
            if (info == null || info.m_class == null)
            {
                return ItemClass.Service.None;
            }
            return info.m_class.m_service;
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

                    if (On(NoUtilities))
                    {
                        SetNum(ai, "m_waterConsumption", 0f);
                        SetNum(ai, "m_sewageAccumulation", 0f);
                        SetNum(ai, "m_electricityConsumption", 0f);
                    }
                    if (On(NoGarbage))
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
                        if (ninfo == null || ninfo.m_lanes == null)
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
                for (uint i = 0; i < (uint)vTotal; i++)
                {
                    VehicleInfo vinfo = PrefabCollection<VehicleInfo>.GetLoaded(i);
                    if (vinfo == null || vinfo.m_vehicleAI == null)
                    {
                        continue;
                    }
                    if (VehicleCapacity != null && VehicleCapacity.value > 0)
                    {
                        SetNum(vinfo.m_vehicleAI, "m_passengerCapacity", VehicleCapacity.value);
                    }
                    float mult = SpeedFor(vinfo);
                    if (mult > 0f)
                    {
                        // 倍率语义：以预制体原速为基准缩放，绝不写绝对值，避免单位错配把车写"死"。
                        float orig = GetNum(vinfo, "m_maxSpeed", 0f);
                        if (orig > 0f)
                        {
                            SetNum(vinfo, "m_maxSpeed", orig * Mathf.Clamp(mult, 0.1f, 20f));
                        }
                    }
                }

                Debug.Log("[CarBanPolicy] 已应用数值规则到 " + touched + " 个建筑预制体、"
                    + vTotal + " 个车辆预制体、"
                    + rTotal + " 个道路预制体。");
            }
            catch (Exception e)
            {
                Debug.LogError("[CarBanPolicy] 应用数值规则失败: " + e);
            }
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
            Backup rec = new Backup();
            rec.Field = f;
            rec.Target = target;
            rec.Original = f.GetValue(target);
            s_backup.Add(rec);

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

        private static void RestoreAll()
        {
            if (s_backup.Count == 0)
            {
                return;
            }
            foreach (var b in s_backup)
            {
                try
                {
                    b.Field.SetValue(b.Target, b.Original);
                }
                catch
                {
                }
            }
            s_backup.Clear();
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

    internal static class BanState
    {
        internal static bool Active
        {
            get { return CarBanPolicyMod.BanPrivateCars != null && CarBanPolicyMod.BanPrivateCars.value; }
        }
    }

    /// <summary>每 2 秒清一次建筑上的犯罪/尸体/垃圾/水电问题堆积，实现"城市无忧"表现层。</summary>
    public class CarBanPolicyTicker : MonoBehaviour
    {
        private int s_counter;
        private AudioSource s_audio;
        private AudioClip s_beep;
        private GUIStyle s_toastStyle;
        private Texture2D s_toastBg;

        internal void Beep(float pitch)
        {
            try
            {
                if (s_audio == null)
                {
                    s_audio = gameObject.AddComponent<AudioSource>();
                    s_audio.playOnAwake = false;
                    s_audio.spatialBlend = 0f;
                    s_audio.volume = 0.5f;
                }
                if (s_beep == null)
                {
                    int sr = 44100;
                    int len = sr / 8;
                    float[] data = new float[len];
                    for (int i = 0; i < len; i++)
                    {
                        float t = (float)i / sr;
                        float env = 1f - ((float)i / len);
                        data[i] = Mathf.Sin(2f * Mathf.PI * 660f * t) * env * 0.6f;
                    }
                    s_beep = AudioClip.Create("CarBanPolicyBeep", len, 1, sr, false);
                    s_beep.SetData(data, 0);
                }
                s_audio.pitch = pitch;
                s_audio.PlayOneShot(s_beep);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 提示音失败: " + e.Message);
            }
        }

        private void OnGUI()
        {
            if (CarBanPolicyMod.s_toastExpire <= Time.realtimeSinceStartup || string.IsNullOrEmpty(CarBanPolicyMod.s_toastText))
            {
                return;
            }
            if (s_toastStyle == null)
            {
                s_toastBg = new Texture2D(1, 1);
                s_toastBg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.72f));
                s_toastBg.Apply();
                s_toastStyle = new GUIStyle();
                s_toastStyle.normal.background = s_toastBg;
                s_toastStyle.normal.textColor = Color.white;
                s_toastStyle.fontSize = 18;
                s_toastStyle.alignment = TextAnchor.MiddleCenter;
                s_toastStyle.fontStyle = FontStyle.Bold;
            }
            float w = 420f;
            float h = 40f;
            Rect r = new Rect((Screen.width - w) / 2f, 90f, w, h);
            GUI.Label(r, CarBanPolicyMod.s_toastText, s_toastStyle);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2))
            {
                CarBanPolicyMod.AddMoney(1000000);
            }
            if (Input.GetKeyDown(KeyCode.F3))
            {
                CarBanPolicyMod.ToggleBuildingAnarchy();
            }
            if (Input.GetKeyDown(KeyCode.F4))
            {
                CarBanPolicyMod.AddMoney(10000000);
            }
            if (CarBanPolicyMod.s_householdsDirty && Singleton<SimulationManager>.exists)
            {
                CarBanPolicyMod.s_householdsDirty = false;
                Singleton<SimulationManager>.instance.AddAction(CarBanPolicyMod.RebuildResidentialUnits);
            }
            if (CarBanPolicyMod.s_unlockPending)
            {
                CarBanPolicyMod.s_unlockPending = false;
                CarBanPolicyMod.DoUnlockAllNow();
            }
            if (!Singleton<SimulationManager>.exists || Singleton<SimulationManager>.instance.SimulationPaused)
            {
                return;
            }
            s_counter++;
            if (s_counter < 120)
            {
                return;
            }
            s_counter = 0;

            try
            {
                bool noCrime = CarBanPolicyMod.NoCrime != null && CarBanPolicyMod.NoCrime.value;
                bool noDeath = CarBanPolicyMod.NoDeath != null && CarBanPolicyMod.NoDeath.value;
                bool noGarbage = CarBanPolicyMod.NoGarbage != null && CarBanPolicyMod.NoGarbage.value;
                bool noUtil = CarBanPolicyMod.NoUtilities != null && CarBanPolicyMod.NoUtilities.value;
                bool autoBull = CarBanPolicyMod.AutoBulldoze != null && CarBanPolicyMod.AutoBulldoze.value;
                bool noProb = CarBanPolicyMod.NoServiceProblems != null && CarBanPolicyMod.NoServiceProblems.value;
                if (!noCrime && !noDeath && !noGarbage && !noUtil && !autoBull && !noProb)
                {
                    return;
                }

                Building[] buf = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                for (int i = 0; i < buf.Length; i++)
                {
                    if (buf[i].m_flags == Building.Flags.None)
                    {
                        continue;
                    }
                    if (autoBull && ((buf[i].m_flags & Building.Flags.Abandoned) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.BurnedDown) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.Collapsed) != Building.Flags.None
                        || (buf[i].m_flags & Building.Flags.Flooded) != Building.Flags.None))
                    {
                        Singleton<BuildingManager>.instance.ReleaseBuilding((ushort)i);
                        continue;
                    }
                    if (noCrime)
                    {
                        buf[i].m_crimeBuffer = 0;
                    }
                    if (noDeath)
                    {
                        buf[i].m_deathProblemTimer = 0;
                    }
                    if (noGarbage)
                    {
                        buf[i].m_garbageBuffer = 0;
                    }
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
                        // 清空问题标记与各类"缺货/缺买家/缺工人/缺服务"计时，建筑不再报警/废弃。
                        buf[i].m_problems = default(Notification.ProblemStruct);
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
                Debug.LogError("[CarBanPolicy] 定时清理异常: " + e);
            }
        }
    }

    public class CarBanPolicyLoading : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            CarBanPolicyMod.TryPatch();
            CarBanPolicyMod.ReapplyAll();
            CarBanPolicyMod.s_householdsDirty = true;
            if (CarBanPolicyMod.UnlockEverything != null && CarBanPolicyMod.UnlockEverything.value)
            {
                CarBanPolicyMod.DoUnlockAll();
            }

            if (CarBanPolicyMod.Ticker == null)
            {
                GameObject go = new GameObject("CarBanPolicyTicker");
                CarBanPolicyMod.Ticker = go.AddComponent<CarBanPolicyTicker>();
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
        }

        public override void OnLevelUnloading()
        {
            if (CarBanPolicyMod.Ticker != null)
            {
                UnityEngine.Object.Destroy(CarBanPolicyMod.Ticker.gameObject);
                CarBanPolicyMod.Ticker = null;
            }
        }
    }
}

