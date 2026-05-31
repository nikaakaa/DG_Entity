## 1. 调研与边界确认
- [x] 1.1 阅读 `openspec/AGENTS.md`、`openspec/project.md`。
- [x] 1.2 运行 `openspec list` 和 `openspec list --specs`。
- [x] 1.3 阅读 `gameplay-effect`、`gameplay-pipeline-contract`、`runtime-folder-layout`、`relation-protocol` 当前 spec。
- [x] 1.4 检查当前 `OwnedGameplayTag`、`GameplayModifierAggregate`、`PushableTag`、`RopeableTag`、Port alias、Relation marker 和 Movement marker 使用点。
- [x] 1.5 列出短期兼容入口和长期 contract 入口。

## 2. Contract Surface 设计
- [x] 2.1 新增 `gameplay-contract-surface` capability delta。
- [x] 2.2 定义公开语义契约、派生视图、兼容事实、权威事实四类概念。
- [x] 2.3 定义 GE apply/remove 对外 helper 只能创建 request。
- [x] 2.4 定义 tag / modifier query 只读 GE 派生视图。
- [x] 2.5 定义 Movement / Rope / Relation concrete marker catalog 的 owner 规则。
- [x] 2.6 定义 legacy ECS tag 和旧 Port alias 的 compatibility-only 迁移规则。

## 3. Runtime 实现
- [x] 3.1 新增 Gameplay Contract Surface 目录或等价薄入口位置。
- [x] 3.2 新增 `GameplayEffectCommands` 或等价 helper，只创建 `GameplayEffectApplyRequest` / `GameplayEffectRemoveRequest`。
- [x] 3.3 新增或整理 gameplay tag / modifier semantic query，外部不直接扫描 GE internal buffers。
- [x] 3.4 调整 Movement capability query，保持 `PushableTag` 兼容读取只在 query 内。
- [x] 3.5 调整 Rope capability query，避免直接依赖 GE core static marker owner。
- [x] 3.6 标注或收口 `GameplayPortTagIds` / `GameplayPortEffectSpecIds` / `PortEffectSpecRegistration` 为兼容入口。
- [x] 3.7 确保 Relation adapter 仍只通过 Relation Protocol / BodySource grant 输入改 Relation。
- [x] 3.8 确保不新增 ECS authority fact、EventBus、TickPipeline stage 或长期缓存。

## 4. 自动测试
- [x] 4.1 新增 EditMode 测试：GE command helper 只创建 apply/remove request，不创建 active effect。
- [x] 4.2 新增 EditMode 测试：tag query 只读 `OwnedGameplayTag`，不读取 concrete spec id。
- [x] 4.3 新增 EditMode 测试：modifier query 只读 `GameplayModifierAggregate`，不写 Attribute / GE authority。
- [x] 4.4 新增 EditMode 测试：Movement query 可读取 `Movement.Pushable`，legacy `PushableTag` 仅作为兼容入口。
- [x] 4.5 新增 EditMode 测试：Rope query 可读取 `Ropeable` marker，legacy `RopeableTag` 仅作为兼容入口。
- [x] 4.6 新增 EditMode 测试：公开契约入口不写 `GridPosition`、`GraphEdge`、`BodyMember`、`BodySourceTag<TScope>`、`BehaviorRequest` 或 Presentation authority。

## 5. 文档
- [x] 5.1 新增 `docs/Goal/Service/Gameplay/gameplay-contract-surface-goal.md`。
- [x] 5.2 新增 `docs/Path/Service/Gameplay/gameplay-contract-surface-path.md`。
- [x] 5.3 更新 `gameplay-effect-path.md`，说明 GE core 与 contract surface 的关系。
- [x] 5.4 更新 `gameplay-tag-path.md`，说明 shared tag abstraction 与公开语义 query 的区别。
- [x] 5.5 更新 Relation adapter Path，说明 marker catalog owner 和 compatibility alias。
- [x] 5.6 更新 Movement / Rope Path，说明 legacy ECS tag 只在 query 内兼容读取。
- [x] 5.7 检查 Path 双向依赖。

## 6. 验证
- [x] 6.1 运行 `openspec validate add-gameplay-contract-surface --strict --no-interactive`。
- [x] 6.2 通过 UnityMCP 运行相关 EditMode 测试，禁止 batchmode。
- [ ] 6.3 手动验证：通过 Runtime World Editor 施加一个 GE marker，确认玩法模块通过 contract query / adapter 生效。
- [ ] 6.4 手动验证：确认移除 GE 后派生 view 消失，compatibility ECS tag 不被新玩法入口直接依赖。
- [ ] 6.5 手动验证：全程没有直接写 `GridPosition`、`GraphEdge`、`BodyMember`、`BehaviorRequest` 或 Presentation authority。
