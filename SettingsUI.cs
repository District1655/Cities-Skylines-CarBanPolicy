using System;
using ColossalFramework;
using ICities;
using UnityEngine;

namespace CarBanPolicy
{
    public partial class CarBanPolicyMod
    {
        public void OnSettingsUI(UIHelperBase helper)
        {
            string[] names = new string[]
            {
                "快速操作", "人口岗位", "公共服务", "载具容量",
                "速度交通", "城市治理", "建造与市民", "资金与信息"
            };
            SettingsTabs tabs = new SettingsTabs(helper, names);
            if (tabs.Available)
            {
                BuildQuickPage(tabs.Page(0));
                BuildJobsPage(tabs.Page(1));
                BuildServiceCapacityPage(tabs.Page(2));
                BuildVehicleCapacityPage(tabs.Page(3));
                BuildSpeedPage(tabs.Page(4));
                BuildGovernancePage(tabs.Page(5));
                BuildConstructionCitizenPage(tabs.Page(6));
                BuildMoneyInfoPage(tabs.Page(7));
                return;
            }

            // 标签创建失败时完整回退，保证所有原有功能仍可设置。
            BuildQuickPage(helper);
            BuildJobsPage(helper);
            BuildServiceCapacityPage(helper);
            BuildVehicleCapacityPage(helper);
            BuildSpeedPage(helper);
            BuildGovernancePage(helper);
            BuildConstructionCitizenPage(helper);
            BuildMoneyInfoPage(helper);
        }

        private static void BuildQuickPage(UIHelperBase root)
        {
            UIHelperBase quick = root.AddGroup("★ 快速操作");
            quick.AddButton("✔ 一键开启功能（只开功能，不动解锁/货物流转作弊）", delegate { EnableAll(true); });
            quick.AddButton("✖ 一键关闭功能（全部关掉，恢复原版）", delegate { EnableAll(false); });
            quick.AddButton("🔓 一键解锁（里程碑 / 独特建筑 / 渔业 / 酒店）", delegate { DoUnlockAll(); });
            quick.AddButton("✈ 输出航空诊断到游戏日志（不修改线路/载具）", delegate { RequestAviationReport(); });

            UIHelperBase city = root.AddGroup("城市禁车政策");
            city.AddCheckbox("禁止私家车出行（全城；公交、自行车、步行不受影响）", BanPrivateCars.value, delegate(bool v)
            {
                BanPrivateCars.value = v;
                RefreshHotSettingCache();
                Debug.Log("[CarBanPolicy] 禁私家车 = " + v);
            });
            city.AddGroup("城市禁车政策 v1.16 —— 修改即时生效。顶部切换分类；每页可用鼠标滚轮滚动。");
        }

        private static void BuildJobsPage(UIHelperBase root)
        {
            UIHelperBase jobs = root.AddGroup("岗位与户数");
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
        }

        private static void BuildServiceCapacityPage(UIHelperBase root)
        {
            UIHelperBase caps = root.AddGroup("公共服务容量（0 = 不改）");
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

            UIHelperBase radius = root.AddGroup("覆盖范围");
            radius.AddCheckbox("学校/医院/警察/消防/殡葬/图书馆/维护/邮政 覆盖半径拉到 2000", MaxRadii.value, delegate(bool v)
            {
                MaxRadii.value = v;
                ReapplyAll();
            });
        }

        private static void BuildVehicleCapacityPage(UIHelperBase root)
        {
            AddVehicleCapacityUI(root);
        }

        private static void BuildSpeedPage(UIHelperBase root)
        {
            UIHelperBase speed = root.AddGroup("车速上限（km/h，与 Advanced Vehicle Options 一致；0 = 恢复原速。输入后按回车或离开输入框应用）");
            AddKmhField(speed, "私家车（含出租车）", KmhCar);
            AddKmhField(speed, "公共交通（公交/电车/地铁/火车/客船/直升机/飞艇；固定翼飞机见下项）", KmhPT);
            AddKmhField(speed, "固定翼飞机（客机/货机/私人飞机；排查无飞机时先填 0）", KmhPlane);
            AddKmhField(speed, "特种车辆（警车/救护/消防/灵车/环卫/维护/灾难）", KmhService);
            AddKmhField(speed, "货运车辆（货车/货船/货运列车；固定翼货机见上项）", KmhCargo);
            AddKmhField(speed, "其它车辆（未归类的一律归这里）", KmhOther);

            UIHelperBase roadspd = root.AddGroup("道路不限速");
            roadspd.AddCheckbox("所有道路不限速（只改道路，不改飞机/船舶航线和火车轨道）", RoadNoLimit.value, delegate(bool v)
            {
                RoadNoLimit.value = v;
                ReapplyAll();
            });
            roadspd.AddTextfield("限速值（1.0 ≈ 50km/h，5.0 约 250km/h；请先关掉 TM:PE 的限速功能）",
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
        }

        private static void BuildGovernancePage(UIHelperBase root)
        {
            UIHelperBase clean = root.AddGroup("城市无忧（可独立开关）");
            clean.AddCheckbox("免水电排污：不用水管/电线杆/排污管", NoUtilities.value, delegate(bool v) { NoUtilities.value = v; ReapplyAll(); });
            clean.AddCheckbox("无垃圾：建筑不再产生垃圾", NoGarbage.value, delegate(bool v) { NoGarbage.value = v; ReapplyAll(); });
            clean.AddCheckbox("无污染无噪音：污染源归零，并净化已有地面与水体污染", NoPollution.value, delegate(bool v) { NoPollution.value = v; ReapplyAll(); });
            clean.AddCheckbox("无犯罪：阻止警车请求并清除犯罪图标", NoCrime.value, delegate(bool v)
            {
                NoCrime.value = v;
                RefreshHotSettingCache();
                ReapplyAll();
            });
            clean.AddCheckbox("隐藏死亡图标（不停止运尸；需要阻止灵车请单独开启下一项）", NoDeath.value, delegate(bool v)
            {
                NoDeath.value = v;
                RefreshHotSettingCache();
                ReapplyAll();
            });
            clean.AddCheckbox("停止灵车请求（默认关闭；开启后火葬场收不到运尸订单，遗体会积压。仅想隐藏死亡图标请保持关闭）", StopHearseRequests.value, delegate(bool v)
            {
                StopHearseRequests.value = v;
                RefreshHotSettingCache();
                Debug.Log("[CarBanPolicy] 停止灵车请求 = " + v);
            });
            clean.AddCheckbox("无服务问题：免垃圾/犯罪/尸体/水电报警，缺工人不报警（不伪造库存、不清货物）", NoServiceProblems.value, delegate(bool v)
            {
                NoServiceProblems.value = v;
                ReapplyAll();
                Debug.Log("[CarBanPolicy] 无服务问题 = " + v);
            });
            clean.AddCheckbox("无缺货/无积压作弊：补满商业库存和工业原料、清零产品/办公输出（会停止货运订单，默认关闭）", NoGoodsFlowCheat.value, delegate(bool v)
            {
                NoGoodsFlowCheat.value = v;
                ReapplyAll();
                Debug.Log("[CarBanPolicy] 无货物流转作弊 = " + v);
            });
            clean.AddCheckbox("需求常满：住宅/商业/办公工业 RCI 需求顶满", FullDemand.value, delegate(bool v)
            {
                FullDemand.value = v;
                Debug.Log("[CarBanPolicy] 需求常满 = " + v);
            });

            UIHelperBase misc = root.AddGroup("灾害与城市管理");
            misc.AddCheckbox("无火灾：建筑起火概率归零", NoFire.value, delegate(bool v) { NoFire.value = v; ReapplyAll(); });
            misc.AddCheckbox("自动拆除：废弃/烧毁/倒塌/被淹建筑每 5 秒自动清掉", AutoBulldoze.value, delegate(bool v) { AutoBulldoze.value = v; });
            misc.AddCheckbox("自动解锁：进城市后自动解锁全部里程碑与独特建筑", UnlockEverything.value, delegate(bool v)
            {
                UnlockEverything.value = v;
                if (v) DoUnlockAll();
            });
        }

        private static void BuildConstructionCitizenPage(UIHelperBase root)
        {
            UIHelperBase anarchy = root.AddGroup("放置与碰撞");
            anarchy.AddCheckbox("建筑放置无碰撞（随便叠）", BuildingAnarchy.value, delegate(bool v)
            {
                BuildingAnarchy.value = v;
                Debug.Log("[CarBanPolicy] 建筑无碰撞 = " + v);
            });
            anarchy.AddCheckbox("车辆无碰撞（不追尾、不堵车）", VehicleNoCollision.value, delegate(bool v)
            {
                VehicleNoCollision.value = v;
                RefreshHotSettingCache();
                Debug.Log("[CarBanPolicy] 车辆无碰撞 = " + v);
            });
            anarchy.AddCheckbox("摆件 / 树木放置无碰撞（可随意叠放）", PropTreeFree.value, delegate(bool v)
            {
                PropTreeFree.value = v;
                Debug.Log("[CarBanPolicy] 摆件与树木无碰撞 = " + v);
            });
            anarchy.AddGroup("F3 开关建筑无碰撞。贴水/贴路建筑放置前先关闭。道路与管网无碰撞仍由 Network Anarchy 负责。");

            UIHelperBase citizens = root.AddGroup("市民");
            citizens.AddCheckbox("迁入/新生市民学历随机化（按年龄分布）", RandomCitizens.value, delegate(bool v)
            {
                RandomCitizens.value = v;
                Debug.Log("[CarBanPolicy] 市民学历随机化 = " + v);
            });
            citizens.AddCheckbox("市民不死亡（拦截老死/病死，人口只增不减）", NoCitizenDeath.value, delegate(bool v)
            {
                NoCitizenDeath.value = v;
                Debug.Log("[CarBanPolicy] 市民不死亡 = " + v);
            });
            citizens.AddGroup("未合并“改变上下班出行方式”，该功能与 TM:PE 存在冲突风险。");
        }

        private static void BuildMoneyInfoPage(UIHelperBase root)
        {
            UIHelperBase money = root.AddGroup("加钱与快捷键");
            money.AddButton("加 10 万", delegate { AddMoney(100000); });
            money.AddButton("加 100 万", delegate { AddMoney(1000000); });
            money.AddButton("加 10 亿", delegate { AddMoney(1000000000); });
            money.AddGroup("F2 加 100 万，F4 加 1000 万，F3 开关建筑无碰撞。");

            UIHelperBase tax = root.AddGroup("区域收入倍率（100 = 原版；200 = 实际税收翻倍）");
            AddTaxField(tax, "住宅区收入倍率（%）", TaxResidential);
            AddTaxField(tax, "商业区收入倍率（%）", TaxCommercial);
            AddTaxField(tax, "工业区收入倍率（%）", TaxIndustrial);
            AddTaxField(tax, "办公区收入倍率（%）", TaxOffice);

            UIHelperBase diagnostics = root.AddGroup("诊断与说明");
            diagnostics.AddButton("输出航空诊断", delegate { RequestAviationReport(); });
            diagnostics.AddGroup("货运诊断约每 120 秒自动写入日志；关键字 [CarBanPolicy]。所有修改即时生效，岗位/户数对已有建筑会排队重建。");

            UIHelperBase thanks = root.AddGroup("致谢与兼容性");
            thanks.AddGroup("参考：Cities Harmony、Game Anarchy、Collision Be Gone、Network Anarchy、Advanced Vehicle Options、Electric Roads。");
            thanks.AddGroup("兼容边界：81 格交给 81 Tiles 2；道路/管网无碰撞交给 Network Anarchy；TM:PE 与 RealPop 的实际状态以本机启用列表为准，不宣称已完全兼容。");
            thanks.AddGroup("日常排障伙伴：MoveIt、Find It!、Loading Screen Mod Revisited、Transfer Manager CE、IPT Essentials、Precision Engineering。");
        }

        private static void AddKmhField(UIHelperBase parent, string label, SavedInt setting)
        {
            parent.AddTextfield(label + "（0-2000 km/h，0=原速）", SpeedText(setting),
                delegate(string s) { SetSpeed(setting, s, false); },
                delegate(string s) { SetSpeed(setting, s, true); });
        }

        private static void AddTaxField(UIHelperBase parent, string label, SavedInt setting)
        {
            parent.AddTextfield(label, setting.value.ToString(), delegate(string s)
            {
                int n;
                if (int.TryParse(s, out n))
                {
                    setting.value = Mathf.Clamp(n, 0, 1000);
                    Debug.Log("[CarBanPolicy] " + label + " = " + setting.value);
                }
            });
        }
    }
}
