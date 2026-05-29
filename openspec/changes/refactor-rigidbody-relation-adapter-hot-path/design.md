## Context

当前 rigid body relation adapter 是已批准的 Service/Gameplay adapter：它读取 `OwnedGameplayTag`、`GridPosition`、`GridPresenceTag`、现有 `GraphEdge + HardEdgeTag` 和 pending `GraphCreateRequest + HardEdgeTag`，再通过 Relation Protocol 提交：

```text
BodySource.Rigid -> BodySourceGrantRequest<RigidBodyScopeTag>
Port.* -> GraphCreateRequest + HardEdgeTag
```

现有实现的问题在于热路径判断以多次全量查询和嵌套扫描表达：

```text
SubmitBodySourceGrants 扫 OwnedGameplayTag
SubmitPortEdges 再扫 OwnedGameplayTag + GridPosition + GridPresenceTag
每个 source 的 grant 状态再扫 BodySourceGrant / BodySourceGrantRequest
每个 candidate 的四方向查找都扫描全部 candidates
每个 edge 去重再扫 GraphEdge / GraphCreateRequest
```

这会让 tile 数量、已存在 edge 数量、pending request 数量互相放大。80 个 tile 时 adapter 已成为主要耗时。

## Goals

- 将 adapter 的本帧判断改为一次采样、多处复用的临时索引。
- 将 grid port 邻接匹配从 `O(N*N)` 降为接近 `O(N)`。
- 将 hard edge / pending edge request 去重从每次命中扫描全体 edge/request 改为本帧 pair set 查询。
- 保持当前 Relation Protocol、Graph lifecycle、Body lifecycle 和 TickPipeline 语义不变。
- 用 EditMode 测试覆盖多 tile / 同帧重复 / 已存在 edge / pending edge request / authority boundary。

## Non-Goals

- 不做 Body lifecycle 局部 dirty。
- 不做 GraphIncidentIndex 增量维护。
- 不把 adapter 的临时索引变成跨 tick 持久 cache。
- 不改变 `GameplayTagViewQuery` 的公共语义。
- 不把 HealthBody relation adapter 一并纳入本 change。

## Decisions

### Decision: 使用本帧临时索引，不引入持久 cache

adapter 可以在 `OnUpdate` 内采样当前 ECS 事实和 pending request，构建只活在本次 update 内的临时 Native 容器：

```text
candidate entity -> tag bits / grid cell
grid cell -> candidate list or candidate range
source -> adapter-owned grant exists
source -> adapter-owned pending grant request exists
source -> adapter-owned pending release request exists
unordered endpoint pair -> existing or pending hard edge exists
```

这些容器只服务本帧判断，update 结束后释放。它们不是 authority source，也不是长期缓存。

### Decision: port 邻接以 grid cell 查找为主

每个 candidate 仍按四个方向判断互补 port：

```text
Right 查 cell + (1, 0) 的 Left
Left 查 cell + (-1, 0) 的 Right
Up 查 cell + (0, 1) 的 Down
Down 查 cell + (0, -1) 的 Up
```

查找目标来自本帧 cell 索引，不再扫描全部 candidate。若同一 cell 存在多个 candidate，必须使用稳定 entity ordering 保持 deterministic pair 选择和去重。

### Decision: unordered pair set 负责同帧去重

已有 `GraphEdge + HardEdgeTag` 与 pending `GraphCreateRequest + HardEdgeTag` 都采样为 unordered endpoint pair。adapter 新建 `GraphCreateRequest + HardEdgeTag` 后，立即把该 pair 加入本帧 pair set。

这样同一对 endpoint 即使从两个方向或多个 candidate 分支命中，也只会提交一次 request。

### Decision: 保持 Relation Protocol authority 边界

本 change 只改变 adapter 内部判断形状。adapter 仍只能写：

```text
BodySourceGrantRequest<RigidBodyScopeTag>
BodySourceReleaseRequest<RigidBodyScopeTag>
GraphCreateRequest + HardEdgeTag
```

adapter 仍不能写：

```text
BodySourceTag<RigidBodyScopeTag>
BodyDirtyTag<RigidBodyScopeTag>
BodyMember
BodyMemberOwner<RigidBodyScopeTag>
GraphEdge
GridPosition
BehaviorRequest
Presentation state
```

### Decision: 本轮不处理 Body 局部 dirty

`RigidBodyGraphDirtySystem` 与 Body lifecycle 后续也有优化空间，但局部 dirty / affected component 会改变 Body lifecycle 输入协议，需要单独 OpenSpec。当前 change 只修 adapter 中不必要的重复扫描。

## Risks / Trade-offs

- 风险：临时索引实现错误导致漏建或重复建 hard edge。缓解：增加多 tile、同帧双向、已存在 edge、pending request 的 EditMode 测试。
- 风险：同一 grid cell 多 candidate 的匹配顺序不稳定。缓解：明确使用 entity id 稳定排序或 canonical pair 规则，并用测试覆盖。
- 风险：为了性能引入持久缓存倾向。缓解：spec 和 Path 明确本 change 只允许 update 内临时索引。
- 风险：优化 adapter 后剩余耗时转移到 Body dirty / lifecycle。缓解：本 change 完成后再基于 profiler 数据决定是否另开 change。

## Migration Plan

1. 先在 `GameplayRigidBodyRelationAdapterTests` 中补充多 candidate / 同帧去重 / authority boundary 回归测试。
2. 重构 adapter 内部 collect / decide / submit 结构，保持 public behavior 不变。
3. 更新 rigid adapter Path 文档，记录本帧临时索引边界和非目标。
4. 运行相关 EditMode 测试和 OpenSpec 校验。

## Open Questions

- 当前场景是否允许同一 grid cell 存在多个带 port 的 candidate。如果允许，adapter 需要保留稳定选择规则；如果不允许，测试仍应覆盖重复 cell 时不会重复提交 edge。
