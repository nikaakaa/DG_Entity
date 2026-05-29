## Context

`BehaviorPresentationNodeEmissionSystem` 当前会把所有满足 `GridPosition + GridPresenceTag + StableEntityId` 且可用的 entity 转换为 `BehaviorPresentationNodeView`。这意味着屏幕外但仍在逻辑平面中的 tile 也会进入表现输入集合。

`PresentationMaterializationSystem` 当前对每个 node / relation / body debug view 调用 `FindPresentation`，而 `FindPresentation` 会重新创建 `PresentationSource + stateType` query 并扫描所有候选 presentation。`DestroyStaleNodePresentations` 还会对每个 presentation 再扫描全部 node view。随着 view 和 presentation 数量增长，这会形成接近二次方的主线程成本。

## Goals / Non-Goals

- Goals:
  - 把 materialization 的 source 匹配从重复全量扫描改为本帧临时索引。
  - 保持当前 presentation view 输入语义不变。
  - 保持 prefab 实例化、presentation state 写入、body animation ownership 避免 transform fight、stale cleanup 和 destroyed cue cleanup 的现有行为。
  - 用 EditMode 测试覆盖大批量 view、重复 source、stale cleanup、destroyed cue 和边界不写权威事实。
- Non-Goals:
  - 不新增相机可见性、interest set、chunk streaming 或屏幕外 tile 剔除规则。
  - 不新增长期缓存 singleton、全局 presentation registry 或新的渲染路径。
  - 不修改 `BehaviorPresentationNodeEmissionSystem` 的 eligible 条件。
  - 不改变 prefab / material 资源策略。

## Decisions

- Decision: 使用 `Allocator.Temp` 或 `Allocator.TempJob` 的本帧局部 `NativeParallelHashMap<Entity, Entity>` / `NativeParallelHashSet<Entity>` 建索引。
- Reason: 这是最小可控的热路径重构；索引生命周期只存在于一次 `OnUpdate`，不会成为权威事实或长期缓存。
- Alternatives considered:
  - 长期维护 `PresentationSourceIndex` singleton：查找更快，但会引入新的缓存一致性和生命周期所有权，当前没有必要。
  - 在 emission 层做屏幕可见性过滤：能减少 view 数量，但改变“哪些 source 应该有 presentation view”的语义，需要独立 OpenSpec。
  - 直接把 presentation entity 挂回 source：可能更快，但会新增跨层引用关系和组件契约，不适合作为第一步。

## Proposed Flow

```text
PresentationMaterializationSystem.OnUpdate
-> 构建 node presentation index: source -> presentation
-> 构建 node view source set
-> materialize node views: index.TryGetValue(source)
-> cleanup stale node presentations: source set 判断是否还有可用 view
-> 构建 relation presentation index
-> materialize relation views
-> 构建 body debug presentation index
-> materialize body debug views
-> destroyed cue 清理按 source 删除现有 presentation
```

创建新的 presentation entity 后，应立即写入 `PresentationSource` 并把新 entity 写入本帧索引，避免同一帧重复 source view 产生重复 presentation。

## Boundaries

- Presentation 仍然只读 `BehaviorPresentation*View`、`Presentation*Cue` 和 `PresentationPrefabCatalog`。
- Presentation 可以写 `PresentationSource`、`PresentationNodeState`、`PresentationRelationState`、`PresentationBodyDebugState<TScope>` 和 presentation-only transform / ownership 状态。
- Presentation 不写 `GridPosition`、`TreeChild`、`GraphEdge`、`BodyMember`、`BodySourceTag<TScope>`、`BehaviorRequest`、`BehaviorResult`、`DestroyRequest`、`PendingDestroy` 或 gameplay authority facts。
- 本帧索引不是长期领域事实，不被其他系统读取。

## Risks / Trade-offs

- 风险：重复 source view 的处理顺序如果变化，可能影响最终 state。
  - 缓解：保持现有 entity array 遍历顺序；测试同一 source 多个 view 时仍只存在一个 presentation，最终 state 来自遍历到的最后一次 view。
- 风险：stale cleanup 用 source set 代替嵌套扫描时漏掉不可用 view。
  - 缓解：构建 source set 时只加入 `EntityLifecycle.CanUse` 且 `view.Source` 可用的 view。
- 风险：destroyed cue 删除多个类型 presentation 时漏删某类。
  - 缓解：destroyed cue 仍以 `PresentationSource` 为统一删除依据，只优化扫描次数，不改变语义。

## Open Questions

- 后续是否需要定义正式的 Presentation visibility / interest set，让屏幕外逻辑 tile 不进入 materialization？本 change 暂不回答。
- Debug 场景是否需要一个可开关的“全量表现 vs 可见表现”模式？这需要单独审批，因为它会改变调试和表现语义。
