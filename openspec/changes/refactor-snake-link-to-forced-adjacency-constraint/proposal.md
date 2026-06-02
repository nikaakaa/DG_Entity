# Change: 将 SnakeLink 收敛为强制相邻约束

## Why

当前 `SnakeTendon*` / `SnakeLink` 已经不再表达“蛇”这一具体玩法实体，而是在无向关系上维持触达 endpoint 的固定一格相邻关系。继续使用 Snake 命名会让后续玩法误以为这里存在蛇身、头尾、跟随或特殊蛇动作。

本 change 将现有蛇键链路收敛为通用的“强制相邻约束”：两个 endpoint 之间通过 Relation Graph 形成无向 constraint edge，Movement 只在本 tick 里根据已有 movement contribution 传播或校验相邻约束，最终提交仍由 Movement Reducer / Solve / Plan / Arbitration / Commit 完成。

用户进一步确认：环不是树传播五步推导出来的，而应先把环本体当作 cycle core 求解。root 在环上进入相邻旧格时走顺序位移；root 在环上朝非相邻旧格方向移动时不应 terminal，而应把 simple cycle 所在 connected component 当作整体按 root direction 平移。root 直接挂在 cycle core 外侧并能推动相邻 cycle Body 进入环内相邻旧格时，也应允许 cycle core 顺序位移，看起来就是环被外枝推动后旋转。

用户继续指出：联动推拉缺少“牵引环”。当 root 不直接挂在 cycle core 上，而是通过一条唯一外枝链条触达 simple cycle 时，该 cycle core 不应被当成 unsupported cycle 直接 terminal；它应作为本次 movement scope 的牵引环参与推拉传递。外枝链条先按现有 old-cell / carry 规则把运动传到 cycle entry，entry 能进入环内相邻旧格时触发 cyclic shift，不能进入相邻旧格但能稳定表达为同方向携带时按牵引路径末端 anchor motion direction 平移未分配的 cycle core 与挂在 cycle core 上的被动外枝。多入口、分叉牵引路径、多环、带弦环或需要全局搜索的图仍不在本 change 支持范围内。

## What Changes

- 将业务术语从 `SnakeLink` / `SnakeTendon` 改为 `ForcedAdjacencyConstraint`，中文称“强制相邻约束”。
- 将 `SnakeTendonEdgeTag` 迁移为 `ForcedAdjacencyConstraintEdgeTag` 或等价批准 edge tag。
- 将 `BehaviorSnakeTendonFollow*` 系统、组件、source kind、测试和 Path 文档迁移为 `BehaviorForcedAdjacencyConstraint*` 命名。
- 保持核心语义：无向 endpoint、归一到 Body、触达 edge 最终 Manhattan distance 必须为 1。
- 保留当前树形行为：直线旧格传递、侧向 / 歧义分支继承父方向、占位冲突回退和 post-solve distance = 1。
- 新增最小环行为：单一 simple cycle core 被 root direction 指向相邻旧格时，先为环本体生成 cyclic shift 占位，再从 cycle core 向非环外枝传播。
- 新增 simple cycle 平移行为：单一 simple cycle core 上的 root direction 不指向相邻旧格时，整个 connected component 按 root direction 生成同方向 movement contribution。
- 新增直接外枝驱动环行为：root 直接连接到 cycle core，且 root direction 能让相邻 cycle Body 进入环内相邻旧格时，root 使用原始 direction，cycle core 生成对应 cyclic shift。
- 新增牵引环行为：root 通过唯一非 cycle 外枝路径触达 simple cycle core 时，cycle core 作为牵引环加入同一 movement scope，按 entry 运动选择 cyclic shift 或同方向平移。
- 多入口、外枝路径分叉、带弦环、多环或复杂占位图搜索不在本 change 支持范围内，仍 deterministic invalid / terminal。
- Runtime World Editor 改为“强制相邻约束”调试工具；layout 新字段保存 `ForcedAdjacencyRelations`，读取旧 `SnakeTendonRelations` 仅作迁移兼容。
- 日志前缀从 `[DEBUG-snake-tendon]` 迁移为 `[DEBUG-forced-adjacency]`，并在过渡测试中确认不会删除诊断能力。
- 清理旧 leader / follower、snake tendon、snake link 术语；保留必要的旧 layout 字段读取兼容，不保留长期双求解路径。

## Impact

- Affected specs:
  - `behavior-movement-forced-adjacency-constraint`
  - `behavior-movement-reducer`
  - `relation-graph`
  - `relation-protocol`
  - `runtime-world-editor`
- Depends on active changes:
  - `add-snake-tendon-follow-link` 提供当前无向 Body graph 语义和测试基线；本 change 必须在它完成或与它协调合并后实施。
- Affected docs:
  - `docs/Path/Service/Behavior/behavior-movement-snake-tendon-follow-path.md`
  - `docs/Path/Service/Behavior/behavior-movement-reducer-path.md`
  - `docs/Path/Service/Behavior/move-push-business-path.md`
  - `docs/Path/Service/Behavior/behavior-structured-trace-path.md`
  - `docs/Path/Domain/Relation/relation-graph-path.md`
  - `docs/Path/Domain/Relation/relation-protocol-path.md`
  - `docs/Path/Presentation/runtime-world-editor-path.md`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Graph/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain/Relation/Protocol/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/SnakeTendonFollow/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Core/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*SnakeTendon*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs`
