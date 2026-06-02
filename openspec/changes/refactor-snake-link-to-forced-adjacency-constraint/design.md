# Design: 强制相邻约束命名与边界收敛

## Context

现有 `SnakeTendonFollow` 实现已经按无向 `SnakeLink` 解释，不再使用固定 leader / follower。用户进一步明确：这条链路不应继续表达蛇业务，而应被命名和建模为固定距离一格的通用约束，中文称“强制相邻约束”。

当前实现路径仍有大量 Snake 命名：

```text
SnakeTendonEdgeTag
BehaviorSnakeTendonFollowSystem
BehaviorSnakeTendonDistanceValidationSystem
BehaviorMovementContributionSourceKind.SnakeTendonFollow
RuntimeWorldEditorSlot.SnakeTendon
SnakeTendonRelations
[DEBUG-snake-tendon]
```

这些名字会误导后续模块把它理解为蛇身系统、蛇头蛇尾、特殊动作或独立玩法入口。因此本 change 是语义命名和边界收敛，并在同一条 Movement module 路径内补齐最小环语义；不新增并行 movement 求解路径。

用户进一步澄清：环仍可能连接外枝，不能简单地把孤立 ring 轮转完就结束。root 在环上进入相邻旧格时，正确顺序是先解 cycle core 的顺序位移并写入本次求解的 reserved final cells，再从 cycle core 往非 cycle 邻居继续现有强制相邻传播。外枝遇到 parent old cell 已被 cycle core reserved 时，应走现有 carry parent direction 回退，而不是抢占 core final cell。root 在环上没有进入相邻旧格时，这类 simple cycle 不应 terminal，而应把整个 connected component 按 root direction 平移。root 直接挂在 cycle core 外侧时，如果它推动相邻 cycle Body 进入环内相邻旧格，也应选择对应的 cycle core 顺序位移。

用户随后指出联动推拉的缺口是“没有牵引环”：日志中 root 通过外枝链条推动到 simple cycle，系统能看到同一个 14-body connected component，却因为 root 不是 cycle core 或直接外枝而走 `unsupported-cycle`。本 change 需要把“唯一外枝路径触达 simple cycle core”作为可批准的最小牵引环语义，而不是开启通用图搜索。牵引环只说明 cycle core 是本次传递的闭环锚点；它不新增长期 relation 类型、pull request、resolver scope 或表现层 proxy。

## Goals

- 将当前无向固定相邻距离语义命名为 `ForcedAdjacencyConstraint`。
- 保持 Relation Graph 是约束关系事实 authority。
- 保持 Movement 只生成 contribution / terminal / trace，不写最终位置或关系事实。
- 保持现有 Move / Push、RopeConstraint、Movement Reducer / Solve / Plan / Commit 边界。
- 清理旧 snake / tendon / leader / follower 术语。
- 为旧 layout 数据提供读取兼容，但新保存格式使用 ForcedAdjacency 命名。

## Non-Goals

- 不引入第二条和现有 SnakeTendon 并行的约束求解链。
- 不改成物理 joint / PBD / force / velocity 模型。
- 不支持复杂多环、带弦环、分叉外枝牵引路径、多入口牵引路径或 root 从非唯一外枝路径触达环后的全局占位搜索。
- 不把 cycle shift 做成新的 request type、resolver scope、private commit 或长期事实。
- 不新增 resolver scope、EventBus、private tick、private commit 或 Presentation proxy。
- 不在本 change 中改变强制相邻约束的距离值；v1 固定为 Manhattan distance = 1。
- 不删除诊断日志能力。

## Decisions

### Decision: 用 ForcedAdjacencyConstraint 表达通用语义

正式命名为 `ForcedAdjacencyConstraint`。中文说明使用“强制相邻约束”。它表达两个 endpoint 在触达 movement 后必须保持 Manhattan distance = 1，不表达蛇、绳、头、尾、leader、follower、actor 或固定传播方向。

### Decision: Graph edge tag 迁移为约束 edge tag

`SnakeTendonEdgeTag` 迁移为 `ForcedAdjacencyConstraintEdgeTag`。旧 tag 不作为长期正式入口保留。实施阶段可用临时兼容测试或迁移 helper 确认旧数据迁移，但最终 Movement 和 RWE 应只把新 tag 当正式约束事实。

### Decision: Movement module 原地重命名，不新增并行路径

现有 `Modules/Movement/SnakeTendonFollow` 迁移为 `Modules/Movement/ForcedAdjacencyConstraint`。系统顺序保持：

```text
BehaviorConsequenceReduceSystemGroup
-> BehaviorRopeConstraintSystem
-> BehaviorForcedAdjacencyConstraintSystem
-> BehaviorMovementContributionReducerSystem

BehaviorConsequencePlanBuildSystemGroup
-> BehaviorForcedAdjacencyDistanceValidationSystem
-> BehaviorMovementPlanBuildSystem
```

新系统复用现有 collect / decide / apply 形态。Decider 输入输出改名，但不新增 `EntityManager` 访问或 authority write。

### Decision: cycle root 先判断 cyclic shift，否则整体平移

当一个 connected component 是“单一 simple cycle core + 可选外枝”时，Movement module 先提取 cycle core 的有序 Body 列表。若 root Body 在 cycle core 上，且 root direction 指向 cycle core 上某个相邻 Body 的旧格，则选择该相邻方向生成 cyclic shift：

```text
root final cell = 相邻 cycle Body old cell
cycle 上每个 Body final cell = 同一方向下一个 cycle Body old cell
```

随后这些 cycle core final cell 先写入本次 decider 内部的 `reservedCells`。系统再从每个 cycle core Body 向非 cycle 邻居传播：能进入 parent old cell 且未被 reserved 的外枝继续 old-cell transfer；若 parent old cell 已被 cycle core 或已分配 Body reserved，则回退为 carry parent direction；carry 后仍冲突则 terminal / invalid。

若 root direction 不指向 cycle core 上相邻 Body 的旧格，则不做环内顺序位移，而是让整个 connected component 按 root direction 平移。系统为 component 中除 root 外的每个 Body 生成相同 direction 的 `BehaviorMovementContribution`，并把每个 Body 的 `old cell + root direction` 作为本次内部 reservation。这个平移只适用于已提取出的单一 simple cycle component；它不是全局占位搜索，也不为复杂图选择最优方案。

若 root Body 不在 cycle core 上，但它直接连接某个 cycle core Body，且 `root old cell + root direction = connected cycle Body old cell`，系统把该 cycle Body 作为 entry Body。entry Body 必须能沿 root direction 进入 cycle core 内另一个相邻 Body 的旧格；若能匹配，则 cycle core 按该相邻方向生成 cyclic shift，root 保留原始 direction，其它非 cycle 外枝仍按 old-cell / carry 传播。若 entry Body 无法进入 cycle core 相邻旧格，则不做旋转搜索，按 unsupported cycle terminal。

若 root Body 不在 cycle core 上，且到 cycle core 存在唯一非 cycle 外枝路径，系统先沿这条路径按现有 old-cell / carry 规则生成并保留牵引路径上的 reservations。路径末端的 cycle-adjacent Body 作为 anchor，连接到的 cycle Body 作为 entry。entry 的候选运动由 anchor motion direction、entry 的 old cell 和 cycle 邻接关系共同判定：如果 entry 能进入 cycle core 内相邻 Body 的旧格，则生成 cyclic shift；如果 entry 不能进入相邻旧格，但牵引路径和 cycle core 可按 anchor motion direction 同方向携带并保持最终一格相邻，则未分配的 cycle core 与挂在 cycle core 上的被动外枝按 anchor motion direction 平移。若存在多个外枝路径入口、牵引路径本身出现非 cycle 分叉、entry 需要搜索多个 cycle 方向、或任何 reservation 冲突无法由现有 carry 规则消解，则 deterministic terminal / invalid。挂在 cycle core 上但不在 root 到 entry 牵引路径上的被动外枝不是牵引路径分叉；它们只能由 cycle core 的 motion 或 fallback translation 带动，不能反过来决定 entry 方向。

这两个过程都只生成 `BehaviorMovementContribution(SourceKind = ForcedAdjacencyConstraint)`，不写 `GridPosition`、Graph、Body、Plan 或 Result。

### Decision: 不支持的 cycle 形态 deterministic invalid

本 change 只支持单一 simple cycle core。以下形态先保持 invalid / terminal：

```text
root 不在 cycle core，且不存在唯一非 cycle 外枝路径触达 cycle core
root 到 cycle core 的外枝路径存在分叉或多个入口
component 存在多个 cycle
cycle 带 chord / 非 simple cycle
需要全局搜索才能决定唯一占位方案
```

这些限制避免把牵引环支持扩大成通用图占位搜索器；后续如果要支持复杂图，需要单独 OpenSpec 定义优先级、搜索预算、Pushable defer 和多 root 合并规则。

### Decision: SourceKind 改名但语义不扩大

`BehaviorMovementContributionSourceKind.SnakeTendonFollow` 迁移为 `ForcedAdjacencyConstraint`。它只用于标识 reducer 前产生的约束 movement contribution，避免系统反复读取自己生成的 contribution。它不是 request type、不是新行为动作、不是长期事实。

### Decision: RWE 是调试入口，不是正式玩法入口

RWE 工具从 SnakeTendon slot 改为 ForcedAdjacency slot。创建 / 删除仍通过 `RelationCrud.CreateEdge(...).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()` 和 `RelationCrud.DestroyEdge(edge)`。RWE 不直接写 `GraphEdge`，也不把 layout 数据当 authority。

### Decision: Layout 新写新名，旧名只读兼容

新 layout 字段使用 `ForcedAdjacencyRelations`，保存 endpoint A/B offset。读取旧 `SnakeTendonRelations`、`LeaderOffset*`、`FollowerOffset*` 只作为迁移兼容。保存新 layout 时不再写旧 snake 字段，避免让旧术语继续扩散。

### Decision: 日志前缀迁移但诊断能力保留

日志前缀迁移为 `[DEBUG-forced-adjacency]`。测试应确认 root、component、edge、blocked、terminal / distance reason 仍可诊断。旧 `[DEBUG-snake-tendon]` 不作为新实现要求保留，但不能用改名作为删除日志的理由。

## Risks / Trade-offs

- 这是跨 Domain / Service / Presentation / Tests / Docs 的命名迁移，容易遗漏旧字符串；任务需要拆得很细。
- 旧 layout 字段兼容会让代码短期仍出现 `SnakeTendonRelations`，但必须限制在 migration read path。
- 如果 `add-snake-tendon-follow-link` 尚未归档，本 change 的 deltas 需要在实施前与它合并或按顺序归档，避免 archiver 覆盖 requirement。
- cycle core 提取如果过度泛化，容易绕开当前 Movement Reducer / Solve 的职责；实现时必须保持为 reducer 前的 contribution producer，不创建 plan 或 commit 旁路。

## Migration Plan

1. 先完成或确认 `add-snake-tendon-follow-link` 的无向语义实现。
2. 建立 `ForcedAdjacencyConstraintEdgeTag` 与对应 Relation Protocol helper / RWE helper。
3. 原地迁移 Movement module、component、system、source kind、tests。
4. 在现有 decider 内把 cycle terminal 改为 simple cycle core shift / simple cycle component translation / direct-branch cycle push / unique-branch traction ring，再复用外枝传播和 reserved cell 冲突处理。
5. 新 tests 覆盖旧语义等价性、simple cycle shift、simple cycle translation、direct branch cycle push、unique branch traction ring、cycle branch propagation、unsupported cycle invalid、authority 边界和旧 layout 读取兼容。
6. 更新 Path / OpenSpec 文档，将 SnakeTendon / SnakeLink 术语收敛到“强制相邻约束”，并记录 cycle core 先占位规则。
7. 通过 Unity MCP 运行相关 EditMode 测试；手动用 RWE 验证创建、移动、cycle、branch、blocker、layout。

## Open Questions

- 是否允许在一个短迁移版本中同时识别旧 `SnakeTendonEdgeTag` 和新 `ForcedAdjacencyConstraintEdgeTag`，还是实施时直接替换为新 tag 并只保留 layout 读取兼容？
- 日志前缀是否必须保留旧 `[DEBUG-snake-tendon]` 的别名一段时间，还是直接切到 `[DEBUG-forced-adjacency]`？
