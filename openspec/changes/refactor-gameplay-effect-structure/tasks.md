## 1. 准备与现状确认
- [x] 1.1 阅读 `openspec/AGENTS.md`、`openspec/project.md` 和项目 `AGENTS.md`。
- [x] 1.2 运行 `openspec list`，确认活跃 change 与 GE 相关重叠范围。
- [x] 1.3 运行 `openspec list --specs`，确认相关 capability。
- [x] 1.4 阅读 `openspec/specs/gameplay-effect/spec.md`。
- [x] 1.5 阅读 `openspec/specs/gameplay-pipeline-contract/spec.md`。
- [x] 1.6 阅读 `openspec/specs/runtime-folder-layout/spec.md`。
- [x] 1.7 阅读已完成但未归档的 `add-gameplay-effect-config-trigger-adapter`，确认本 change 只做结构收口。
- [x] 1.8 列出现有 `Service/Gameplay` 目录、文件和公开类型。

## 2. 结构设计确认
- [x] 2.1 确认 GE core lifecycle、runtime data、spec/provider、generated config、trigger adapter、test/migration registry 的目标目录。
- [x] 2.2 确认 `GameplayRelationUpdateSystemGroup` 的长期文件位置，不继续藏在 GE core lifecycle 文件中。
- [x] 2.3 确认 Relation marker id、GE spec migration registration、RWE menu catalog、diagnostics 的拆分策略。
- [x] 2.4 确认 production provider 与 test/migration registry 的命名策略。
- [x] 2.5 确认不会新增 EventBus、hidden queue、runtime handler registry、second TickPipeline 或新 authority source。

## 3. Spec Delta
- [x] 3.1 修改 `gameplay-effect` spec，新增 GE structural seams、configuration source、trigger aggregation、adapter split requirement。
- [x] 3.2 修改 `gameplay-pipeline-contract` spec，明确 GE structural refactor 不改变 State Update / Adapter / Bridge / Relation Update 阶段。
- [x] 3.3 修改 `runtime-folder-layout` spec，明确 GE folder layout 的长期编排规则。
- [x] 3.4 确认每个 requirement 至少包含一个 `#### Scenario:`。
- [x] 3.5 运行 `openspec validate refactor-gameplay-effect-structure --strict --no-interactive`。

## 4. 文件夹编排实现
- [x] 4.1 创建 GE runtime data / trigger / provider / migration registry / core systems 目标目录。
- [x] 4.2 移动或拆分 `GameplayEffectComponents.cs`，把 core runtime data 与 trigger binding/emission data 分开。
- [x] 4.3 移动或拆分 `GameplayEffectSpecProvider.cs`，把 provider model、generated provider adapter、test/migration registry 分开。
- [x] 4.4 移动 `GameplayEffectTriggerAdapterSystem.cs` 到 trigger adapter 目录，保持 update order 不变。
- [x] 4.5 调整 `GameplayEffectSystemGroups.cs`，让 GE group 与 Gameplay Relation group 的文件位置表达各自阶段。
- [x] 4.6 拆分 `RigidBodyRelationTags.cs` 中 marker ids、effect spec ids / migration registration、menu catalog、diagnostics。
- [x] 4.7 拆分或标注 `HealthBodyRelationTags.cs` 中 marker ids 与 effect spec migration registration。
- [x] 4.8 保持 Unity `.meta` 迁移稳定，避免丢失 asset identity。

## 5. 数据配置驱动收口
- [x] 5.1 确认 generated provider 仍优先于 test/migration registry。
- [x] 5.2 若范围可控，把 Relation port / BodySource GE spec 数据迁移到 GE Excel / Luban 表源。
- [x] 5.3 若不迁移，明确把对应 C# registration 移入 migration compatibility 目录，并在 Path 中标注后续迁移项。
- [x] 5.4 确认 runtime systems 不读取 Excel、Luban JSON、string id 或 editor object。
- [x] 5.5 确认 RWE / debug 菜单只通过 approved command helper 创建 `GameplayEffectApplyRequest`。

## 6. 聚合点与职责验证
- [x] 6.1 确认 GE core lifecycle 只写 `ActiveGameplayEffect`、active contribution buffers、derived views、dirty tag 和 active effect destroy request。
- [x] 6.2 确认 Trigger Adapter 是唯一 GE-to-Behavior start 聚合点。
- [x] 6.3 确认 Trigger Adapter 只创建 `BehaviorStartRequest`，不创建 `BehaviorRequest`。
- [x] 6.4 确认 Relation adapters 只提交 Relation Protocol / BodySource grant / release input，不直接写 Relation / Body authority。
- [x] 6.5 确认 Contract Surface 只创建 GE apply/remove request 或只读 GE derived views。
- [x] 6.6 确认 Movement / Rope 仍通过 semantic query 读取 GE view，不比较 concrete GE spec id。

## 7. EditMode 自动测试
- [x] 7.1 更新或新增 `GameplayEffectStructureTests`，验证 GE 文件夹中不再混放 trigger adapter、migration registry、concrete relation marker。
- [x] 7.2 更新 `GameplayEffectTests`，验证 generated provider 优先级与 registry 迁移语义。
- [x] 7.3 更新 `GameplayPipelineContractTests`，验证 Trigger Adapter / Relation Adapter 聚合点不写 authority facts。
- [x] 7.4 更新 `GameplayContractSurfaceTests`，验证公开入口不越权。
- [x] 7.5 更新 `GameplayRigidBodyRelationAdapterTests` / `GameplayBodyRelationAdapterTests`，验证 relation adapter 拆分后行为不变。
- [x] 7.6 通过 UnityMCP 运行相关 EditMode 测试；禁止 batchmode。
- [x] 7.7 如果 UnityMCP 未连接，停止并让用户运行测试，不使用 batchmode 替代。

## 8. 文档更新
- [x] 8.1 更新 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`，写清新目录、配置源、聚合点和迁移入口。
- [x] 8.2 更新 `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`，写清 GE structure 对阶段映射无行为改变。
- [x] 8.3 更新 `docs/Path/Service/Gameplay/gameplay-contract-surface-path.md`，写清 Contract Surface 与 provider / trigger / adapter 的依赖。
- [x] 8.4 更新 `docs/Path/Service/Gameplay/Tag/gameplay-tag-path.md`，写清 shared tag view 与 concrete marker catalog 的边界。
- [x] 8.5 更新 rigid / health relation adapter Path，写清拆分后的 marker catalog 和 migration registration。
- [x] 8.6 递归检查直接上下游 Path 的双向依赖。
- [x] 8.7 如新增长期模块目录，补充对应 Goal 或说明它只是现有模块内部结构。

## 9. 手动端到端验证
- [ ] 9.1 在 Runtime World Editor 给 target 施加 generated GE，例如 Ropeable，Full Tick 后确认 `OwnedGameplayTag` 出现。
- [ ] 9.2 给两个相邻 entity 施加 `BodySource/Rigid` 与互补 `Port.*` GE，Full Tick 后确认 adapter 通过 Relation Protocol 形成 hard edge / rigid body。
- [ ] 9.3 触发 configured GE trigger，确认只出现标准 `BehaviorStartRequest`，后续仍由 Behavior VM 执行。
- [ ] 9.4 移除 GE 后 Full Tick，确认 derived view 消失，adapter 只释放自己 grant key。
- [ ] 9.5 全程确认没有 GE core 直接写 `GridPosition`、`GraphEdge`、`BodyMember`、`BehaviorRequest` 或 Presentation state。

## 10. 最终校验
- [x] 10.1 运行 `openspec validate refactor-gameplay-effect-structure --strict --no-interactive`。
- [x] 10.2 运行相关 Python generator 测试（如本 change 触碰 GE 生成链路）。
- [x] 10.3 通过 UnityMCP 运行相关 EditMode 测试。
- [x] 10.4 检查 `git diff`，确认没有未审批的新运行路径或 authority source。
- [ ] 10.5 确认所有任务真实完成后，再把 checklist 改成 `- [x]`。
