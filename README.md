# Cities-Skylines-CarBanPolicy

《城市：天际线》(Cities: Skylines 1.21.2-f5) 的自建整合模组 **CarBanPolicy（城市禁车政策）**。

把一堆零散的作弊/便利模组功能收进一个面板，全部**局内即时生效**，不需要重载城市。

依赖 [Cities Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402)（工坊 Harmony 2.2.2）。

## 功能

### 城市政策
- 全城禁私家车（改写市民 `GetCarProbability` / `GetElectricCarProbability`，公交、自行车、步行不受影响）
- 商店（商业）每栋岗位固定 3 人
- 工业岗位上限 3 人（超过的压到 3）
- 办公每栋岗位数自定义（1–50000）
- 住宅每栋户数自定义（1–50000）

Realistic Population Revisited 会接管 `EnsureCitizenUnits` 并导致本模组入口空转；当前本机已禁用 RealPop2，住宅户数由本模组及 RICO 适配逻辑接管，不要视为已自动兼容。

### 容量
| 项 | 实现 |
|---|---|
| 学校容量 | `SchoolAI.m_studentCount` |
| 医院 / 医疗中心 / 养老 / 托儿 | `m_patientCapacity` |
| 公交 / 电车 / 火车 / 船 / 飞机 | `m_passengerCapacity` |

填 0 表示不改。

### 城市无忧
- 免水电排污：所有建筑水/电/排污消耗归零，不用水管、电线杆、排污管
- 无垃圾：**源头归零**——前缀拦截所有 `BuildingAI` 子类的 `GetGarbageRate` / `GetGarbageAmount` 返回 0，垃圾永远不产生（不是"长了再清"）
- 无污染无噪音：**源头归零**——拦截 `GetPollutionAccumulation`，建筑根本不往外吐污染/噪音
- 无犯罪 / 无尸体：每 2 秒清扫建筑上的犯罪堆积、垃圾堆积、尸体与水电问题计时器
- 无火灾：`m_fireHazard` 归零
- 自动拆除：废弃 / 烧毁 / 倒塌 / 被淹 的建筑每 2 秒释放
- 无服务需求：每 2 秒清空建筑 `m_problems` 与缺货/缺买家/缺工人/缺服务/税/健康 等问题计时器，商店"无货/无买家"、工业"无工人"、办公"缺服务" 等报警与废弃全部消除
- 需求常满：前缀拦截 `DemandWrapper.OnCalculateResidential/Commercial/WorkplaceDemand`，把 RCI 需求顶到 100，住宅/商业/办公/工业随时可划区生长，不受需求条限制

### 建造与钱
- 建筑放置无碰撞（`BuildingAI.IgnoreBuildingCollision` 前缀）
- 车辆无碰撞（`CarAI.DisableCollisionCheck` 返回 true = 关检测；`CarAI.CheckOverlap` 返回 **false** = 无重叠）。**注意**：`CheckOverlap` 若返回 true 会被理解成"前方有车"，所有车原地卡死不释放路径单元，最终把 262144 路径池吃满、全城无车——这是 v1.9 及之前的真实 bug，v1.10 已修。
- 覆盖范围最大化：学校 / 医院 / 警察 / 消防 / 殡葬 / 图书馆 / 维护 / 邮政，半径 2000
- 加钱按钮：+10 万 / +100 万 / +10 亿（`EconomyManager.AddResource`），快捷键 **F2 加 100 万、F4 加 1000 万**；**F3 一键开关建筑无碰撞**（放码头/学校等需贴水贴路的建筑前先关）。按快捷键时画面顶部弹 2.5 秒文字提示并播一声蜂鸣（加钱/开关音调不同）
- **TM:PE 帧异常兜底**：给 `TrafficManager.Lifecycle.ThreadingExtension.OnBeforeSimulationFrame` 挂 Harmony finalizer，吞掉其自身偶发空引用，避免一帧报错中断整帧模拟（只警告一次）
- **区域收入倍率**：住宅 / 商业 / 工业 / 办公 四类分别设百分比（100 = 原版，200 = 翻倍），只拦 6 参末端 `EconomyManager.AddResource(PublicIncome, ...)`（3/4/5 参重载内部都转调它，挂多了会重复放大），不动税率滑条、不触发高税抱怨
- **住宅户数实时生效**：新建/升级走 `CitizenManager.CreateUnits` 前缀强制改写；改数值或开关时在模拟线程对全城已有住宅调用 `EnsureCitizenUnits` 重建居民单元，立即生效；关闭开关则按原版 `CalculateHomeCount` 恢复
- 一键全部开启 / 一键全部关闭
- 解锁全部里程碑 / 独特建筑 / 渔业 / 酒店
- **所有道路不限速**：改每个道路预制体所有车道的 `NetInfo.Lane.m_speedLimit` 与 `m_averageVehicleLaneSpeed`，数值可调（1.0 ≈ 50km/h，默认 5.0）
- **摆件 / 树木放置无碰撞**：前缀拦截 `PropTool/TreeTool.CheckPlacementErrors`（返回 None）与 `PropInstance/TreeInstance.CheckOverlap`（返回 false），可随意叠放树木摆件

### 市民（接手 Lifecycle Rebalance Revisited 的部分功能）
- **学历随机化**：在 `CitizenManager.CreateCitizen` 之后按年龄随机分配学历（20 岁以下必定无学历，成年后 40/30/20/10 分布在无/一级/二级/三级）
- **市民不死亡**：前缀拦截 `ResidentAI.Die`，人口只增不减

未搬：原模组的“改变市民上下班出行方式”——那部分会与 TM:PE 的补丁互相踩，正是之前日志刷 2.8 万条 `NullReferenceException` 的根源。

### 车速倍率（按车辆大类，0 = 恢复原速）
- 私家车（含出租车）
- 公共交通（公交 / 电车 / 地铁 / 火车 / 客船 / 客机 / 飞艇 / 直升机）
- 特种车辆（警车 / 救护 / 消防 / 灵车 / 环卫 / 维护 / 除雪 / 灾难 / 邮政 / 运水）
- 货运车辆
- 其它

**倍率语义**：填 1 = 原速、3 = 3 倍、0.5 = 半速、0 = 恢复原速。实现上以预制体原始 `m_maxSpeed` 为基准做乘法（`orig * mult`），**不写绝对值**——早期版本直接写绝对速度，因游戏内部速度单位与直觉不符，可能把包括外部连接车辆在内的所有车写"死"（全图无车）。改为倍率后不会再出现该问题，且 `RestoreAll()` 保证填 0 可完全还原。

分类规则见 `CarBanPolicyMod.CategoryOf()`，按车辆 AI 类型名匹配，想细分直接改那里。

## RICO Revisited 适配（v1.11）

RICO 的建筑 AI 全是自己的子类，原版补丁对它们不生效，必须单独适配：

| RICO 机制 | 我们的适配 |
| --- | --- |
| `GrowableResidentialAI.CalculateHomeCount`（住宅户数，UI 提示也调它） | 后缀直接覆盖返回值 → **UI 上的户数上限立即变化** |
| `CitizenUnitUtils.EnsureCitizenUnits`（静态，单元创建） | 前缀改写 homeCount |
| `CitizenUnitUtils.RecalculateCitizenUnits(prefab, preserveOccupied)` | 全城重算时 RICO 建筑走这个入口，尽量保留已入住居民 |
| `GrowableCommercial/Industrial/Office/ExtractorAI.CalculateWorkplaceCount` | 后缀套用岗位规则（商店 3 人 / 工业上限 3 / 办公自定义） |

其余 RICO 补丁（`CommonBuildingAIPatches` 不倒塌、`BuildingPatches` 无分区、`PrivateBuildingAIPatches` 不消失、`EconomyWrapperPatch` 收入）与我们的功能不冲突：水电/半径/容量等是字段级修改，RICO AI 继承同一批字段，照常生效；收入倍率在 `EconomyManager.AddResource` 入口拦截，位于 RICO 的 EconomyWrapper 之前，同样生效。

## 编译

需要 Windows + 游戏本体（用来取 `Assembly-CSharp.dll` 等引用）。

```powershell
pwsh -File .\build.ps1
# 或指定游戏目录
pwsh -File .\build.ps1 -GameDir "D:\Steam\steamapps\common\Cities_Skylines"
```

脚本会：
1. 用系统自带 `csc.exe`（.NET Framework 4.0）编译，引用游戏 `Cities_Data\Managed` 下的 .NET 3.5 程序集与 Harmony；
2. 把 `CarBanPolicy.dll` 复制到 `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CarBanPolicy\`。

游戏内入口：**选项 → 模组设置 → 城市禁车政策**。

## 已知限制

- 解锁 81 格要改游戏内部 5×5 → 9×9 网格，未实现，仍用 [81 Tiles 2](https://steamcommunity.com/sharedfiles/filedetails/?id=2862121823)。
- 道路 / 管网放置无碰撞需要改 `NetTool` 内部逻辑，未实现，仍用 [Network Anarchy](https://steamcommunity.com/sharedfiles/filedetails/?id=2862881785)。
- 油矿无限（资源格子在原生代码，无可写字段）、没钱也能建（`EconomyManager` 无 `CanAfford` 接口）未实现；本机 Game Anarchy 已禁用，需要这两项时再单独启用。
- ~~车辆无碰撞的返回值语义（`DisableCollisionCheck` 返回 true = 关闭检测）为推断，若失效需翻转。~~ v1.10 已用反射核实签名并修正 `CheckOverlap` 语义。
- 岗位 / 户数改动会触发已有建筑重算；RICO 住宅走 RICO 自己的重建入口，UI 户数上限随 `CalculateHomeCount` 后缀即时更新。

## 致谢

这个模组不是凭空长出来的，功能设计、实现方式、兼容处理都站在下面这些作者的肩上：

- **[Cities Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402)（boformer）** — 所有补丁的底座，没有它这些 mod 都跑不起来。
- **[81 Tiles 2](https://steamcommunity.com/sharedfiles/filedetails/?id=2862121823)** — 81 格解锁，以及「免水管 / 电力走道路」的思路来源。
- **[Game Anarchy](https://steamcommunity.com/sharedfiles/filedetails/?id=2781804786)** — 垃圾 / 尸体 / 犯罪 / 污染 / 噪音 / 加钱 / 无火 / 解锁这一整套开关的对照参考。
- **[Collision Be Gone](https://steamcommunity.com/sharedfiles/filedetails/?id=2805662000)** — 车辆无碰撞的做法参考。
- **[Network Anarchy](https://steamcommunity.com/sharedfiles/filedetails/?id=2862881785)** — 道路与建筑放置无碰撞的做法参考。
- **[Advanced Vehicle Options](https://steamcommunity.com/sharedfiles/filedetails/?id=1548831935)** — 车速与载客量的编辑方式参考。
- **[Electric Roads](https://steamcommunity.com/sharedfiles/filedetails/?id=1689984220)** — 道路输电的实现思路。
- **[TM:PE](https://steamcommunity.com/sharedfiles/filedetails/?id=1637663252) / [Realistic Population Revisited](https://steamcommunity.com/sharedfiles/filedetails/?id=2025147082)** — 分别管交通与人口，本模组刻意与它们对齐、不抢逻辑。
- **[MoveIt](https://steamcommunity.com/sharedfiles/filedetails/?id=1619685021)、[Find It!](https://steamcommunity.com/sharedfiles/filedetails/?id=2133885971)、[Loading Screen Mod Revisited](https://steamcommunity.com/sharedfiles/filedetails/?id=2858591409)、[Transfer Manager CE](https://steamcommunity.com/sharedfiles/filedetails/?id=2804719780)、[IPT Essentials](https://steamcommunity.com/sharedfiles/filedetails/?id=3714961481)、[Precision Engineering](https://steamcommunity.com/sharedfiles/filedetails/?id=445589127)** — 日常建城和排障少不了的伙伴。

如果上面某位作者觉得这里的致谢方式不合适，或者不希望自己的实现被参考，说一声我就改。

## 日志

游戏日志（`Cities_Data\output_log.txt`）里搜 `[CarBanPolicy]`。
