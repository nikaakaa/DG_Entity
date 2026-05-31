## Context

当前 Body 热路径已经分成两层：

```text
dirty 发现
-> BodyDirtyTag<TScope>
-> Body lifecycle reconcile
-> BodyMemberOwner index rebuild
```

`refactor-relation-body-dirty-hot-path` 负责减少“无输入变化也标 dirty / 重建 owner index”的成本；它明确不做局部 Body rebuild。当前剩余问题是：只要某个 scope 被标 dirty，`ScopedBodyLifecycleSystem<TScope, TEdgeTag>` 仍会全量采样：

```text
所有 BodySourceTag<TScope>
所有 BodyTag<TScope> + BodyMember
所有 GraphEdge + TEdgeTag
```

然后用 union-find 重新 materialize 整个 scope。这个算法语义正确，但在大 Body、频繁 source/edge 变化或 80+ tile 场景里会把一次 tick 的工作集中到主线程。

## Goals / Non-Goals

- Goals:
  - 让 source command、graph request、destroy event 能记录 scoped affected set。
  - 当 affected set 存在时，Body lifecycle 只重算受影响旧 Body 和相关 source 邻域。
  - 支持新增 source、撤销 source、新增 edge、删除 edge、retag edge、source / edge / endpoint destroy。
  - 删除 edge / source 时能正确处理 split。
  - merge 时能正确处理多个旧 Body 合并。
  - 保留没有 affected set 时的全量 fallback，避免漏标导致 stale。
  - 保持 owner index 仍由 owner index dirty gate 触发。
- Non-Goals:
  - 不实现复杂动态图连通性算法。
  - 不建立跨 tick 的 Graph adjacency cache。
  - 不新增 Body 写入旁路。
  - 不改变 Body scope 语义或 edge tag 到 scope 的映射。
  - 不优化 BehaviorConsequenceResolveSystemGroup。

## Decisions

### Decision: 第一版使用 affected old body 局部重算

删除 edge 或 source 可能导致 split，因此不能只从两个 endpoint 做增量删除。第一版选择稳定的局部重算策略：

```text
affected input
-> 找 old Body
-> 收集 old Body members
-> 加入新增或变化 source / endpoints
-> 在 candidate set 内按当前有效 scope edge 做 BFS / union-find
-> 得到新的 connected components
-> patch / create / retire Body
```

这比全 scope rebuild 小得多，同时不需要复杂动态图结构。

### Decision: affected set 是 Body lifecycle 输入，不是新 authority

新增 affected set 只表示“哪些 Body 或 source 需要被重新检查”。它不是 Body membership、Graph connectivity 或 source 资格的权威来源。最终 Body membership 仍只从当前可用：

```text
BodySourceTag<TScope>
GraphEdge + TEdgeTag
EntityLifecycle.CanUse
```

计算得出。

### Decision: affected set 用 scoped buffer / component 表达

实现可以采用一个或多个 scoped marker / buffer，例如：

```text
BodyAffectedSource<TScope>
BodyAffectedEdge<TScope>
BodyAffectedBody<TScope>
BodyAffectedEndpoint<TScope>
```

具体形状实现阶段按当前 ECS 泛型注册和测试便利性确定，但必须满足：

```text
同一 scope 独立
可由 source / graph / destroy dirty 系统写入
可由 lifecycle 消费后清理
不跨 scope 误触发
```

### Decision: fallback 全量 reconcile 保留

如果存在 `BodyDirtyTag<TScope>` 但没有 affected set，Body lifecycle 继续走当前全量 reconcile。这样可以保护：

```text
测试直接写 BodyDirtyTag
debug fixture 直接修复内部 Body facts
未来旧入口暂未接入 affected set
```

长期可以在所有正式入口覆盖后，再单独考虑移除 fallback 或只保留开发模式 fallback。

### Decision: patch 优先复用旧 Body identity

局部 reconcile 应尽量保留 Body entity identity：

```text
同一旧 Body split -> 最大 component 复用旧 Body，其余 component 创建新 Body
多个旧 Body merge -> 复用拥有最多成员或最低 Entity.Index 的旧 Body，其他旧 Body retire
单个 Body 成员变化但仍一个 component -> patch 原 BodyMember buffer
没有剩余可用成员 -> retire old Body
新增孤立 source -> 创建新 Body
```

这个规则能减少 resolver / presentation / debug 引用抖动，也让事件语义更容易测试。

### Decision: 局部算法用临时 lookup，不建长期 cache

一次 reconcile 内可以构建临时 lookup：

```text
candidate source set
candidate body set
source -> old body
source -> component index
candidate graph adjacency
```

这些 lookup 生命周期只限本次 system update，不成为长期 authority cache。

## Proposed Flow

Source command:

```text
BodySourceDeclareRequest<TScope> / BodySourceRevokeRequest<TScope>
-> ScopedBodySourceCommandSystem<TScope>
-> 写 / 移除 BodySourceTag<TScope>
-> 写 BodyDirtyTag<TScope>
-> 记录 affected source
-> 如果 source 已有 BodyMemberOwner<TScope>，记录 affected old body
```

Graph request dirty:

```text
GraphCreateRequest / GraphRetagRequest / GraphDestroyRequest
-> ScopedBodyGraphDirtySystem<TScope, TEdgeTag>
-> 写 BodyDirtyTag<TScope>
-> 记录 affected edge endpoints
-> 通过 BodyMemberOwner<TScope> 记录 endpoints 所在 old body
```

Destroy dirty:

```text
EntityDestroyingEvent
-> ScopedBodyDirtyFromDestroySystem<TScope, TEdgeTag>
-> source / edge / endpoint / body 受影响时写 BodyDirtyTag<TScope>
-> 记录 affected source / edge / endpoint / old body
```

Lifecycle:

```text
BodyDirtyTag<TScope>
-> 如果没有 affected set：全量 fallback reconcile
-> 如果有 affected set：
   -> 收集 affected old bodies 的可用旧 members
   -> 加入 affected sources / endpoints 中仍有 source 资格的 entity
   -> 扫描当前可用 GraphEdge + TEdgeTag，只保留两端都在 candidate set 的 edge
   -> 在 candidate set 中计算 connected components
   -> patch / create / retire Body
   -> 写 BodyMemberOwnerIndexDirtyTag<TScope>
   -> 清理 BodyDirtyTag<TScope> 与 affected set
```

## Risks / Trade-offs

- 风险：affected set 漏写会导致局部 reconcile 漏掉某个旧 Body。
  - 缓解：保留全量 fallback；测试覆盖每个正式 dirty 来源；实现阶段可在开发校验中对比局部结果和全量结果。
- 风险：只收集 endpoints 会漏掉删除 edge 后的 split。
  - 缓解：删除 / retag / endpoint destroy 时必须把 endpoints 所在旧 Body 加入 candidate，并重算整个旧 Body。
- 风险：merge 跨多个旧 Body 时事件和 identity 选择不稳定。
  - 缓解：明确复用规则，并用 EditMode 测试锁定。
- 风险：source coverage 补偿如果仍然标 coarse dirty 但没有 affected set，会退回全量。
  - 缓解：第一版允许 fallback；后续再把补偿改成只对 uncovered / invalid source 写 affected source。
- 风险：candidate set 很大时局部重算仍接近全量。
  - 缓解：这是正确性成本；比复杂动态图方案更可控，后续再根据 profiler 决定是否做 add-only merge 快路径。

## Migration Plan

1. 新增 affected set 组件 / buffer 和 closed generic 注册。
2. 先写 EditMode 测试锁定新增 source、source revoke、edge create、edge destroy、retag、endpoint destroy 的 affected set。
3. 在 source / graph / destroy dirty 系统中写 affected set。
4. 在 lifecycle 中加入 affected-set 分支，保留原全量 fallback。
5. 补充 split / merge / identity reuse / owner index 测试。
6. 更新 Path 文档和 profiler 手动验证步骤。
7. 通过 UnityMCP 跑 Body、Resolver、MovePush 相关 EditMode 测试。

## Open Questions

- affected set 实现形状采用多个 singleton dynamic buffer，还是挂在 dirty entity 上的 buffer？建议实现阶段优先选择最少结构变化、最易测试的 singleton buffer。
- 局部 reconcile 是否在开发模式增加“局部结果 vs 全量结果”断言开关？建议不放入第一版 runtime，避免 profiler 干扰；可以用 EditMode helper 验证。
