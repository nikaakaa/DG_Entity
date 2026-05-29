## 1. Scope 确认

- [x] 1.1 阅读 `behavior-program-runtime`、`behavior-static-config`、`behavior-static-config-tables`、`behavior-service-modular-contracts` 当前 spec。
- [x] 1.2 阅读 `BehaviorRuntimeRequestInputTransfer.cs`，确认当前只有 `MoveDirection` 泄漏到 Program Runtime input transfer。
- [x] 1.3 阅读 `BehaviorStaticConfigComponents.cs`，确认 `BehaviorCoreStaticIds` 中具体业务 id 的当前使用点。
- [x] 1.4 阅读 MovePush declaration / generated catalog / writer，确认 `GridDisplacementInput` 和 `TargetScopedRigidBodyResolver` 的配置来源。
- [x] 1.5 确认本 change 不处理 ResultReason 模块化、Debug command executor 泛化或非 movement commit。

## 2. Runtime input transfer 边界

- [x] 2.1 设计最小 typed input transfer seam，使 Program Runtime 不直接引用 MovePush typed input。
- [x] 2.2 将 `MoveDirection` 从 `BehaviorRuntimeRequestInputTransfer` 的直接引用中移除。
- [x] 2.3 将 Move start request 到 runtime 的 `MoveDirection` 复制迁移到 MovePush 模块 adapter 或等价 approved static config adapter。
- [x] 2.4 将 runtime 到 emitted Move request 的 `MoveDirection` 复制迁移到 MovePush 模块 adapter 或等价 approved static config adapter。
- [x] 2.5 保持 `BehaviorRuntimeRequestInputTarget` 的 target 转交语义不变。
- [x] 2.6 保持非 Move request 不自动收到 `MoveDirection`。
- [x] 2.7 确认 adapter 不读取 Excel / Luban 原始数据、不解析目标、不创建 movement contribution、不创建 plan、不创建 downstream Push、不写权威事实。

## 3. Static id ownership

- [x] 3.1 从 `BehaviorCoreStaticIds` 移除或迁出 `GridDisplacementInput`。
- [x] 3.2 从 `BehaviorCoreStaticIds` 移除或迁出 `TargetScopedRigidBodyResolver`。
- [x] 3.3 为 Movement / MovePush 模块提供清晰的静态 id 所有权位置或 generated id 读取方式。
- [x] 3.4 更新 generated catalog 生成器或 catalog 输出，使运行时数字 id 仍来自 `IdRegistry`。
- [x] 3.5 更新 MovePush declaration 引用，不再从 Core static id 读取 Movement / RigidBody 具体 id。
- [x] 3.6 确认现有数字 id 不变，避免破坏 Excel / Luban / generated catalog 等价性。

## 4. 测试

- [x] 4.1 新增或更新 EditMode 测试：Program Runtime hot path 不引用 `MoveDirection`。
- [x] 4.2 新增或更新 EditMode 测试：`尝试移动` start request 携带 `MoveDirection` 时，VM emitted Move request 仍获得同一方向。
- [x] 4.3 新增或更新 EditMode 测试：非 Move request 不会收到 Move input。
- [x] 4.4 新增或更新 EditMode 测试：MovePush adapter 不写 `GridPosition`、resolver output、movement contribution、plan、downstream Push 或 `BehaviorResult`。
- [x] 4.5 新增或更新 EditMode 测试：`BehaviorCoreStaticIds` 不再暴露 Movement / RigidBody 具体 id。
- [x] 4.6 新增或更新工具层测试：生成 catalog 中 Movement / RigidBody id 仍来自 `IdRegistry`。
- [x] 4.7 通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 4.8 通过 Unity MCP 运行 `BehaviorMovePushTests`。
- [x] 4.9 通过 Unity MCP 运行 `BehaviorServiceModularContractTests`。
- [x] 4.10 通过 Unity MCP 运行 `RuntimeWorldEditorTests`。
- [x] 4.11 如果 Unity MCP 未连接，停止并让用户运行 Unity EditMode 测试；禁止 batchmode 测试。

## 5. 文档

- [x] 5.1 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 Program Runtime 不直接拥有具体 typed input transfer。
- [x] 5.2 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录 MovePush 模块 adapter 负责 `MoveDirection` 转交。
- [x] 5.3 如有需要，更新静态配置 Goal / Path 文档，明确 Core static ids 与模块 id 所有权。
- [x] 5.4 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 6. 手动端到端验证

- [x] 6.1 手动验证：Runtime World Editor 点击 Move Right 仍启动 `尝试移动` 行为，用户确认功能正常。
- [x] 6.2 手动验证：full tick 后 emitted Move request 仍携带 Right 方向，target 仍为 Actor，用户确认功能正常。
- [x] 6.3 手动验证：前方为空时 Actor 仍通过 Commit 移动到目标格，用户确认功能正常。
- [x] 6.4 手动验证：前方是 Wall 时仍通过 lifecycle 失败 / 阻塞，不写错误位置，用户确认功能正常。
- [x] 6.5 手动验证：前方是 PushBox 时仍由 MovePush handler 创建 downstream Push request，入口和 adapter 不创建 Push request，用户确认功能正常。
- [x] 6.6 手动验证：Excel 配置仍不包含具体方向、target entity、blocker、winner 或本次执行数值，用户确认功能正常。

## 7. Final Validation

- [x] 7.1 运行 `openspec validate refactor-behavior-input-boundaries --strict --no-interactive`。
- [x] 7.2 确认所有任务真实完成后，再把 checklist 改成 `- [x]`。
