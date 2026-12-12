# CarBanPolicy — Trae 交接说明

## 1. 项目目标

这是《城市：天际线》1.21.2-f5 的自建整合模组。目标不是做订阅模组索引或启动器，而是把需要的功能**真实实现到一个可长期自维护的模组里**，统一设置页、独立开关、局内动态生效。

- 唯一权威源码：`D:\trae\Cities-Skylines-CarBanPolicy\CarBanPolicy.cs`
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

脚本使用系统 `csc.exe`，引用游戏 Managed 目录和工坊 Harmony impostor，编译后自动复制到本地 Mods 目录。可用 `-GameDir` 或 `CS_GAME` 指定游戏目录，`CS_HARMONY` 指定 Harmony。

约束：

- 保持旧编译器可接受的 C# 语法：不要使用字符串插值、`?.`、`nameof` 等新语法。
- 游戏运行中覆盖 dll 不会让当前进程加载新代码；必须让用户重启游戏后验证。
- 不要移动部署目录，游戏只从该目录加载本地模组。

## 4. 代码结构与运行时约束

- `CarBanPolicyMod`：设置项、UI、Harmony 注册、数值规则、收入/人口/RICO 等逻辑。
- `CarBanPolicyTicker`：快捷键、定时清理、主线程任务队列、toast 和提示音。
- `CarBanPolicyLoading`：加载后调用补丁注册与数值应用。
- `BanState`：禁私家车开关状态。
- 所有 `SavedBool` / `SavedInt` 都是独立开关或数值；新功能默认关闭，并加入一键开启/关闭列表。
- 改设置应即时生效；涉及模拟数据的操作通过 `SimulationManager.AddAction` 排队到模拟线程，不能直接在不合适的线程操作。
- 解锁等需要主线程的操作走现有 pending 队列，不要再次引入 `Already in the same thread`。
- 修改预制体字段必须可恢复：`ReapplyAll()` 先 `RestoreAll()`，再按当前设置写入，防止重复放大或无法还原。

## 5. 已经踩过的坑（禁止回退）

1. **车辆无碰撞语义**：`CarAI.DisableCollisionCheck` 返回 `true` 表示关闭检测；`CarAI.CheckOverlap` 返回 `true` 表示“前方有重叠/有车”。无碰撞时 `CheckOverlap` 必须返回 **`false`**。曾错误返回 `true`，导致全城车辆卡死、路径单元只借不还、262144 路径池耗尽、外部道路也无车。
2. **车速是倍率，不是绝对值**：`m_maxSpeed = 原速 × 倍率`；0 恢复原速，1 原速，3 三倍。不要写固定绝对速度。
3. **收入倍率只挂 6 参末端**：`EconomyManager.AddResource` 的 3/4/5 参重载都会转调 6 参版本，多挂会重复放大。
4. **垃圾/污染从产生源归零**：垃圾拦 `GetGarbageRate` / `GetGarbageAmount`，污染噪音拦 `GetPollutionAccumulation`。不要退回“每 2 秒清了又长”的实现。
5. **RICO 必须单独适配**：RICO AI 子类不走原版入口。住宅户数拦 `PloppableRICO.GrowableResidentialAI.CalculateHomeCount`，单元创建拦 `CitizenUnitUtils.EnsureCitizenUnits`，全城重建调 `CitizenUnitUtils.RecalculateCitizenUnits`；岗位还要拦 RICO 的 `Growable*AI.CalculateWorkplaceCount`。
6. **RealPop2 冲突**：它会接管 `BuildingAI.EnsureCitizenUnits` 并跳过原方法，使我们挂在更底层的入口空转。当前用户环境已禁用 RealPop2；不要声称与它自动兼容，除非真正实现并验证兼容。
7. **Harmony 补丁签名**：void 方法不能挂带 `__result` 的前缀；static 方法反射必须带 `BindingFlags.Static`；RICO 静态 `EnsureCitizenUnits` 第一个参数名是 `instance`，不是 `__instance`。
8. **补丁注册容错**：单个补丁失败不能中断整段注册。新增补丁应独立 try/catch，并输出挂钩数量。
9. **快捷键**：F2 加 100 万，F3 切换建筑无碰撞，F4 加 1000 万；都有顶部 2.5 秒 toast 和蜂鸣。放需要贴水/贴路建筑前，F3 关闭建筑无碰撞。
10. **TM:PE**：其自身 `ThreadingExtension.OnBeforeSimulationFrame` 偶发 NRE，当前兜底通过反射查找并可能跳过。不要把这个跳过日志误判成我们模组崩溃，也不要为了强行兜底破坏补丁注册。

## 6. 验证要求

重启游戏后检查 `output_log.txt`：

- 搜 `[CarBanPolicy]`、`Exception`、`Simulation error`。
- 当前版本应出现 `v1.11 补丁已应用`（若后续提升版本，请同步更新此处和 README）。
- RICO 适配应输出住宅后缀、单元重建接入状态、岗位补丁数量。
- 需求常满应挂钩 3 个方法；收入倍率应挂钩 1 个方法。
- 修改住宅户数后，既要检查日志，也要在游戏 UI 看已建 RICO 住宅的户数上限是否立即变化。
- 开车辆无碰撞后，观察私家车、货运和外部连接车辆是否仍生成，路径单元占用是否持续上涨。
- 无垃圾/无污染要观察是否从源头不再出现，而不是只看图标被暂时清掉。

未经游戏内验证时，汇报必须明确写“已编译部署，待重启验证”，不能写“已确认生效”。

## 7. 其他模组与文件边界

- 81 格继续交给 81 Tiles 2；道路/管网放置无碰撞继续交给 Network Anarchy。这些涉及底层网格或 `NetTool`，不要为“全合并”硬做高风险替代。
- More Path Units 涉及编译期常量内联和整个路径池替换，也不要轻易合并。路径池满时先查车辆卡死/泄漏，不要直接归因于人口数量。
- 不擅自禁用、退订、移动其他模组，不擅自改存档。
- 模组启用状态在 `userGameState.cgs`，游戏运行时不要改（退出时可能被内存覆写）；确需修改必须先备份，并正确解析带连字符或不带连字符的 `.enabled` 键。
- 当前 RealPop2 与一批冗余模组已在用户本机禁用；这与 GitHub 源码状态是两回事。

## 8. Git 与交付

- 提交前同步 `README.md` 的功能、限制和验证状态。
- 提交信息写清行为变化和修复原因，不用“update”敷衍。
- 已配置 Git 凭据和代理；推送失败先诊断，不重复盲目写操作。
- 用户要求提交时再 `git add/commit/push`；不要顺手提交无关文件或旧 dll。
- 回复用户用简体中文、口语化、结论先行，明确区分“代码已改”“已编译部署”“已推送”“已进游戏验证”。
