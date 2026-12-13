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

Realistic Population Revisited 可能接管 `EnsureCitizenUnits` 并导致本模组入口空转。2026-12-12 读取本机 `userGameState.cgs` 时发现 `2025147082` 仍为启用记录（与旧交接文档不同），因此不能声称已与其兼容；当前仅保证本模组在原版/RICO 入口的处理，RealPop 相关效果仍需进图核对。

### 容量
| 项 | 实现 |
|---|---|
| 学校容量 | `SchoolAI.m_studentCount` |
| 医院 / 医疗中心 / 养老 / 托儿 | `m_patientCapacity` |
| 公交 / 无轨电车 / 电车 / 地铁 / 火车 / 单轨 | `m_passengerCapacity` |
| 渡船 / 客船 / 固定翼客机 / 直升机 / 飞艇 / 缆车 / 热气球 / 出租车 | `m_passengerCapacity` |
| 其他载客载具及 MOD 载具 | 按 AI 类型兜底分类 |

v1.14 起每类载具独立填写，**0 = 恢复该类原容量**。修改容量只恢复/重写 `m_passengerCapacity`，不会连带重写道路、建筑和车速。旧的统一载客量只在首次升级时迁移到各分类，之后以分类值为准。

容量按游戏内部规则分配居民单元：住宅 `homeCount` 不除以 5，乘客/工作/访问等计数约每 5 个占一个单元；不要给公共交通设置过大容量。**已有载具在生成时就按当时容量创建乘客单元，单改预制体不会自动扩容**；v1.14.1 起会在模拟线程对已有载具调用 `VehicleAI.EnsureCitizenUnits`，只为差额补建单元并写回 `Vehicle.m_citizenUnits`，不会清空现有乘客。新生成的载具继续走 `CreateVehicle` 正常创建。降低住宅户数时只自动释放空置 Home 单元，已入住单元交给原版/RICO 的保留入住重建流程。

### 城市无忧
- 无污染无噪音：覆盖建筑 `GetPollutionAccumulation` / `GetPollutionRates`、道路/轨道 `GetNoiseAccumulation`、车辆 `GetNoiseLevel`、活动 `ModifyNoise`；地面/水体持续提高游戏自身净化速率，水体污染读数归零。已有污染需要随净化过程逐步消退，不是瞬间改地形
- 无犯罪：按各建筑 AI 的真实参数签名拦截 `HandleCrime`，阻止警车请求并清理犯罪问题位
- 隐藏死亡图标与停止灵车是两个独立开关：默认只隐藏图标、仍放行 `HandleDead` 生成运尸订单；只有“停止灵车请求”开启时才跳过原方法。开启后者会导致火葬场无尸可收、遗体积压
- 无垃圾：`GetGarbageRate`、`GetConsumptionRates` 和逐建筑模拟缓冲共同处理，不再只靠定时刷图标
- 免水电排污：除预制体字段外，还在 `GetConsumptionRates` 与 `GetElectricityRate/GetWaterRate` 的最终结果归零，避免只填满缓冲却仍有资源请求
- 无火灾：在各建筑 `GetFireParameters` 后缀把最终 `fireHazard` 归零；已有火灾的消防与损坏处理仍保留
- 自动拆除：废弃 / 烧毁 / 倒塌 / 被淹 的建筑每约 5 秒在模拟线程检查并释放
- 无服务问题：模拟前处理垃圾/犯罪/尸体/水电问题，模拟后清残留；缺工人在 `HandleWorkers` 内立即移除。覆盖住宅、公共建筑与 RICO 对应 AI；全城定时清扫仅保留兜底。**不再自动补满商业/工业库存或清空货物**
- 无缺货/无积压作弊（独立开关，默认关闭）：商业补货并清未售出积压，工业补原料并清产品积压，办公清服务输出积压。开启后会消除进货/出货订单，**可能导致货车、货轮、货运火车无货可运**；排查货运消失时必须关闭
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
- **所有道路不限速**：只改 `ItemClass.Service.Road` 的道路车道 `NetInfo.Lane.m_speedLimit` 与 `m_averageVehicleLaneSpeed`，数值可调（1.0 ≈ 50km/h，默认 5.0）；飞机航线、船舶航线、火车轨道等非道路 NetInfo 不再被误改
- **固定翼飞机速度独立**：客机、货机和其他固定翼飞机使用单独 km/h 设置，默认 0 = 原速，不再混在公共交通/货运分类里。排查“无飞机”时可先恢复固定翼原速；尚无证据表明正常速度值会阻止生成
- **摆件 / 树木放置无碰撞**：前缀拦截 `PropTool/TreeTool.CheckPlacementErrors`（返回 None）与 `PropInstance/TreeInstance.CheckOverlap`（void 方法，开启时跳过原检测），可随意叠放树木摆件

### 市民（接手 Lifecycle Rebalance Revisited 的部分功能）
- **学历随机化**：在 `CitizenManager.CreateCitizen` 之后按年龄随机分配学历（20 岁以下必定无学历，成年后 40/30/20/10 分布在无/一级/二级/三级）
- **市民不死亡**：前缀拦截 `ResidentAI.Die`，人口只增不减

未搬：原模组的“改变市民上下班出行方式”——那部分会与 TM:PE 的补丁互相踩，正是之前日志刷 2.8 万条 `NullReferenceException` 的根源。

### 车速上限（km/h，按车辆大类，0 = 恢复原速）
- 私家车（含出租车）
- 公共交通（公交 / 电车 / 地铁 / 火车 / 客船 / 客机 / 飞艇 / 直升机）
- 特种车辆（警车 / 救护 / 消防 / 灵车 / 环卫 / 维护 / 除雪 / 灾难 / 邮政 / 运水）
- 货运车辆
- 其它

**速度单位（v1.16 起）**：与 Advanced Vehicle Options 一致，直接填写 **km/h**，例如 100 表示约 100 km/h；`0 = 恢复原速`。游戏内部换算为 `m_maxSpeed = km/h ÷ 6.25`（AVO 源码 IL 核实：显示值 = `m_maxSpeed × 6.25`）。

之前“倍率不生效”的真正原因是代码把 `m_maxSpeed` 写到了 `VehicleAI`，但该字段实际只在 **`VehicleInfo`** 上，查找失败后被静默跳过。v1.16 已改为写 `VehicleInfo.m_maxSpeed`，并在 `CalculateTargetSpeed` 中同步放开 `8 × speedLimit` 的道路限速瓶颈；原版弯道限制仍保留。速度输入只重应用车辆速度字段，不再全量扫描建筑、道路和住宅。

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
3. Windows PowerShell 5 读取无 BOM 的中文 `.ps1` 可能按 GBK 误读，`build.ps1` 已保存为 UTF-8 with BOM；请不要用会去掉 BOM 的编辑器另存。脚本会编译仓库根目录所有 `*.cs`，新增 partial 文件无需手工加入编译列表。

游戏内入口：**选项 → 模组设置 → 城市禁车政策**。v1.16 起设置页顶部按 8 个标签分类：快速操作、人口岗位、公共服务、载具容量、速度交通、城市治理、建造与市民、资金与信息；每页可独立滚动。若标签控件初始化失败，会自动回退到原来的单页布局。

### 性能相关处理（v1.16）

建筑模拟热路径的开关状态每 30 帧缓存一次；无相关问题时跳过问题位和计时器写入，载具速度全为 0 时跳过限速前缀。全城兜底清扫、污染净化和货运诊断均已降频，容量刷新只处理已设置正容量的客运类别。这些改动减少的是本模组的额外开销，不等于保证人口/车辆很多时一定流畅；TM:PE 自身异常、路径查找和大量货运车辆仍是独立的性能因素。

**当前 v1.16 已编译并复制到本地 Mods 目录，尚未重启游戏做内验证。** 需要重启后确认设置页布局、速度、运尸、帧率和日志；游戏运行中覆盖 DLL 不会热加载。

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

v1.14 新增“输出航空诊断”按钮，进图约 10 秒后也会自动输出一次汇总：飞机预制体数量、航空线路/站点/长度/预算、原版目标车数、线路记录车辆，以及飞机实例的飞行、等待路径/空间/装卸、无 PathID 等状态。它只读，不修改线路和车辆；排查“没有飞机”时请提供这两行诊断结果。
