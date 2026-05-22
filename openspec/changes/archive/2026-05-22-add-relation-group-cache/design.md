## Context

当前 Relation Graph 的权威事实是：

```text
RelationEdge(A, B)
edge entity 上的业务 relation tag / data component
```

本次收敛：

```text
RelationEdge：只表达这是一条连接事实以及 A/B 两端
业务 relation 组件：表达这条边是什么，例如 HardRelationTag、StructureRelationTag、DeleteBoundaryRelationTag
```

不再用共享 enum 或 bitmask 同时表达边类型、方向和业务组。不同业务如果需要方向或参数，应该在自己的 relation data component 里定义。

`RelationIncidentEdge` 是 endpoint 到 edge 的派生索引，不是 group 缓存。它继续保留，后续局部图查询仍可使用它。

RelationGroup 的目标不是表达新的权威关系，而是把刚体组这类 Relation Graph 语义的连通分量实体化，供后续具体系统消费。当前只批准 `HardRelationTag` 派生 rigid group cache。

## Goals / Non-Goals

- Goals:
  - 明确 edge 业务语义由 ECS tag / data component 表达。
  - 支持修改已有 edge 的业务 relation tag 集合。
  - 建立 `RelationGroup` entity + member buffer 缓存形态。
  - 建立 `RigidRelationGroupTag`，标识刚体组缓存 entity。
  - 建立 `RigidRelationGroupDirtyTag`，驱动刚体组缓存重建。
  - 保持 Group 是派生缓存，不成为权威事实。
  - 保持 Tree 不参与 RelationGroup 规则。
- Non-Goals:
  - 不实现 circuit / rope 专属 group 类型。
  - 不实现 move / push solver。
  - 不生成 push plan / motion plan。
  - 不提交 `GridPosition`。
  - 不做 push chain、反弹、rope、collision。
  - 不为单个没有 group edge 的 entity 生成单成员 group。

## Decisions

- Decision: relation edge 不再使用共享 kind enum / flags bitmask。
  - Reason: `Hard`、`Rope`、`Circuit`、`DeleteBoundary` 等不是同一条枚举轴；它们是可以叠加的业务语义，有些未来还会带业务数据。直接挂 ECS 组件更符合当前 ECS 模型。
- Decision: `RelationCreateRequest` 和 `RelationRetagRequest` 用请求 entity 上的 relation 组件声明目标语义。
  - Reason: 这样不需要为每一种关系新增字段或 enum 值；业务组件可以自然扩展。
- Decision: 当前 rigid group 从 `HardRelationTag` 派生。
  - Reason: 当前需求只需要刚体组；circuit / rope 等具体 group 必须后续单独审批。
- Decision: RelationGroup 是派生缓存 entity。
  - Reason: Group 不是玩家或系统维护的权威连接事实，只是当前图语义的连通分量结果，可以清空并重建。
- Decision: 不生成单成员 RelationGroup。
  - Reason: Group 表示由边语义产生的连通分量。后续消费方应先解析统一 target set：有 group 时使用 group members，没有 group 时使用单实体 `[entity]`。

## Proposed Data Shape

```text
RelationCreateRequest
-> A
-> B
-> request entity 上挂 HardRelationTag / DeleteBoundaryRelationTag / ...

RelationRetagRequest
-> Edge
-> request entity 上挂 retag 后要保留的 relation tags

RelationGroup
RigidRelationGroupTag
RelationGroupMember buffer

RigidRelationGroupDirtyTag
```

## Generic Rebuild Contract

rigid group builder 的行为：

```text
RigidRelationGroupDirtyTag 存在
-> tick pipeline 允许 ActiveGameplay 或 Cleanup
-> 删除旧 RigidRelationGroupTag cache
-> 扫描当前有效 RelationEdge + HardRelationTag
-> 跳过 PendingDestroy edge、缺失 endpoint、PendingDestroy endpoint
-> 计算连通分量
-> 为成员数大于 1 的分量创建 RelationGroup + RigidRelationGroupTag + RelationGroupMember buffer
-> 清理 RigidRelationGroupDirtyTag
```

## Retag Flow

```text
RelationRetagRequest
-> edge 存在且带 RelationEdge 时生效
-> edge 的 relation tag 集合被调整为 request entity 上声明的 tag 集合
-> 如果 HardRelationTag 有增减，标 RigidRelationGroupDirtyTag
-> 消费 request
```

`RelationCreateRequest` 创建带 `HardRelationTag` 的 edge 时会标 dirty。`RelationDestroyRequest` 只排入 Deferred Destroy；当 DeferredDestroySystem 在 Cleanup 阶段发出 relation edge 或相关 endpoint 的 `EntityDestroyingEvent` 后，`RelationGroupDirtyFromDestroySystem` 标 rigid dirty，使 TickEnd 的 group builder 基于真实可用图事实重建。

## Risks / Trade-offs

- tag component 模型需要 lifecycle 明确复制 / retag 已知 relation 组件；新增 relation 组件时必须把它加入复制规则或提供更通用的注册方式。
- rigid group dirty 第一版是整类重建；edge 很多时有成本，后续等有性能数据再做 endpoint / edge 局部 dirty。
- 不生成单成员 group 会让消费方需要“group 或单实体”统一解析步骤；这是具体 solver 的职责，本次只在设计里约束。

## Manual Verification

实现后手动验证建议：

```text
1. 创建一条 relation edge，请求 entity 带 HardRelationTag
2. TickEnd 运行 group builder 后，确认 RelationGroup + RigidRelationGroupTag + RelationGroupMember 自动生成
3. 通过 RelationRetagRequest 给已有 edge 增加 / 移除 HardRelationTag
4. 确认 edge endpoints 不变，edge 上的 relation tag 更新
5. 确认 rigid group dirty 被标记
6. 确认 Tree 父子关系本身不会生成 RelationGroup
7. 确认 DeleteBoundaryRelationTag 等非 group tag 不会生成 RelationGroup
```
