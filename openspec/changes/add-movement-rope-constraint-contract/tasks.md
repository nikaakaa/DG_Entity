## 1. OpenSpec 收束

- [x] 1.1 阅读 `openspec/AGENTS.md`、`openspec/project.md` 和现有 active changes。
- [x] 1.2 识别现有 `add-movement-rope-constraint-contract` 作为 rope 主 change，不另开分裂 change。
- [x] 1.3 阅读 GE、Relation Graph、Relation Protocol、Movement Reducer、Presentation、Runtime World Editor 相关 specs。
- [x] 1.4 更新 `proposal.md`，把 scope 扩展为 Ropeable 全链路一期。
- [x] 1.5 更新 `design.md`，记录 GE / Relation / Movement / Presentation / RWE 边界。
- [x] 1.6 更新 `behavior-movement-rope-constraint` delta。
- [x] 1.7 新增 `relation-graph`、`relation-protocol`、`runtime-world-editor`、`presentation-layer` delta。
- [x] 1.8 运行 `openspec validate add-movement-rope-constraint-contract --strict --no-interactive`。
- [x] 1.9 获得用户明确批准后才进入实现阶段。

## 2. RopeDefinition 静态配置

- [x] 2.1 定义 `RopeDefinitionId` 类型或复用现有静态 id 风格。
- [x] 2.2 定义默认 RopeDefinition，默认 `RestLengthCells = 1`、`MaxLengthCells = 1`、`SolverBudget` 为小整数。
- [x] 2.3 定义 `RestLengthCells` / `MaxLengthCells` 校验：整数格，`0 <= RestLengthCells <= MaxLengthCells`。
- [x] 2.4 定义 `VisualStyleId` 映射到 Presentation rope line style。
- [x] 2.5 定义 `RequiredEndpointTag = Ropeable`，通过 GE tag id 表达。
- [x] 2.6 定义 `Breakable` 一期只占位，不触发 destroy 或 Graph lifecycle。
- [x] 2.7 如果接入 Luban 表源，只写静态定义，不写 endpoint / direction / current distance / blocker / winner / correction。
- [x] 2.8 添加静态配置校验测试：非法长度组合失败或被拒绝。
- [x] 2.9 添加测试：缺省 definition ref 使用默认 RopeDefinition。

## 3. Relation Graph 绳边事实

- [x] 3.1 新增或确认 `RopeEdgeTag` 仍是 rope connection 权威语义 tag。
- [x] 3.2 新增 approved `RopeEdgeDefinitionRef` 或等价 edge metadata，只保存静态 definition id。
- [x] 3.3 扩展 Graph create / retag lifecycle，使 approved rope edge metadata 从 request 落到 edge。
- [x] 3.4 确认 Graph lifecycle 不写 rope solve status、current distance、blocked、unresolved、winner 或 correction。
- [x] 3.5 添加 EditMode 测试：Graph create request with `RopeEdgeTag` 创建绳边。
- [x] 3.6 添加 EditMode 测试：Graph create request with RopeDefinition ref 落地为 edge metadata。
- [x] 3.7 添加 EditMode 测试：Graph destroy request 删除 rope edge 仍走 lifecycle。
- [x] 3.8 添加边界测试：无效 endpoint 不创建 `GraphEdge`。

## 4. Relation Protocol 绳边入口

- [x] 4.1 扩展 `RelationCrud.CreateEdge(A, B).WithEdgeTag<RopeEdgeTag>()` 的 rope 用法文档和测试。
- [x] 4.2 添加 `WithRopeDefinition(definitionId)` 或等价 approved metadata command。
- [x] 4.3 确认 Relation Protocol 只创建 `GraphCreateRequest` / `GraphDestroyRequest` / `GraphRetagRequest`，不直接写 `GraphEdge`。
- [x] 4.4 添加 EditMode 测试：外部入口创建 rope edge request。
- [x] 4.5 添加 EditMode 测试：外部入口删除 rope edge request。
- [x] 4.6 添加 EditMode 测试：Protocol 不检查 Ropeable，不把 GE 能力塞进 Relation authority。

## 5. GE Ropeable 接入

- [x] 5.1 确认 `add-gameplay-effect-config-trigger-adapter` 已提供 `Ropeable` GE granted tag；如果尚未归档，作为本 change 前置依赖处理。
- [x] 5.2 确认 Ropeable GE spec 可通过静态配置 provider 解析。
- [x] 5.3 扩展 `RopeCapabilityQuery`：优先读取 `OwnedGameplayTag(Ropeable)`。
- [x] 5.4 保留 `RopeableTag` 仅作迁移 / 测试兼容，正式 fixture 和 RWE 优先走 GE。
- [x] 5.5 添加 EditMode 测试：Apply Ropeable GE 后 `GameplayTagViewQuery` 可读。
- [x] 5.6 添加 EditMode 测试：Remove Ropeable GE 后 tag view 消失或 count 归零。
- [x] 5.7 添加 EditMode 测试：RopeConstraint 不读取 concrete GE spec id，只读 tag view。
- [x] 5.8 添加边界测试：GE apply / lifecycle / trigger 不写 `GraphEdge`、`RopeEdgeTag` 或 movement contribution。

## 6. RopeConstraint 可配置长度求解

- [x] 6.1 把 fixed `ropeLength = 1` 改为读取 RopeDefinition 的 `MaxLengthCells`。
- [x] 6.2 保持 cardinal correction，不新增 diagonal / continuous physics。
- [x] 6.3 区分 slack、taut、violated、blocked、unresolved outcome。
- [x] 6.4 让 `RestLengthCells` 一期只参与状态 / 可视化语义，不产生弹性拉回。
- [x] 6.5 使用 `SolverBudget` 控制 chain / branch / cycle propagation。
- [x] 6.6 让 correction contribution 携带 root request / causality / stable source association。
- [x] 6.7 同 endpoint 同方向 correction 合并。
- [x] 6.8 同 endpoint 反向 / 垂直 / 不兼容 correction unresolved。
- [x] 6.9 非 Ropeable endpoint 在 violation 时 blocked / unresolved，不绕过能力边界。
- [x] 6.10 任一 endpoint unavailable / cannot translate 时 blocked / unresolved。
- [x] 6.11 添加 EditMode 测试：长度 1 的 A 拉 B 成功。
- [x] 6.12 添加 EditMode 测试：长度 2 的 A 移动 1 格仍 slack / taut，不拉 B。
- [x] 6.13 添加 EditMode 测试：长度 2 超过 `MaxLengthCells` 后产生 correction。
- [x] 6.14 添加 EditMode 测试：A 拉 B 拉 C，三者进入同一相关移动集合。
- [x] 6.15 添加 EditMode 测试：多 rope 同向合并。
- [x] 6.16 添加 EditMode 测试：多 rope 反向 / 垂直冲突 unresolved。
- [x] 6.17 添加 EditMode 测试：cycle 不死循环，超预算 unresolved。
- [x] 6.18 添加边界测试：RopeConstraint 不写 `GridPosition`、`GraphEdge`、`RopeEdgeTag`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation state。

## 7. 墙阻挡与原子提交

- [x] 7.1 确认 rope correction 与 root movement 进入同一 Movement Reducer / Solve / Plan / Arbitration / Commit 流程。
- [x] 7.2 定义下游 Movement Solve 发现 required correction 被墙阻挡时，相关 root request blocked / failed。
- [x] 7.3 防止 A 已提交、B/C 因 correction blocked 而留在原地的部分提交。
- [x] 7.4 添加 EditMode 测试：A 拉 B，B 目标格被 Wall 阻挡，A/B 都不移动。
- [x] 7.5 添加 EditMode 测试：A 拉 B 拉 C，C 被 Wall 阻挡，A/B/C 都不移动。
- [x] 7.6 添加 EditMode 测试：Plan Arbitration 发现最终写格冲突时，rope 相关移动集合失败且不部分提交。
- [x] 7.7 添加 Trace / terminal 测试：blocked / unresolved reason 可被 RWE inspection 读到。

## 8. Presentation rope 可视化

- [x] 8.1 新增 rope presentation bridge，读取 `GraphEdge + RopeEdgeTag + endpoint GridPosition + RopeDefinition`。
- [x] 8.2 bridge 写 `BehaviorPresentationRelationView` 或 approved rope relation view。
- [x] 8.3 Presentation materialization 复用现有 relation presentation prefab / state，或新增 rope line style 但不新增 GameObject proxy。
- [x] 8.4 可视化显示 endpoint line、`RestLengthCells` / `MaxLengthCells` 状态和 `VisualStyleId`。
- [x] 8.5 可选显示 blocked / unresolved debug 状态，但状态来源必须是 Trace / approved debug view，不是 Presentation 自己推导。
- [x] 8.6 添加 EditMode 测试：rope bridge 从 rope edge 生成 presentation relation view。
- [x] 8.7 添加 EditMode 测试：缺少 endpoint GridPosition 时不生成 view。
- [x] 8.8 添加 EditMode 测试：Presentation materialization 不直接读取 `GraphEdge`。
- [x] 8.9 添加边界测试：Presentation 不写 `GridPosition`、`GraphEdge`、`RopeEdgeTag`、GE facts 或 Behavior facts。

## 9. Runtime World Editor 调试入口

- [x] 9.1 添加 Apply Ropeable GE 按钮 / 菜单项，复用 GE apply request。
- [x] 9.2 添加 Remove Ropeable GE 按钮 / 菜单项，复用 GE remove request 或 approved remove path。
- [x] 9.3 添加两个 selected entities 之间 Create Rope Edge 操作。
- [x] 9.4 Create Rope Edge 通过 Relation Protocol 创建 `GraphCreateRequest + RopeEdgeTag + RopeDefinitionRef`。
- [x] 9.5 RWE 创建 rope edge 前检查两端是否 Ropeable；缺少时拒绝或提示先 Apply Ropeable GE。
- [x] 9.6 添加 Delete Rope Edge 操作，通过 Relation Protocol 创建 `GraphDestroyRequest`。
- [x] 9.7 RWE inspection 显示 rope edge count、endpoint、definition、当前曼哈顿距离、MaxLength、blocked / unresolved 摘要。
- [x] 9.8 RWE overlay 显示 rope line；overlay 只读 snapshot。
- [x] 9.9 添加一键 rope 测试场景：A-B-C、Ropeable GE、A-B / B-C rope edge、Wall 边界用例。
- [x] 9.10 添加 EditMode 测试：Apply Ropeable GE 创建 GE apply request 且不写 tag。
- [x] 9.11 添加 EditMode 测试：Remove Ropeable GE 创建 remove request 且不直接删 ActiveGameplayEffect。
- [x] 9.12 添加 EditMode 测试：Create Rope Edge 创建 GraphCreateRequest，不直接写 GraphEdge。
- [x] 9.13 添加 EditMode 测试：Delete Rope Edge 创建 GraphDestroyRequest，不直接 destroy edge。
- [x] 9.14 添加 EditMode 测试：RWE layout 保存 / 加载记录 ActiveSpecIds 和 rope relation debug 数据时不伪造 GE / Graph authority。

## 10. 文档更新

- [x] 10.1 更新 `behavior-movement-rope-constraint-path.md`。
- [x] 10.2 更新 `behavior-movement-reducer-path.md`，记录 rope correction 仍走 reducer。
- [x] 10.3 更新 `relation-graph-path.md`，记录 `RopeEdgeTag` 和 definition ref。
- [x] 10.4 更新 `relation-protocol-path.md`，记录 rope edge create / delete entry。
- [x] 10.5 更新 `gameplay-effect-path.md`，记录 Ropeable GE granted tag 是正式来源。
- [x] 10.6 更新 `runtime-world-editor-path.md`，记录 rope debug controls。
- [x] 10.7 更新 `presentation-layer-path.md`，记录 rope relation view bridge。
- [x] 10.8 递归检查 Path 文档 `依赖了谁` / `被谁依赖` 双向链。

## 11. Unity MCP 自动测试

- [x] 11.1 通过 Unity MCP 运行 `GameplayEffectTests` 相关 Ropeable 测试。
- [x] 11.2 通过 Unity MCP 运行 `RelationProtocolSystemTests` 相关 rope edge 测试。
- [x] 11.3 通过 Unity MCP 运行 `BehaviorRopeConstraintTests`。
- [x] 11.4 通过 Unity MCP 运行 `PresentationSystemTests` / `BehaviorPresentationEmissionTests` 相关 rope view 测试。
- [x] 11.5 通过 Unity MCP 运行 `RuntimeWorldEditorTests` 相关 rope debug entry 测试。
- [x] 11.6 如果 Unity MCP 未连接，停止并让用户运行；禁止 batchmode。

## 12. 手动端到端验证

- [ ] 12.1 打开 MovePushDebug 或等价 debug scene。
- [ ] 12.2 用 RWE 一键创建 rope 测试场景。
- [ ] 12.3 确认 A/B/C 都通过 GE 获得 Ropeable tag view。
- [ ] 12.4 确认 A-B、B-C 通过 Relation Protocol 生成 `GraphEdge + RopeEdgeTag`。
- [ ] 12.5 推进 ActiveGameplay / Full Tick，确认 rope line 可见。
- [ ] 12.6 控制 A 移动，确认 B/C 按绳长被拉动。
- [ ] 12.7 在 B 或 C 前放 Wall，确认相关移动整体 blocked，不出现 A 单独移动。
- [ ] 12.8 移除 B 的 Ropeable GE，确认相关 rope movement blocked / unresolved。
- [ ] 12.9 创建 cycle，确认不会卡死，超预算后 unresolved。
- [ ] 12.10 删除 rope edge，确认可视化消失且后续移动不再被该边约束。
- [ ] 12.11 全程确认 GE 不写 Graph，RWE 不直接写 GraphEdge，Presentation 不写 Domain / Service facts。

## 13. Final Validation

- [x] 13.1 运行 `openspec validate add-movement-rope-constraint-contract --strict --no-interactive`。
- [ ] 13.2 确认所有实现、测试、文档和手动验证任务真实完成后，才把对应 checklist 改为 `- [x]`。
