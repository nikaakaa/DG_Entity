# Change: 新增无向 SnakeLink 蛇键移动约束

## Why

旧的蛇腱方案把连接理解为 `leader -> follower`，会让中段 push、外部 push、RigidBody endpoint、Pushable endpoint 和多连接场景产生分离或方向歧义。用户现在确认蛇键应当是组件式能力：普通 tile 通过 GE / tag 获得蛇键能力，两个蛇键之间形成无向 `SnakeLink`，行为作用单元仍然是现有 `Body`。

本 change 需要把原来的单向 follow 语义改成无向 Body graph 上的几何蛇行传播：Move / Push 已经产生 movement contribution 后，SnakeLink 只读取这个 movement 行为，从 root Body 沿 SnakeLink 扩展；能明确填入上游旧格的相邻 Body 按旧格传递移动，侧向分支或歧义分支按父节点方向携带移动。多连接先支持，环在 v1 先失败，不做自然轮转。

## What Changes

- 将蛇键业务语义从 `leader -> follower` 改为无向 `SnakeLink(A, B)`。
- Relation Graph 继续作为 SnakeLink 连接事实 authority；短期可继续使用 `SnakeTendonEdgeTag` 作为落地 tag，但 movement 求解不得再按 leader / follower 解读。
- Movement module 从 current tick movement contribution 出发，按 endpoint 所属 `Body` 构建无向 SnakeLink body graph，并在该 graph 上传播每个 Body 的本 tick movement direction。
- v1 做 O(V + E) 的树形几何传播：root 使用原始方向；一条可明确进入父节点旧格的相邻边使用旧格传递方向；其他侧向 / 分叉相邻 Body 继承父节点方向以保持连接。
- 支持多连接 / 分叉；同 Body 内 SnakeLink 在 movement scope 中忽略。
- 环不做自然轮转、不做占位传播；当前触达环时按 invalid / terminal 失败，避免伪装成刚体平移。
- scope 外 Pushable blocker 继续走现有 `BlockedByPushable -> PushRequestCreated` 路径；墙或不可推动 blocker 使相关 movement failed / blocked，禁止部分提交。
- SnakeLink 触达边最终必须保持 Manhattan distance = 1；已分离 edge 被触达时不能通过整体平移隐藏错误，应输出日志并 terminal / unresolved。
- SnakeLink component 内同 tick 的 proposed final cell 必须唯一；旧格候选若撞已预定目标格，先回退侧向携带，仍冲突则 terminal / invalid。
- Plan Arbitration 增加同一 plan 内 conflict key 自冲突兜底，防止任何模块提交同 plan 多个 effect 占用同一目标格。
- Runtime World Editor 改为无向 SnakeLink 创建、检查、overlay 和 layout persistence；取消 one outgoing / leader 删除语义，保存已落地 SnakeLink relation，加载时仍走 Relation Protocol。
- 保留 `[DEBUG-snake-tendon]` 详细日志，覆盖 root、body edge、component、pushable defer、distance validation 和 conflict。

## Impact

- Affected specs:
  - `behavior-movement-snake-tendon-follow`
  - `relation-graph`
  - `relation-protocol`
  - `runtime-world-editor`
- Depends on active / prior specs:
  - `add-movement-rope-constraint-contract` 中已批准的 Relation Graph / Relation Protocol / RWE rope debug 入口和 Movement contribution 边界。
  - `behavior-movement-reducer` 的 current tick contribution reducer、solve、plan、arbitration、commit。
  - `relation-body` 的 `RigidBodyScopeTag` / `BodyMember` / body owner 事实。
- Affected docs:
  - `openspec/changes/add-snake-tendon-follow-link/snake-link-business-redesign.md`
  - `docs/Path/Service/Behavior/behavior-movement-snake-tendon-follow-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Relation/relation-protocol-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/SnakeTendonFollow/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorSnakeTendonFollowTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs`

## Approval Notes

用户已确认按 `snake-link-business-redesign.md` 继续：先做到无向、多连接、暂缓环旋转。实现必须配套 EditMode 测试；测试只通过 Unity MCP 运行，不使用 batchmode。日志在用户明确要求删除前必须保留。
