## 1. Scope 确认

- [x] 1.1 阅读 `add-behavior-program-static-config-tables` 的 `proposal.md`、`design.md`、`tasks.md`，确认 `尝试移动` 生成 catalog 已存在。
- [x] 1.2 阅读 `behavior-program-runtime`、`behavior-move-push`、`runtime-world-editor` 当前 spec。
- [x] 1.3 对照旧硬编码 MoveRequest 与当前配置 VM MoveRequest 的字段差异。
- [x] 1.4 确认本 change 不新增管线、不新增 EventBus、不新增独立 Move 执行路径。

## 2. 配置与生成

- [x] 2.1 更新 Python writer 中 `尝试移动` step 0 的 priority 为 1。
- [x] 2.2 运行 `Tool/gen-behavior-static-config.ps1` 重新生成 Excel / Luban JSON / Unity catalog。
- [x] 2.3 确认 `BehaviorProgramStep.xlsx` 中 `WaitRequest(移动请求)` priority 为 1。
- [x] 2.4 确认 `behavior_program_steps.json` 中 `移动请求` step priority 为 1。
- [x] 2.5 确认 `BehaviorGeneratedDefinitionCatalog.cs` 中 step 0 priority 为 1。
- [x] 2.6 确认配置表没有新增 direction、target entity、blocker、winner 或当前格查询字段。
- [x] 2.7 新增 `BehaviorCommandBinding.xlsx`，配置 `调试移动 -> 尝试移动 / 网格位移输入 / 移动请求 / Owner目标`。
- [x] 2.8 新增 `Command` 与 `CommandTargetBinding` 的 IdRegistry 显式数字 id。
- [x] 2.9 生成 `behavior_command_bindings.json` 与 `BehaviorGeneratedCommandBindingCatalog.cs`。
- [x] 2.10 确认 command binding 配置没有写入方向值、运行时 target entity、blocker、winner 或当前格查询字段。

## 3. Runtime 输入转交

- [x] 3.1 新增或调整启动请求运行时输入承载方式，优先复用现有 `MoveDirection`。
- [x] 3.2 让 `BehaviorStartRequestSystem` 创建 runtime 时保留本次启动输入。
- [x] 3.3 让 `BehaviorProgramRuntimeAdvanceSystem` 创建 `WaitRequest(移动请求)` request 时转交 `MoveDirection`。
- [x] 3.4 让配置 VM 创建的 Move request 使用 `runtime.Owner` 作为 `Actor`。
- [x] 3.5 让配置 VM 创建的 Move request 使用 `runtime.Owner` 作为 Move 的 `Target`。
- [x] 3.6 保持非 Move request 不被错误添加 MovePush 输入。
- [x] 3.7 保持 VM 不写 `GridPosition`、resolver output、movement contribution、plan 或 commit fact。

## 4. Move 入口迁移

- [x] 4.1 将 Runtime World Editor 的 Move 操作改为创建 `BehaviorStartRequest(DefinitionId = 3001)`。
- [x] 4.2 Runtime World Editor Move 操作在启动请求实体上携带本次 `MoveDirection`。
- [x] 4.3 Debug PlayerControl 复用迁移后的 Runtime World Editor Move 行为启动入口。
- [x] 4.4 迁移后真实调试 / 玩家入口不再直接创建 `BehaviorRequest(Move)`。
- [x] 4.5 保留 MovePush 模块测试内部直接构造 Move request 的测试 helper。
- [x] 4.6 保持 MovePush downstream Push request 创建逻辑不变。
- [x] 4.7 Runtime World Editor Move 启动入口从 generated command binding 读取 behavior definition、request type 与 target binding。
- [x] 4.8 真实入口不再硬编码 `尝试移动` definition id 或 `移动请求` request id，只保留稳定 `调试移动` command id。

## 5. EditMode 测试

- [x] 5.1 新增测试：配置行为发出的 Move request 字段等价旧入口语义。
- [x] 5.2 测试配置行为 Move request `Actor = actor`。
- [x] 5.3 测试配置行为 Move request `Target = actor`。
- [x] 5.4 测试配置行为 Move request 带 `MoveDirection`。
- [x] 5.5 测试配置行为 Move request `Priority = 1`。
- [x] 5.6 测试缺少方向输入时配置行为 Move request 仍走现有 missing input 失败路径，不写权威事实。
- [x] 5.7 测试 Runtime World Editor Move 操作创建 `BehaviorStartRequest` 而不是直接创建 Move request。
- [x] 5.8 测试 Debug PlayerControl 键盘移动最终通过 `BehaviorStartRequest` 进入行为 VM。
- [x] 5.9 测试 Runtime World Editor / Debug PlayerControl 入口经过 full tick 后出现标准 Move request。
- [x] 5.10 测试迁移后的 Move request 仍经过 MovePush declaration。
- [x] 5.11 测试迁移后的空格移动仍通过 Movement Reducer、Plan Arbitration、Commit 写 `GridPosition`。
- [x] 5.12 测试迁移后的撞墙移动仍通过 request lifecycle 产出 blocked / failed terminal。
- [x] 5.13 测试迁移后的撞 PushBox 移动仍只由 MovePush handler 创建 downstream Push request。
- [x] 5.14 测试真实入口源码中不再保留直接创建 `BehaviorRequest(Move)` 的并行 helper。
- [x] 5.15 测试 `调试移动` command binding 来自 generated static config。
- [x] 5.16 测试 command binding generated catalog 不包含方向值或运行时实体值。
- [x] 5.17 测试 generated command binding catalog 不进入 behavior VM hot path 目录，Program Runtime hot path 不读取该 catalog。

## 6. 文档

- [x] 6.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录运行时输入转交边界。
- [x] 6.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录真实 Move 入口改为启动 `尝试移动` 行为。
- [x] 6.3 更新 `docs/Path/Presentation/runtime-world-editor-path.md`，记录 Runtime World Editor 不再直接创建 Move request。
- [x] 6.4 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 7. 自动验证

- [x] 7.1 运行行为静态配置生成工具层测试。
- [x] 7.2 运行 `openspec validate refactor-move-entry-to-behavior-definition --strict --no-interactive`。
- [x] 7.3 通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 7.4 通过 Unity MCP 运行 `BehaviorMovePushTests`。
- [x] 7.5 通过 Unity MCP 运行 `RuntimeWorldEditorTests`。
- [x] 7.6 通过 Unity MCP 运行 `MovePushDebugPlayerControlTests`。
- [x] 7.7 Unity MCP 已连接并完成测试，未使用 batchmode。
- [x] 7.8 重新运行行为静态配置生成工具层测试，覆盖 command binding 校验。
- [x] 7.9 重新通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 7.10 重新通过 Unity MCP 运行 `RuntimeWorldEditorTests`。
- [x] 7.11 重新通过 Unity MCP 运行 `MovePushDebugPlayerControlTests`。
- [x] 7.12 重新通过 Unity MCP 运行 `MovePushDebugPlaytestTests`。

## 8. 手动端到端验证

- [x] 8.1 手动验证：打开 Runtime World Editor，选中 Actor，点击 Move Right 后不直接生成旧入口 Move request，而是启动 `尝试移动` 行为。
- [x] 8.2 手动验证：运行 full tick 后能看到 VM 发出的标准 Move request，方向为 Right，target 为 Actor。
- [x] 8.3 手动验证：前方为空时 Actor 仍通过现有 Commit 移动到目标格。
- [x] 8.4 手动验证：前方是 Wall 时 Move request 仍通过现有 lifecycle 失败 / 阻塞，不写错误位置。
- [x] 8.5 手动验证：前方是 PushBox 时仍由 MovePush handler 创建 downstream Push request，入口本身不创建 Push request。
- [x] 8.6 手动验证：确认方向没有写入 Excel 配置表。
- [x] 8.7 手动验证：确认 `BehaviorCommandBinding.xlsx` 只配置 `调试移动 -> 尝试移动 / 移动请求 / Owner目标`，不配置具体方向。

## 9. 收口

- [x] 9.1 确认真实入口不再存在直接 MoveRequest 分裂链路。
- [x] 9.2 确认 MovePush 管线测试仍可直接构造 MoveRequest 验证模块内部行为。
- [x] 9.3 确认所有任务真实完成后再勾选 checklist。
