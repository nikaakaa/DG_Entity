# Change: 扩展 Ropeable 全链路一期

## Why

不可形变绳子已经有 Movement RopeConstraint 基线，但用户需要的是 `Ropeable` 全链路：GE 授权能力、Relation Graph 绳边事实、Movement 原子求解、Presentation 可视化、Runtime World Editor 调试入口和边界测试。
需要在同一个已批准体系内把这些连接点收束清楚，避免 GE、RWE、Presentation 或 RopeConstraint 各自新增分裂路径。

## What Changes

- 扩展 `behavior-movement-rope-constraint`：从固定 `ropeLength = 1` 收束为可配置整数格 `RestLengthCells / MaxLengthCells / SolverBudget`，默认定义仍可表达长度 1 的相邻绳。
- 明确绳子连接事实属于 Relation Graph：`GraphEdge + RopeEdgeTag` 是权威连接事实，边可携带静态 `RopeDefinitionId` 引用；RopeConstraint 只读，不创建 / 删除 / retag 绳边。
- 明确 `Ropeable` 的正式能力来源是 GE granted tag：RopeConstraint 只读 `OwnedGameplayTag(Ropeable)` 或等价 GE 派生视图；GE 不执行 rope 求解、不写 movement contribution。
- 明确 RopeConstraint 是 Movement module：在 Movement Reducer 前产生 correction contribution；最终仍进入 Movement Reducer、Movement Solve、Plan Arbitration、Commit 和 Result Lifecycle。
- 明确 rope correction 必须按一个相关移动集合原子处理：链式拉动、墙阻挡、多绳冲突和 cycle / budget 超限都必须确定性成功或 unresolved / blocked，不能部分提交。
- 新增 Runtime World Editor 调试入口要求：Apply / Remove Ropeable GE、两个选中对象之间创建 / 删除 rope edge、显示 rope line / length / blocked / unresolved、一键创建 rope 测试场景。
- 新增 Presentation 可视化要求：正式可视化通过只读 bridge 把 GraphEdge + RopeEdgeTag + GridPosition + RopeDefinition 投影成 Presentation view；Presentation materialization 不直接读 Relation Graph、不写权威事实。
- 新增 Relation Graph / Relation Protocol 要求：RWE 和其他外部入口只能通过 Relation Protocol 创建 / 删除 rope edge；Graph lifecycle 才能写 `GraphEdge` / `RopeEdgeTag` / approved rope edge metadata。

## Impact

- Affected specs:
  - `behavior-movement-rope-constraint`
  - `relation-graph`
  - `relation-protocol`
  - `runtime-world-editor`
  - `presentation-layer`
- Depends on active / prior specs:
  - `add-gameplay-effect-config-trigger-adapter` 中的 `Ropeable As GE Granted Tag`
  - `gameplay-effect` 的 `OwnedGameplayTag` 只读视图和 GE authority boundary
- Affected docs after approval:
  - `docs/Path/Service/Behavior/behavior-movement-rope-constraint-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Relation/relation-protocol-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
  - `docs/Path/Presentation/presentation-layer-path.md`
  - `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`

## Approval Notes

本 change 当前只更新 OpenSpec，不写 Unity C# 实现。实现前仍需要用户明确批准本 proposal；批准后按 `tasks.md` 的细粒度任务逐项完成，并通过 Unity MCP 运行相关 EditMode 测试。
