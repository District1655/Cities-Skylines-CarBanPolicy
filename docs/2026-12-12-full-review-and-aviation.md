# 2026-12-12 全功能审查、航空与污染排查结论

## 范围与证据

- 游戏：Cities: Skylines 1.21.2-f5。
- 权威程序集：`D:\Program Files\Steam\steamapps\common\Cities_Skylines\Cities_Data\Managed\Assembly-CSharp.dll`。
- 参考 MOD：Game Anarchy、Advanced Vehicle Options、IPT Essentials、RICO Revisited。
- 方法：反射元数据 + Mono.Cecil 读取 IL + 本机 `output_log.txt` / `gameSettings.cgs` / `userGameState.cgs` 只读解析。
- 本文记录静态证据和代码处理；**没有进行游戏内重启复测，不能据此宣称飞机、污染或全部服务需求已在游戏中验证通过**。

## 路径与构建现状

| 项 | 实际值 / 建议 |
| --- | --- |
| 项目 | `D:\trae\projects\Cities-Skylines-CarBanPolicy` |
| 游戏 | `D:\Program Files\Steam\steamapps\common\Cities_Skylines` |
| 日志 | `D:\Program Files\Steam\steamapps\common\Cities_Skylines\Cities_Data\output_log.txt` |
| 本地 MOD | `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CarBanPolicy` |
| 游戏设置 | `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\gameSettings.cgs` |
| MOD 状态 | `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\userGameState.cgs` |
| 历史目录 | 不要再使用旧 `ModDev\CarBanPolicy` 作为源码 |

本机 Harmony 工坊目录 `2040656402` 实际存在 `0Harmony_2.0.0.8/2.0.0.9/2.0.1.0_impostor.dll`。`build.ps1` 选择名称排序最高的 2.0.1.0；旧文档中的 2.2.2.0 文件名不存在。`build.ps1` 已改为 UTF-8 BOM，避免 Windows PowerShell 5 将中文误读为 GBK 后出现字符串终止符/大括号解析错误。

## 飞机问题：目前能排除与不能排除的部分

### 已排除或尚无证据支持的猜测

1. **不是统一载客容量过大**：本机 `CarBanPolicy_VehicleCapacity` 的 int32 值为 0，原代码没有写入任何 `m_passengerCapacity`。
2. **不是车辆无碰撞直接拦飞机**：无碰撞只扫描/补丁 `CarAI.DisableCollisionCheck` 和 `CarAI.CheckOverlap`。`AircraftAI.TrySpawn` 自己调用 `AircraftAI.CheckOverlap` 和 `NetLane.CheckSpace`。
3. **不是道路限速误改飞机航线的当前代码路径**：道路循环要求 `NetInfo.m_class.m_service == ItemClass.Service.Road`，飞机/船舶/火车 NetInfo 不满足。
4. **没有看到飞机相关托管异常或路径池耗尽日志**：最新日志中没有 `Simulation error`、PathUnit 耗尽或飞机 AI 异常；只有 IPT Essentials 对 `PassengerPlaneAI.LoadPassengers/UnloadPassengers` 的正常补丁记录。
5. **火车存在，用户已更正“没有火车”的说法**；不要再按火车同时缺失排查。

### 仍然可疑但未证实

- 本机 `SpeedPT=30`、`SpeedCargo=30`，即公共交通与货运均为 3.0 倍；旧分类会把客机归入公共交通、货机归入货运。
- IL 证实 `AircraftAI.SimulationStep` 多处读取 `VehicleInfo.m_maxSpeed`，所以 3 倍速可能影响飞机物理；但没有证据证明它会阻止生成。
- `TransportLine.CalculateTargetVehicleCount` 的公式为：预算修正 × 线路总长度 ÷ (`TransportInfo.m_defaultVehicleDistance` × 100)，再 `CeilToInt`。因此线路长度、预算、站点和 `TransportInfo` 缺失都可能让目标车数为 0，但本机具体是哪一种尚未取得运行时数据。
- `PassengerPlaneAI.CanLeave` 在 `m_waitCounter < 200` 时不能离站；`AircraftAI.TrySpawn` 可能因 overlap 或航道 `CheckSpace` 返回 false。需要实例状态区分“未生成”和“生成后等待”。
- IPT Essentials 接管 `TransportLine.SimulationStep`、`CalculateTargetVehicleCount` 附近调用、`CheckTransportLineVehicles` 和机型选择；它与无飞机是否有关，需要用诊断数据进一步隔离，不能直接归责。

### 已加入的定位手段

- 固定翼飞机速度独立为 `CarBanPolicy_SpeedPlane`，默认 0（原速）；客机、货机和其他固定翼均优先归到该类。
- 新增“输出航空诊断”按钮；进图约 10 秒自动输出一次。
- 诊断只读统计：飞机预制体、航空线路、站点、长度为 0、预算为 0、Info 缺失、原版目标车数、线路记录车辆、飞机实例及 WaitingPath/WaitingSpace/WaitingLoading/WaitingTarget/无 PathID 等。
- **飞机根因仍待重启后的两行航空诊断和游戏内观察确定。**

## 已由日志/IL 证实并修复的问题

1. `CommonBuildingAI.HandleCrime(ushort, ref Building data, int, int)` 的前缀误写 `buildingData`，Harmony 抛参数找不到，外层 try/catch 中断后续注册。已拆成 `HandleCrimePrefix(data)` 与 `HandleDeadPrefix(buildingData)`，并增加按真实参数名选择的适配方法；所有补丁经 `SafePatch` 独立容错。
2. TM:PE finalizer 原来传到 `harmony.Patch` 第 4 参（transpiler）。现走第 5 参 finalizer。
3. `CitizenManager.CreateCitizen` 的 4 参和 5 参重载是独立实现，5 参不转调 4 参；学历随机化现在两个都挂。
4. `PropInstance.CheckOverlap(ushort)` 与 `TreeInstance.CheckOverlap(uint)` 返回 void；不能使用 `ref ToolErrors/__result`。现在用 bool 前缀决定是否跳过原方法。
5. `homeCount` 对住宅不除以 5；工作、访问、乘客等计数有约 `(x + 4) / 5` 的转换。旧住宅缩容会释放有人居住的 Home 单元。现在只释放空置单元，已入住单元交给原版/RICO 的保留入住重建。
6. RICO `RecalculateCitizenUnits(BuildingInfo, bool)` 确实按预制体扫描全城；旧代码在同预制体每栋住宅循环中重复调用。现按 `BuildingInfo` 去重，每轮每种只调用一次。
7. 私楼 `m_waterConsumption` 等通用字段修改不能覆盖实际 `GetConsumptionRates` / `GetElectricityRate` / `GetWaterRate`。新增后缀清最终消耗、污水、垃圾产生，以及电/水/垃圾请求返回值。
8. 私楼火灾实际经各建筑 `GetFireParameters` 计算；新增后缀将最终 `fireHazard` 清 0，保留原方法的 `fireSize/fireTolerance` 和已有火灾处理。
9. 原污染只覆盖 `GetPollutionAccumulation`，漏了 `GetPollutionRates`、道路/轨道噪音、车辆噪音和活动噪音。已按实际方法补充。
10. Game Anarchy 的 IL 证明：地面/水污染清理分别调用 `NaturalResourceManager.AddPollutionDisposeRate` 和 `TerrainManager.WaterSimulation.AddPollutionDisposeRate`，噪音调用 `ImmaterialResourceManager.AddResource(NoisePollution, -100000)`。本 MOD 复用该路径，不直接写模拟线程中的水体 Cell。
11. 原 `m_problems = default(ProblemStruct)` 会掩盖所有问题。现只移除明确的服务/污染/税费问题，保留火灾、洪水、积雪、结构损坏、道路/航线未连接、撤离等。
12. 自动拆除和全城清扫原来从 Unity 主线程直接调用 `ReleaseBuilding`/改模拟缓冲。现统一排队到 `SimulationManager.AddAction`。
13. 数值备份以 Target+Field 去重；分类容量恢复时同步删除备份键，避免反复设置后无法回到最初值。回主菜单和禁用 MOD 会 `RestoreAll()`，禁用时按 Harmony ID 撤销补丁。
14. 一键开启不再包含 `UnlockEverything`，与“只开功能，不动解锁”一致；独立自动解锁开关和单独解锁按钮保留。

## 本机设置快照（只报告本 MOD 相关值）

2026-12-12 读取到：统一载客量 0；私家车/公共交通/特种/货运速度均为 30（3.0 倍），其他速度 0；住宅自定义 6000 户；学校/医疗容量 50000；车辆无碰撞、道路不限速、无污染、无垃圾、无犯罪/死亡、无服务需求等为开启。

这些值只代表当时 `gameSettings.cgs`。游戏退出时可能再次保存，后续以实际文件与设置界面为准。

## 源码拆分

v1.14 已将原单文件按职责拆为 partial 类：设置 UI、补丁注册、数值规则、人口/RICO、建筑服务、载具/放置、污染、消耗/火灾、航空诊断、运行时生命周期等。所有 `.cs` 均低于 500 行；`build.ps1` 自动编译根目录全部源文件。拆分前后 69 个原有方法签名逐项对比无缺失，编译通过。

## 2026-12-13 追加：旧飞艇容量与速度不生效

### 已证实的数据链

- 新日志确认 v1.14 注册完成，飞艇 `m_passengerCapacity=200`、公交和地铁分类均已写入；不是设置保存失败。
- `PassengerBlimpAI.GetPassengerCapacity` 与 `GetSize` 直接返回该字段，所以面板上限显示 200。
- `PassengerBlimpAI.CreateVehicle` 在载具生成时把该值传给 `CitizenManager.CreateUnits(passengerCount)`。
- `VehicleAI.EnsureCitizenUnits` 会遍历已有乘客单元并扣减 `passengerCount`，再为差额创建单元，适合给旧载具扩容。
- 用户观察到新飞艇可按设置载人、旧飞艇仍为原始 35，与“旧实例缺少新增乘客单元”完全一致。

### v1.14.1 处理

- 容量修改和进图后，在模拟线程遍历已创建车辆，按分类目标值调用 `EnsureCitizenUnits`，写回 `ref Vehicle`。
- 只补差额，不清空现有乘客，不强制释放已占用单元；输出 Vehicle 单元链节点统计。
- 普通车辆在最外层 `CalculateTargetSpeed` 最终结果上乘倍率；直接读取 `m_maxSpeed` 的 AI 使用字段倍率并跳过结果二次乘算。
- 新增 `速度首次采样` 日志，记录实际 AI、分类、倍率、是否字段速度、`m_maxSpeed` 和目标速度。

### 仍待复测

以上是 IL 证实的机制和代码处理，**尚未在 v1.14.1 重启后的游戏中验证**。需要确认旧飞艇补单元日志、实际载人数量，以及公交/地铁/火车/船/飞机/特种车辆的速度表现。

## 2026-12-13 追加：v1.16 提交前复核

- 速度：确认 `m_maxSpeed` 属于 `VehicleInfo`，改为写正确对象；AVO 显示换算为 `×6.25`，界面改为 km/h 绝对值。`ApplyVehicleSpeeds` 先恢复该字段备份再写入，修复分类归零和一键全关后的残留；速度缓存随设置刷新，全为 0 时跳过 `CalculateTargetSpeed` 前缀。
- 性能：建筑模拟前缀改用 30 帧设置快照，无相关开关时立即返回；问题位为空、计时器/缓冲已经是目标值时不重复写入。移除速度嵌套深度的线程静态计数和最终结果空转采样；兜底清扫、污染净化、货运诊断降频。
- 火葬场：IL 再次确认 `CommonBuildingAI.HandleDead` 在 `m_deadCount>0` 时累加 `m_deathProblemTimer`，并在达到 64 后持续添加运尸 TransferOffer；方法末尾按本地计算结果重写 `m_problems`。因此模拟前清死亡计时会延后/阻止订单，`NoDeath` 与 `NoCrime` 必须独立，且默认不能跳过 `HandleDead`。
- UI：补回拆分标签时漏掉的“禁止私家车出行”独立勾选；8 个标签和滚动布局仍待游戏内实际查看。
- 构建：`csc.exe` 增加 `/codepage:65001`，避免无 BOM 新源码中的中文被按系统代码页误读；本机无 `pwsh`，使用 Windows PowerShell `& .\build.ps1` 构建成功，DLL 源文件与部署副本 SHA256 一致。

以上除构建成功和既有 v1.15 货运恢复日志外，速度、帧率、火葬场实际收尸和标签 UI 均**待重启游戏验证**。

## 待游戏内验证

- 重启后确认当前版本的 `v1.16 补丁注册流程完成`，且没有成片 `单独补丁失败`。
- 查看两行航空诊断，再决定是否需要针对 IPT Essentials、机场道路/航线、外部连接或机型选择继续隔离。
- 分类载客量逐类修改后，确认日志有分类计数，且其他类型容量、车速、道路不被重写。
- 观察已有地面/水污染是否随净化速率下降，噪音图标是否不再新增；不要把“历史污染需要时间消退”误判为补丁完全无效。
- 观察商业库存、工业原料/产品、办公输出以及灾害/道路警告是否符合预期；尤其确认没有把机场/道路未连接警告清掉。
- 降低住宅户数后确认不会强制赶走已入住市民；RICO 重建只按预制体执行一次。
