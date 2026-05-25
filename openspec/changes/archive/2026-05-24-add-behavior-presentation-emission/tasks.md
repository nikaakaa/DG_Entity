## 0. 前置确认

- [x] 0.1 确认本 change 已被用户批准后再开始实现。
- [x] 0.2 确认第一刀只做 node view emission，不做 relation / body debug / cue bridge。
- [x] 0.3 确认 node view 来源为 `GridPosition + GridPresenceTag + StableEntityId`。
- [x] 0.4 确认 `BehaviorPresentationNodeView` 写在 source entity 上。
- [x] 0.5 确认 view 移除后不在本 change 内清理已 materialized presentation entity。
- [x] 0.6 检查 `refactor-runtime-folder-by-layer` 是否已经落地，决定新系统实际文件路径。

## 1. 系统顺序

- [x] 1.1 确认 `GridSpatialIndexBuildSystem` 当前挂在 `TickEndSystemGroup`。
- [x] 1.2 确认 `PresentationMaterializationSystem` 当前挂在 `TickEndSystemGroup`。
- [x] 1.3 设计 `BehaviorPresentationNodeEmissionSystem` 的 `UpdateAfter(GridSpatialIndexBuildSystem)`。
- [x] 1.4 设计 `BehaviorPresentationNodeEmissionSystem` 的 `UpdateBefore(PresentationMaterializationSystem)`。
- [x] 1.5 设计 `PresentationMaterializationSystem` 的显式 `UpdateAfter(BehaviorPresentationNodeEmissionSystem)`。

## 2. Node view emission 实现

- [x] 2.1 新增 `BehaviorPresentationNodeEmissionSystem`。
- [x] 2.2 系统 `RequireForUpdate<TickPipelineEvent>()`。
- [x] 2.3 系统只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay`、`Commit` 或 `Cleanup` 时处理。
- [x] 2.4 查询带 `GridPosition + GridPresenceTag + StableEntityId` 的实体。
- [x] 2.5 通过 `EntityLifecycle.CanUse` 跳过 PendingDestroy / 不可用实体。
- [x] 2.6 为可用实体添加缺失的 `BehaviorPresentationNodeView`。
- [x] 2.7 更新已有 `BehaviorPresentationNodeView` 的 `Source`、`GridPosition`、`StableId` 和 `Tick`。
- [x] 2.8 第一刀把 `Body` 和 `TreeRoot` 写为 `Entity.Null`。
- [x] 2.9 对带 `BehaviorPresentationNodeView` 但不再满足条件的实体移除该 view。
- [x] 2.10 确认系统不创建 presentation entity。
- [x] 2.11 确认系统不写 `GridPosition`、Tree、Graph、Body、Destroy 或 GameplayTag 权威事实。

## 3. Presentation 排序补齐

- [x] 3.1 给 `PresentationMaterializationSystem` 增加对 node emission 的显式顺序约束。
- [x] 3.2 确认 `PresentationMaterializationSystem` 仍只消费 view / cue 和 prefab catalog。
- [x] 3.3 确认没有新增 GameObject proxy、EventBus 或独立渲染路径。

## 4. EditMode 测试

- [x] 4.1 新增 `BehaviorPresentationEmissionTests.cs`。
- [x] 4.2 测试 `BehaviorPresentationNodeEmission_CreatesNodeViewFromGridPresenceEntity`。
- [x] 4.3 测试 `BehaviorPresentationNodeEmission_UpdatesNodeViewWhenGridPositionChanges`。
- [x] 4.4 测试 `BehaviorPresentationNodeEmission_SkipsEntityWithoutGridPresenceTag`。
- [x] 4.5 测试 `BehaviorPresentationNodeEmission_SkipsEntityWithoutStableEntityId`。
- [x] 4.6 测试 `BehaviorPresentationNodeEmission_SkipsPendingDestroyEntity`。
- [x] 4.7 测试 `BehaviorPresentationNodeEmission_RemovesViewWhenEntityNoLongerEligible`。
- [x] 4.8 测试 `BehaviorPresentationNodeEmission_WaitsWithoutAuthorizedTickFlag`。
- [x] 4.9 测试 `BehaviorPresentationNodeEmission_DoesNotWriteDomainFacts`。
- [x] 4.10 测试 `PresentationMaterialization_ConsumesEmittedNodeView`。

## 5. 文档

- [x] 5.1 更新 `docs/Path/Presentation/presentation-layer-path.md`，记录 node emission 已接入但 Presentation 边界不变。
- [x] 5.2 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`，记录 Behavior / Service 侧只发 view，不让 Presentation 读内部状态。
- [x] 5.3 更新 `docs/Path/Infrastructure/Tick/simulation-tick-path.md`，记录 emission 在 TickEnd 的顺序。
- [x] 5.4 递归检查被修改 Path 的 `依赖了谁` / `被谁依赖` 双向链路。

## 6. 验证

- [x] 6.1 运行新增 Behavior presentation emission EditMode 测试。
- [x] 6.2 运行 Presentation 相关 EditMode 测试。
- [x] 6.3 运行 GridSpatialIndex 相关 EditMode 测试。
- [x] 6.4 运行 Path dependency checker。
- [x] 6.5 运行 `openspec validate add-behavior-presentation-emission --strict --no-interactive`。
- [x] 6.6 如果本地无法运行 Unity 测试，记录原因和用户手动运行步骤。

## 7. 手动端到端验证

- [x] 7.1 在测试 world 或 Sandbox SubScene 中创建一个 entity。
- [x] 7.2 给该 entity 添加 `GridPosition + GridPresenceTag + StableEntityId`。
- [x] 7.3 放入 `PresentationPrefabCatalogAuthoring` 并绑定 node ECS prefab。
- [x] 7.4 推进包含 `ActiveGameplay` 或 `Commit` 的 tick。
- [x] 7.5 确认 source entity 自动获得 `BehaviorPresentationNodeView`。
- [x] 7.6 确认 `PresentationMaterializationSystem` 基于该 view 创建 node presentation entity。
- [x] 7.7 修改 source entity 的 `GridPosition` 并推进授权 tick。
- [x] 7.8 确认 `BehaviorPresentationNodeView.GridPosition` 和 presentation transform 更新。
- [x] 7.9 移除 `GridPresenceTag` 或让 entity 进入 PendingDestroy。
- [x] 7.10 确认 source entity 不再发出长期 node view，且没有写任何 Domain 权威事实。
