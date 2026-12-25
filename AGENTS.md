# CarBanPolicy — Trae 交接说明

## 1. 项目目标

这是《城市：天际线》1.21.2-f5 的自建整合模组。目标不是做订阅模组索引或启动器，而是把需要的功能**真实实现到一个可长期自维护的模组里**，统一设置页、独立开关、局内动态生效。

- 唯一权威源码：`D:\trae\projects\Cities-Skylines-CarBanPolicy\CarBanPolicy.cs`
- 构建脚本：同目录 `build.ps1`
- 功能与兼容性说明：同目录 `README.md`
- GitHub：`https://github.com/District1655/Cities-Skylines-CarBanPolicy`（public / main）
- 游戏目录：`D:\Program Files\Steam\steamapps\common\Cities_Skylines`
- 游戏程序集：`Cities_Data\Managed`
- 游戏日志：`Cities_Data\output_log.txt`（每次启动重写）
- 部署目录：`%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\CarBanPolicy`
- 旧目录 `ModDev\CarBanPolicy` 是历史工作副本，**不要再在那里改代码**，避免双源码漂移。

## 2. 每次开工顺序

1. 先读本文件、`README.md` 和当前 `CarBanPolicy.cs`，不要凭旧对话记忆改。
2. `git status --short`，确认并保留用户已有改动。
3. 改动前先写清影响链路：补丁入口、调用者、数据字段、恢复路径、与 RICO/TM:PE 等模组的关系、回归点。
4. 对游戏 API 不凭印象猜签名；先反射或用 `System.Reflection.Metadata` 核验。IL 调用关系也要核实，尤其是重载是否互相转调。
5. 编译、部署、检查日志，再提交。不要只做“能编译”的修改就宣称游戏内验证通过。

## 3. 构建与部署

在仓库根目录执行：

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

本机没有 `pwsh` 时，可在现有 Windows PowerShell 中执行 `& .\build.ps1`；不要为了构建自动修改系统执行策略。

脚本使用系统 `csc.exe`，引用游戏 Managed 目录和工坊 Harmony impostor，编译后自动复制到本地 Mods 目录。可用 `-GameDir` 或 `CS_GAME` 指定游戏目录，`CS_HARMONY` 指定 Harmony。脚本编译仓库根目录全部 `*.cs`；`build.ps1` 自身保存为 UTF-8 with BOM，并给 `csc.exe` 传 `/codepage:65001`，避免 Windows PowerShell 5 误读中文，不要求每个新 `.cs` 都必须有 BOM。

2026-12-12 本机 `2040656402` 目录实际只有 `0Harmony_2.0.0.8/2.0.0.9/2.0.1.0_impostor.dll`，没有旧文档所写的 `2.2.2.0`；构建按实际最高版本选择。README 的“依赖 Harmony 2.2.2”指创意工坊运行时版本，不等于本机 impostor 文件名，不要凭文件名猜版本或从其他 MOD 随意复制。

约束：

- 保持旧编译器可接受的 C# 语法：不要使用字符串插值、`?.`、`nameof` 等新语法。
- 游戏运行中覆盖 dll 不会让当前进程加载新代码；必须让用户重启游戏后验证。
- 不要移动部署目录，游戏只从该目录加载本地模组。

## 4. 代码结构与运行时约束

- `CarBanPolicy.cs`：设置键、Saved 值、构造函数和公共状态（低于 500 行）。
- `SettingsUI.cs`：各标签页控件与回调；`SettingsTabs.cs`：原生 UITabstrip/UITabContainer 分类和滚动；`PatchRegistration.cs`：Harmony 注册与 SafePatch。
- `CargoDiagnostics.cs`：只读货运车辆/等待状态汇总。
- `NumericRules.cs`：数值应用、备份恢复、岗位分配；`PopulationPatches.cs`：住宅重建/税收。
- `WorkplaceResidentialPatches.cs`：岗位、RICO、住宅单元；`BuildingServicePatches.cs`：商业/工业/办公、犯罪/尸体/工人。
- `VehicleAndPlacementPatches.cs`：车辆/建筑/摆件无碰撞和禁私家车概率。
- `RuntimeLifecycle.cs`：BanState、Ticker、Loading。
- `ReviewSettings.cs`：分类载客量、固定翼速度设置、旧统一容量迁移。
- `PollutionPatches.cs`：建筑/道路/车辆/活动噪音、水污染读数与地面/水体净化。
- `ConsumptionFirePatches.cs`：水电/污水/垃圾实际产生和请求、火灾参数。
- `AviationDiagnostics.cs`：只读航空线路与飞机实例诊断。
- `BuildingMaintenance.cs`：模拟线程上的定时兜底清扫/自动拆除。
- `CarBanPolicyTicker`：快捷键、任务队列、toast 和提示音。
- `CarBanPolicyLoading`：加载后调用补丁注册与数值应用，卸载时恢复预制体。
- `BanState`：禁私家车开关状态。
- 新增独立职责继续放新 partial 文件；不要把新功能全部塞回 `CarBanPolicy.cs`。
- 所有 `SavedBool` / `SavedInt` 都是独立开关或数值；新功能默认关闭，并加入一键开启/关闭列表。
- 改设置应即时生效；涉及模拟数据的操作通过 `SimulationManager.AddAction` 排队到模拟线程，不能直接在不合适的线程操作。
- 解锁等需要主线程的操作走现有 pending 队列，不要再次引入 `Already in the same thread`。
- 修改预制体字段必须可恢复：`ReapplyAll()` 先 `RestoreAll()`，再按当前设置写入，防止重复放大或无法还原。

## 5. 已经踩过的坑（禁止回退）

1. **车辆无碰撞语义**：`CarAI.DisableCollisionCheck` 返回 `true` 表示关闭检测；`CarAI.CheckOverlap` 返回 `true` 表示“前方有重叠/有车”。无碰撞时 `CheckOverlap` 必须返回 **`false`**。曾错误返回 `true`，导致全城车辆卡死、路径单元只借不还、262144 路径池耗尽、外部道路也无车。
2. **车速字段和单位**：`m_maxSpeed` 在 **`VehicleInfo`** 上，不在 `VehicleAI` 或其子类上；写 AI 会因 `FindField` 失败而静默无效。AVO 已核实显示 `km/h = m_maxSpeed × 6.25`，反向为 `m_maxSpeed = km/h ÷ 6.25`。v1.16 起界面使用 km/h 绝对值，0 恢复原速；不得再把旧的 0.1 倍率 SavedInt 当 km/h。普通车辆 `CalculateTargetSpeed` 取 `min(弯道, 8 × speedLimit, m_maxSpeed)`，因此还要在后缀/前缀中放开道路限速项，且保留弯道限制。
3. **收入倍率只挂 6 参末端**：`EconomyManager.AddResource` 的 3/4/5 参重载都会转调 6 参版本，多挂会重复放大。
4. **垃圾/污染从产生源归零**：垃圾拦 `GetGarbageRate` / `GetGarbageAmount`，污染噪音拦 `GetPollutionAccumulation`。不要退回“每 2 秒清了又长”的实现。
5. **全建筑服务需求走模拟源头**：给所有 `BuildingAI.SimulationStepActive` 加前后缀。垃圾产生率归零且模拟前清缓冲；缺工人在 `HandleWorkers` 后缀立即清问题位。`NoServiceProblems` 不得补满商业/工业库存或清产品（那会消除货运订单），该逻辑只属于独立 `NoGoodsFlowCheat`。`HandleCrime` 可在独立开关下阻止警车；**`HandleDead` 默认必须放行**，否则没有运尸订单、火葬场不收尸；只有独立 `StopHearseRequests` 开启时才跳过。`NoDeath` 只控制死亡图标，不得与 `NoCrime` 绑定，也不得在模拟前清零运尸计时；原 `HandleDead` 末尾会按计时重写问题位，隐藏图标应在模拟后处理。保留低频 ticker 兜底，不要退回只定时清图标的实现。
6. **道路与载具修改边界**：道路不限速只能改 `ItemClass.Service.Road`，不得改飞机/船舶航线和火车轨道 NetInfo。载客容量输入走 `ReapplyVehicleCapacityOnly()`，不得为改一个容量全量重应用道路、建筑、车速。`CreateUnits` 的载客容量每 5 人占一个居民单元，高容量有池消耗风险；它本身不控制外部载具生成，排查时不要凭猜测归因。**旧载具容量必须补单元**：`CreateVehicle` 只在生成时按当时 `m_passengerCapacity` 调 `CreateUnits`，之后改预制体不会扩容；应对已有载具在模拟线程调 `VehicleAI.EnsureCitizenUnits`（内部扣除已有 Vehicle 单元，只补差额），并把 ref `Vehicle` 写回 `m_vehicles.m_buffer`。速度写 `VehicleInfo.m_maxSpeed`，并在 `CalculateTargetSpeed` 前缀按需提高 `speedLimit`（基础公式含 `8 × speedLimit`），不要覆盖最终结果或删除弯道限制。所有速度写入统一走 `ApplyVehicleSpeeds`：先恢复 `m_maxSpeed` 备份再按当前设置写入，分类归零/一键全关才不会残留；不要重新引入第二份写入循环。
7. **RICO 必须单独适配**：RICO AI 子类不走原版入口。住宅户数拦 `PloppableRICO.GrowableResidentialAI.CalculateHomeCount`，单元创建拦 `CitizenUnitUtils.EnsureCitizenUnits`，全城重建调 `CitizenUnitUtils.RecalculateCitizenUnits`；岗位还要拦 RICO 的 `Growable*AI.CalculateWorkplaceCount`。
8. **RealPop2 冲突**：它会接管 `BuildingAI.EnsureCitizenUnits` 并跳过原方法，使我们挂在更底层的入口空转。2026-12-12 本机启用状态仍需按 `userGameState.cgs` 重新确认；不要声称已自动兼容，除非真正实现并验证兼容。
9. **Harmony 补丁签名**：void 方法不能挂带 `__result` 的前缀；static 方法反射必须带 `BindingFlags.Static`；RICO 静态 `EnsureCitizenUnits` 第一个参数名是 `instance`，不是 `__instance`。
10. **补丁注册容错**：单个补丁失败不能中断整段注册。新增补丁应独立 try/catch，并输出挂钩数量。
11. **快捷键**：F2 加 100 万，F3 切换建筑无碰撞，F4 加 1000 万；都有顶部 2.5 秒 toast 和蜂鸣。放需要贴水/贴路建筑前，F3 关闭建筑无碰撞。
12. **TM:PE**：其自身 `ThreadingExtension.OnBeforeSimulationFrame` 偶发 NRE，当前兜底通过反射查找并可能跳过。`harmony.Patch` 的第 4 个修复参数是 transpiler，finalizer 必须走第 5 个参数。不要把跳过日志误判成我们模组崩溃，也不要为了强行兜底破坏补丁注册。
13. **住宅缩容不能赶人**：`homeCount` 对住宅就是 Home 单元数，不除以 5；工作/访问/乘客等才约每 5 个占一个单元。降低目标时只能释放空置 Home，不得释放有人居住的单元。RICO `RecalculateCitizenUnits(BuildingInfo,true)` 会按预制体扫全城，同 `BuildingInfo` 每轮只调用一次。
14. **污染/消耗/火灾要改最终结果**：私楼实际消耗走 `GetConsumptionRates` 与 `GetElectricityRate/GetWaterRate`，只改通用 AI 字段会空转；应在原算法后清引用参数/返回值。火灾走各建筑 `GetFireParameters`，后缀清 `fireHazard`，不要全清 `Building.m_problems`，必须保留火灾、洪水、结构损坏、道路/航线未连接等灾害和连通性警告。
15. **线程与恢复**：自动拆除和建筑缓冲清扫必须通过 `SimulationManager.AddAction` 在模拟线程执行。`SetNum` 同一 Target+Field 只备份第一次原值；分类容量单独恢复时也要移除对应备份键。回主菜单/禁用 MOD 要 `RestoreAll()`，不得把速度、消耗等修改带到其他存档。

## 6. 验证要求

重启游戏后检查 `output_log.txt`：

- 搜 `[CarBanPolicy]`、`Exception`、`Simulation error`。
- 当前版本应出现 `v1.16 补丁注册流程完成`（若后续提升版本，请同步更新此处和 README）。
- 速度提交后应出现 `车速设置 -> N km/h`、`车速 km/h 已独立应用` 和至多 6 条 `速度写入` 实测值；若没有 `速度写入`，检查分类/设置值，不要只看扫描总数。
- 设置页顶部应有 8 个标签：快速操作、人口岗位、公共服务、载具容量、速度交通、城市治理、建造与市民、资金与信息；每页可独立滚动。若 `SettingsTabs` 初始化失败会回退原单页，并输出警告。
- `NoServiceProblems` 不得再补满商业/工业库存或清零产品；该逻辑只属于独立的 `NoGoodsFlowCheat`（默认关闭，不加入一键全开），否则会消除货运订单。货运诊断默认每 120 秒输出一次。
- 火葬场不处理遗体时，先确认 `StopHearseRequests=false`；`NoDeath` 只清图标，不能阻止原 `HandleDead` 生成运尸订单。还需观察火葬场预算、车辆、道路连通和等待装卸，不能把所有积压都归因于本模组。
- 容量修改后应出现 `已有载具乘客单元刷新完成`，并有 Passenger/Vehicle 单元节点统计；速度补丁应输出 `最终速度计算补丁挂钩`，首次非零速度采样应显示实际 AI、分类、目标 km/h 和 `m_maxSpeed`。
- 应看到污染扩展、水电/垃圾/火灾、服务模拟、工人与尸体/犯罪请求的分项计数；单个补丁失败会单独警告，不得再让一个签名错误中断后续 RICO/污染/航空之外的注册。
- 进图约 10 秒或点击“输出航空诊断”后，应有两行 `航空诊断`；排查无飞机时先看目标车数、线路长度/预算和等待 Path/Space/Loading 计数。诊断只读，不得为了让日志好看而修改线路。
- RICO 适配应输出住宅后缀、单元重建接入状态、岗位补丁数量。
- 需求常满应挂钩 3 个方法；收入倍率应挂钩 1 个方法。
- 修改住宅户数后，既要检查日志，也要在游戏 UI 看已建 RICO 住宅的户数上限是否立即变化。
- 开车辆无碰撞后，观察私家车、货运和外部连接车辆是否仍生成，路径单元占用是否持续上涨。
- 无垃圾/无污染要观察是否从源头不再出现，而不是只看图标被暂时清掉。
- 开无服务需求后，商业库存应保持、工业原料不清零、产品/办公输出不积压；垃圾、缺货、缺买家、缺原料、缺工人、犯罪和尸体需求图标不应反复出现，也不应持续呼叫垃圾车、警车或灵车。住宅、公共建筑和 RICO 建筑都要检查。
- 修改飞机/火车/船容量时，日志应出现“载客容量已独立应用”，且不应同时出现全量数值规则日志；检查外部连接和线路载具是否正常生成，飞机航线/火车轨道速度是否保持原值。

未经游戏内验证时，汇报必须明确写“已编译部署，待重启验证”，不能写“已确认生效”。

## 7. 其他模组与文件边界

- 81 格继续交给 81 Tiles 2；道路/管网放置无碰撞继续交给 Network Anarchy。这些涉及底层网格或 `NetTool`，不要为“全合并”硬做高风险替代。
- More Path Units 涉及编译期常量内联和整个路径池替换，也不要轻易合并。路径池满时先查车辆卡死/泄漏，不要直接归因于人口数量。
- 不擅自禁用、退订、移动其他模组，不擅自改存档。
- 模组启用状态在 `userGameState.cgs`，游戏运行时不要改（退出时可能被内存覆写）；确需修改必须先备份，并正确解析带连字符或不带连字符的 `.enabled` 键。
- 2026-12-12 直接读取 `userGameState.cgs` 时，RealPopRevisited（创意工坊 `2025147082`）记录仍为 enabled；旧“RealPop2 已禁用”的说法已过时。不要替用户禁用，也不要声称已兼容；GitHub 源码状态与本机模组状态仍是两回事。

## 8. Git 与交付

- 提交前同步 `README.md` 的功能、限制和验证状态。
- 提交信息写清行为变化和修复原因，不用“update”敷衍。
- 已配置 Git 凭据和代理；推送失败先诊断，不重复盲目写操作。
- 用户要求提交时再 `git add/commit/push`；不要顺手提交无关文件或旧 dll。
- 回复用户用简体中文、口语化、结论先行，明确区分“代码已改”“已编译部署”“已推送”“已进游戏验证”。
