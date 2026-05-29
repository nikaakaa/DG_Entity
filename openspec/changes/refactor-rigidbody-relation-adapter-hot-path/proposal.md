# Change: Refactor RigidBody Relation Adapter Hot Path

## Why

当前 80 个 tile 的调试场景中，`GameplayRigidBodyRelationAdapterSystem` 单帧耗时已经达到约 55ms。代码分析显示主要原因不是 Relation 语义本身，而是 adapter 在同一个 ActiveGameplay tick 内对 `OwnedGameplayTag`、grant/request、hard edge/request 和 grid candidate 做重复全量查询与 `N*N` 邻接扫描。

需要先做一轮窄范围热路径优化：仍然只读当前 GE tag view、Grid facts、Graph facts 和 pending request，仍然只通过 Relation Protocol 提交 source grant/release 与 hard edge request，但把本帧判断改成本帧临时索引和相邻 cell 查找，避免 tile 数量增长时出现不必要的平方级放大。

## What Changes

- 优化 `GameplayRigidBodyRelationAdapterSystem` 的本帧数据采样：同一个 update 内只采样一次候选实体、adapter-owned grants、pending grant/release requests、hard edges 和 pending hard edge requests。
- 将 port 邻接匹配从“每个方向扫描全部 candidate”改为“按当前 cell 查相邻 cell candidate”，保留四方向互补 port 语义。
- 将 hard edge / pending request 去重改为本帧 unordered pair 临时索引，创建新 request 后同步更新本帧去重索引，避免同帧重复提交。
- 保留 adapter 的 authority 边界：不直接写 `GraphEdge`、`BodySourceTag<TScope>`、`BodyDirtyTag<TScope>`、`BodyMember`、`GridPosition` 或 `BehaviorRequest`。
- 不引入持久 port cache、局部 dirty、Graph 增量维护、Body 局部 rebuild、独立 relation layer 或新的 pipeline stage。

## Impact

- Affected specs:
  - `relation-protocol`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Gameplay/Relation/RigidBody/Systems/GameplayRigidBodyRelationAdapterSystem.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayRigidBodyRelationAdapterTests.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/GameplayBodyRelationAdapterTests.cs`
  - `docs/Path/Service/Gameplay/Relation/rigid-body-relation-adapter-path.md`

## Out Of Scope

- 不修改 `RigidBodyGraphDirtySystem`、`ScopedBodyLifecycleSystem` 或 `GraphIncidentIndexBuildSystem` 的算法。
- 不引入局部 Body dirty / affected component 协议。
- 不引入持久缓存或新的 authority source。
- 不迁移到 `ISystem`，不新增 job scheduler，不要求本轮并行化。
- 不改 GE lifecycle、Relation Protocol public command 语义、Graph lifecycle 或 Body lifecycle 落地语义。
