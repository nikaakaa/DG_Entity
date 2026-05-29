## Context

当前 Relation Body dirty 发现分成三类：

```text
BodySourceTag 覆盖不一致 -> ScopedBodySourceDirtySystem<TScope>
Graph 连通性与 BodyMember 不一致 -> ScopedBodyGraphDirtySystem<TScope, TEdgeTag>
Cleanup 销毁事件影响 source / edge / endpoint -> ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>
```

其中 `ScopedBodyGraphDirtySystem<TScope, TEdgeTag>` 是热点。它在 `ActiveGameplay | Cleanup` 授权时全量采样：

```text
BodySourceTag<TScope>
BodyTag<TScope> + BodyMember
GraphEdge + TEdgeTag
```

然后通过全局一致性审计决定是否写 `BodyDirtyTag<TScope>`。Profiler 中 `RigidBodyGraphDirtySystem` 已经在普通帧和模拟 tick 峰值里成为主线程热点。

另一个关键事实是：当前 `SimulationTickDriverSystem` 在没有外部 `TickDriverRequest` 时会创建默认 `Cleanup` 管线。因此 Cleanup 并不等于“只有发生销毁时才出现”。Cleanup 可以每 Unity update 出现，用于让轻量清理类系统有机会运行。Relation Body 不能把这个默认 Cleanup 管线当成每帧全量 Graph / Body 审计的授权。

现有分层必须保持：

```text
Graph = GraphEdge / edge tag 权威事实
Body = Body<TScope> / BodyMember / BodyDirtyTag<TScope> 权威事实
Graph 不直接写 BodyDirtyTag<TScope>
Body lifecycle 仍只在 scoped dirty 存在时 reconcile
```

## Goals / Non-Goals

- Goals:
  - 避免稳定 ActiveGameplay 和空 Cleanup 管线中 `RigidBodyGraphDirtySystem` 全量审计 Graph / Body。
  - 让 graph create / retag / destroy 对 Body scope 的影响在 Body 模块内显式标 dirty。
  - 让 Cleanup 只在真实 `EntityDestroyingEvent` 影响 source / edge / endpoint / body 时标记 Body dirty。
  - 保持 Body lifecycle 的全量 reconcile 语义不变，只改变何时触发 reconcile。
  - 让 `BodyMemberOwner<TScope>` 派生索引只在 Body lifecycle 实际 reconcile 后重建。
  - 用 EditMode 测试锁定 graph request dirty、destroy dirty、空 Cleanup、owner index gate。
- Non-Goals:
  - 不实现局部 Body rebuild。
  - 不维护跨 tick 的 graph connectivity cache 或 body component cache。
  - 不让 Graph 模块拥有 Body dirty 语义。
  - 不改变 `GraphIncidentEdge` rebuild 策略。
  - 不改变 GE adapter、Movement、Resolver 或 Presentation 的职责。
  - 不修改 TickPipeline 默认 Cleanup 管线策略。

## Decisions

### Decision: Body 模块消费 Graph 请求来标 scoped dirty

Body 模块可以在 `GraphLifecycleSystem` 之前读取当前 tick 的 `GraphCreateRequest` / `GraphRetagRequest` / `GraphDestroyRequest`，判断这些请求是否会影响某个 Body scope：

```text
GraphCreateRequest + HardEdgeTag -> BodyDirtyTag<RigidBodyScopeTag>
GraphCreateRequest + HealthEdgeTag -> BodyDirtyTag<HealthBodyScopeTag>
GraphRetagRequest 目标 edge 的 scope edge tag 集合发生变化 -> 对应旧 scope / 新 scope 标 dirty
GraphDestroyRequest 目标 edge 当前带 scope edge tag -> 对应 scope 标 dirty
```

该系统属于 `Domain/Relation/Body`，不是 Graph lifecycle 的一部分。Graph 仍然只负责处理 request 并写 `GraphEdge` / edge tag。

### Decision: Cleanup dirty 只由销毁事件驱动

Cleanup 管线可以每帧存在，但 Body graph dirty 不应在空 Cleanup 中全量审计。Cleanup 下需要 Body dirty 的合法来源是 `DeferredDestroySystem` 产生的 `EntityDestroyingEvent`：

```text
DestroyRequest
-> DeferredDestroySystem(Cleanup)
-> PendingDestroy + EntityDestroyingEvent
-> ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>
-> BodyDirtyTag<TScope>
```

`ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>` 已经有 `RequireForUpdate<EntityDestroyingEvent>`，因此它可以保留在 Cleanup 路径中。Graph / source 全量一致性扫描不能因为 Cleanup flag 存在就执行。

### Decision: dirty bridge 只做 coarse scoped dirty，不做局部 affected set

第一刀仍使用现有 `BodyDirtyTag<TScope>` 作为 coarse dirty。只要某个 scope 的 graph 输入发生可能影响 Body 连通性的变化，就标记该 scope dirty。后续 `ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 仍从当前可用 `BodySourceTag<TScope>` 与 `GraphEdge + TEdgeTag` 全量 reconcile，保证语义正确。

这样可以先消除“无变化也全量审计”的成本，同时避免引入局部 component rebuild 的一致性风险。

### Decision: 保留 source command 的 dirty 写入，收窄 source coverage 补偿

`ScopedBodySourceCommandSystem<TScope>` 成功添加或移除最终 `BodySourceTag<TScope>` 时，继续写 `BodyDirtyTag<TScope>`。这条路径已经是事件驱动。

`ScopedBodySourceDirtySystem<TScope>` 的长期角色应收窄为低层测试 / debug fixture 兼容的安全补偿。它不应在空 Cleanup 管线里全量扫描；正常 Relation Protocol / grant resolution 路径不应依赖它每 tick 全量扫描。

### Decision: Owner index 增加独立派生索引 dirty

`BodyMemberOwner<TScope>` 是 resolver 读取的派生索引，不是 Body 权威事实。当前 `ScopedBodyMemberOwnerIndexSystem<TScope>` 每个授权 tick 清空并重建，导致无 Body 变化时也产生结构性成本。

新增或等价引入 scoped owner index dirty：

```text
ScopedBodyLifecycleSystem<TScope, TEdgeTag> 实际 reconcile 后
-> BodyMemberOwnerIndexDirtyTag<TScope>
-> ScopedBodyMemberOwnerIndexSystem<TScope> 清空并重建 owner index
-> 清除 BodyMemberOwnerIndexDirtyTag<TScope>
```

如果 Body lifecycle 因没有 `BodyDirtyTag<TScope>` 而跳过，owner index 不重建。

### Decision: 不用 ChangeFilter 作为主要语义边界

Unity ECS change version 可以减少某些 query 工作，但它不能直接表达“GraphRetagRequest 删除了某个 edge tag 后哪个 Body scope 受影响”。本 change 优先用明确 request / event 驱动的 dirty 语义，避免把核心正确性建立在 chunk change version 推断上。

## Proposed Flow

ActiveGameplay:

```text
Gameplay / Relation Protocol 产生 GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest
-> BodyGraphRequestDirtySystem<TScope, TEdgeTag>
-> 若请求会影响 TScope 对应 edge tag，写 BodyDirtyTag<TScope>
-> GraphLifecycleSystem
-> ScopedBodyLifecycleSystem<TScope, TEdgeTag>
-> 若 dirty 存在则 reconcile Body<TScope>
-> 写 BodyMemberOwnerIndexDirtyTag<TScope>
-> ScopedBodyMemberOwnerIndexSystem<TScope>
-> 只在 owner index dirty 存在时清空并重建 BodyMemberOwner<TScope>
```

Cleanup:

```text
默认空 Cleanup 管线
-> 不运行 Graph / Body 全量审计
-> 不重建 BodyMemberOwner<TScope>
```

```text
DeferredDestroySystem
-> EntityDestroyingEvent
-> ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>
-> 影响 source / scope edge / endpoint / body 时写 BodyDirtyTag<TScope>
-> ScopedBodyLifecycleSystem<TScope, TEdgeTag>
-> ScopedBodyMemberOwnerIndexSystem<TScope>
```

## Risks / Trade-offs

- 风险：GraphCreateRequest 在非法 endpoint / self edge 情况下被 dirty bridge 提前标脏，导致一次无害 reconcile。
  - 缓解：允许 conservative dirty；正确性优先，成本仍只在请求存在时发生。
- 风险：GraphRetagRequest 判断旧 tag / 新 tag 差异不完整会漏标 scope dirty。
  - 缓解：测试覆盖新增 tag、移除 tag、scope tag 不变、missing / pending target。
- 风险：Owner index gate 后，如果 Body lifecycle 外部被绕过直接改 BodyMember，owner index 不更新。
  - 缓解：外部不应直接写 BodyMember；测试若直接设置内部事实，需要显式触发 owner index dirty 或调用 helper。
- 风险：SourceDirty 安全补偿如果仍在 ActiveGameplay 全量跑，模拟 tick 峰值可能仍有少量成本。
  - 缓解：本 change 先移除 profiler 中最重的 GraphDirty 全量审计，并明确 SourceDirty 不在空 Cleanup 中扫描；后续是否完全移除 source 补偿另看 profiler。

## Migration Plan

1. 先补 EditMode 测试，锁定 graph request dirty、destroy dirty、空 Cleanup 不审计、owner index gate。
2. 实现 Body graph request dirty bridge，保留 Graph module authority 边界。
3. 调整 `ScopedBodyGraphDirtySystem<TScope, TEdgeTag>` 的运行条件或职责，避免稳定 tick / 空 Cleanup 全量审计。
4. 收窄 `ScopedBodySourceDirtySystem<TScope>` 的 Cleanup 行为，保留必要安全补偿。
5. 增加 owner index dirty 组件与 gate。
6. 更新 Path 文档中 Body dirty flow、Tick cleanup 边界与 Graph boundary 描述。
7. 通过 UnityMCP 跑相关 EditMode 测试，并手动用 profiler 对比 `RigidBodyGraphDirtySystem` / `RigidBodyMemberOwnerIndexSystem` / `GameplayRelationUpdateSystemGroup`。

## Open Questions

- `ScopedBodySourceDirtySystem<TScope>` 是否在本 change 内完全改成仅测试 / debug 补偿入口，还是先只移除 Cleanup 扫描？建议第一版只移除 Cleanup 扫描，降低语义变化。
- owner index dirty 组件命名采用 `BodyMemberOwnerIndexDirtyTag<TScope>` 还是更短的 `BodyOwnerIndexDirtyTag<TScope>`？建议前者，语义更明确。
