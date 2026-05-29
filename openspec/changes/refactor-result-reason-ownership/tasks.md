## 1. Scope 确认

- [x] 1.1 阅读 `behavior-static-config`、`behavior-service-modular-contracts`、`behavior-move-push`、`behavior-request-lifecycle` 当前 spec。
- [x] 1.2 搜索 `BehaviorResultReasons.PushRequestCreated` 所有生产代码引用。
- [x] 1.3 搜索测试中 `PushRequestCreated` 的断言位置，区分模块测试、VM 分支测试和调试展示测试。
- [x] 1.4 确认 `IdRegistry` 中 `推动请求已创建` 已是 `kind = ResultReason` 且 `owner = MovePush`。
- [x] 1.5 确认本 change 不处理 Trace kind 泛化、Debug command 泛化、非 movement commit 或新增 result lifecycle。

## 2. Result reason 所有权

- [x] 2.1 在 MovePush 模块侧增加 `BehaviorMovePushResultReasons.PushRequestCreated` 或等价模块静态 id 访问点。
- [x] 2.2 从 Pipeline common `BehaviorResultReasons` 移除 `PushRequestCreated`。
- [x] 2.3 移除 `BehaviorResultReasonId.ToString()` 中对 `PushRequestCreated` 的业务专属分支。
- [x] 2.4 将 MovePush 生产代码引用改为模块侧 reason 常量。
- [x] 2.5 将 VM / generated transition 相关测试改为用 generated id 或 MovePush 模块 reason 常量验证，不再从 Pipeline common 读取 MovePush reason。
- [x] 2.6 保持 `PushRequestCreated` 数字 id 为 `9`，不改 Excel / Luban / generated catalog 语义。

## 3. 配置与生成器验证

- [x] 3.1 检查 `write_behavior_static_config_tables.py` 中 `推动请求已创建` owner 仍为 `MovePush`。
- [x] 3.2 检查 `generate_behavior_static_catalog.py` 继续把 result transition reason 解析为数字 id。
- [x] 3.3 更新工具层测试，显式断言 `推动请求已创建` 是 MovePush-owned ResultReason。
- [x] 3.4 确认生成文件未受本 change 影响，无需重新生成 behavior static catalog。
- [x] 3.5 确认 generated `BehaviorGeneratedDefinitionCatalog` 中 `PushRequestCreated` branch 仍使用数字 id `9`。

## 4. 测试

- [x] 4.1 新增或更新 EditMode 测试：Pipeline common lifecycle components 不包含 `PushRequestCreated`。
- [x] 4.2 新增或更新 EditMode 测试：MovePush 模块 reason 常量与 generated / IdRegistry 数字 id 一致。
- [x] 4.3 新增或更新 EditMode 测试：MovePush downstream push 仍写同一个 reason id。
- [x] 4.4 新增或更新 EditMode 测试：VM `PushRequestCreated` branch 仍不重复发 downstream push。
- [x] 4.5 运行工具层 behavior static catalog generation 测试。
- [x] 4.6 通过 Unity MCP 运行 `BehaviorMovePushTests`。
- [x] 4.7 通过 Unity MCP 运行 `BehaviorProgramRuntimeFoundationTests`。
- [x] 4.8 通过 Unity MCP 运行 `BehaviorStructuredTraceTests`。
- [x] 4.9 通过 Unity MCP 运行 `RuntimeWorldEditorTests`。
- [x] 4.10 Unity MCP 已连接并完成相关 EditMode 测试，未触发 batchmode fallback。

## 5. 文档

- [x] 5.1 更新 `docs/Path/Service/Behavior/move-push-business-path.md`，记录 `PushRequestCreated` reason 归属 MovePush 模块。
- [x] 5.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 VM branch 只消费数字 `ResultReasonId`，不要求 Pipeline common 认识模块 reason。
- [x] 5.3 确认静态配置 owner 规则已由本 change spec 与现有 generated config 验证覆盖，无需额外 Goal / Path 修改。
- [x] 5.4 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。

## 6. 手动端到端验证

- [ ] 6.1 手动验证：Runtime World Editor 推箱子时 source MoveRequest 仍显示 / 记录为 `PushRequestCreated` 等价结果。
- [ ] 6.2 手动验证：PushRequest 仍在下一 tick 或 pending full tick 中走标准 MovePush 管线。
- [ ] 6.3 手动验证：VM 对 `PushRequestCreated` branch 的行为不变，不重复创建等价 PushRequest。
- [ ] 6.4 手动验证：Excel / Luban 表里 `推动请求已创建` 仍是 `ResultReason`，owner 为 `MovePush`，运行时没有方向、target、winner 等运行时值。

## 7. Final Validation

- [x] 7.1 运行 `openspec validate refactor-result-reason-ownership --strict --no-interactive`。
- [ ] 7.2 确认所有任务真实完成后，再把 checklist 改成 `- [x]`。
