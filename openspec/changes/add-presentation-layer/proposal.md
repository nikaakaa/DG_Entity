# Change: 搭建 ECS 表现层

## Why

Relation 和 Behavior 仍在搭建中，但后续需要尽早用可视化结果验证实体、关系、Body 调试视图和行为结果。表现层必须能并行实现，并且不能依赖 Relation 当前内部组件形态，也不能自己变成第二套 Tree / Graph / Body resolver。

因此第一版表现层只定义稳定的 presentation view / cue 输入契约，并实现 ECS-to-ECS materialization。测试或后续 Service / Behavior 都可以创建同一组 view / cue；Presentation 只消费这些输入和烘焙出来的 prefab catalog，不反向读取或写入 Domain 权威事实。

## What Changes

- 新增 `presentation-layer` 能力，定义 presentation input contract 和 ECS materialization 边界。
- 新增 `BehaviorPresentationNodeView`、`BehaviorPresentationRelationView`、`BehaviorPresentationBodyView<TScope>` 作为表现输入契约；第一版允许 EditMode 测试手动创建这些输入。
- 新增表现源、表现节点、表现关系和表现 cue 的最小组件契约。
- 新增烘焙目录 / prefab catalog 契约：Authoring prefab 在 Baker 阶段转成 ECS 表现 prefab，运行时只实例化 ECS 表现实体。
- 新增 `PresentationMaterializationSystem`：只消费 presentation view / cue 和 `PresentationPrefabCatalog`，实例化或更新 ECS presentation entity。
- 明确第一版使用 Entities Graphics 兼容的共享 Mesh / Material 形状，为 GPU instancing 留出 per-instance 数据位置。
- 后续再通过独立实现把 Service / Behavior emission 和真实 domain / behavior result cue bridge 接到同一组 input contract。
- 不实现真实 BehaviorPresentationEmissionSystem，不读取 Relation 当前底层组件，不实现 UGUI，不新增 EventBus，不实现运行时手写 Mesh/Material 注册。

## Impact

- Affected specs: `presentation-layer`
- Related specs: `event-infrastructure`, `entity-lifecycle`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Service/Behavior`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Authoring/Presentation`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Baker/Presentation`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Path/Presentation/presentation-layer-path.md`
  - 更新相关 Path 双向依赖
