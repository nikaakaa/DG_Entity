# Change: 新增蛇腱单向跟随链接

## Why

现有 `RopeEdgeTag` 表达的是无向距离约束，适合“不可拉长的绳子”，但不能表达贪吃蛇式的“后一格进入前一格上一 tick 所在位置”。玩家后续可能从蛇身上获得这种结构材料，因此需要先用一个很窄的编辑器调试入口验证“自下而上组成蛇身”的核心语义，而不是把蛇写成特殊生物逻辑。

## What Changes

- 新增 `behavior-movement-snake-tendon-follow` 能力：读取单向 `SnakeTendonEdgeTag`，让 follower 在同一行为 tick 内跟随 leader 的上一格。
- 新增 `SnakeTendonEdgeTag` 作为 Relation Graph 边事实；`GraphEdge.EndpointA` 是 leader，`EndpointB` 是 follower。
- 新增 Relation Protocol 用法：外部入口只能通过 `RelationCrud.CreateEdge(leader, follower).WithEdgeTag<SnakeTendonEdgeTag>()` / destroy request 创建和删除蛇腱边。
- Runtime World Editor 新增开发期调试入口：启用蛇腱链接工具后，第一次点击 leader，第二次点击 follower 创建链接；如果点击的 leader 已经有 outgoing 蛇腱，则再次点击该 leader 删除链接。
- v1 不使用 4 向 port，不要求相邻 port 匹配，不决定最终玩家 UI / 道具 / tile 形态。
- v1 只支持每个 leader 一个 outgoing follower；链式蛇身通过多个单向边 A->B、B->C、C->D 组成。
- 蛇腱跟随只产生 movement contribution 或 terminal trace，不直接写 `GridPosition`、`GraphEdge`、`BehaviorConsequencePlan`、`BehaviorResult` 或 Presentation state。

## Impact

- Affected specs:
  - `behavior-movement-snake-tendon-follow`
  - `relation-graph`
  - `relation-protocol`
  - `runtime-world-editor`
- Depends on active / prior specs:
  - `add-movement-rope-constraint-contract` 中已批准的 Relation Graph / Relation Protocol / RWE rope debug 入口和 Movement contribution 边界。
  - `behavior-movement-reducer` 的 current tick contribution reducer。
- Affected docs after approval:
  - `docs/Path/Service/Behavior/behavior-movement-snake-tendon-follow-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Relation/relation-protocol-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`

## Approval Notes

本 change 当前只定义 OpenSpec，不写 Unity C# 实现。实现前需要用户明确批准本 proposal；批准后按 `tasks.md` 顺序完成，并通过 Unity MCP 运行相关 EditMode 测试。
