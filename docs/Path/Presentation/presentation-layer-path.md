# Presentation Layer 路径

## 目的

Presentation Layer 是 ECS 实体表现 materialization 层。

第一版目标是让表现层可以和 Relation / Behavior 并行开发：测试或调试 bootstrap 可以手动创建 presentation view / cue，Presentation 只负责把这些输入 materialize 成 ECS presentation entity。

它解决：

```text
把 presentation view 变成可渲染 ECS presentation entity
把 presentation cue 当作瞬时表现输入
通过烘焙 prefab catalog 统一选择 node / relation 表现 prefab
为后续 Entities Graphics / GPU instancing 保留共享 Mesh / Material 路径
```

它不解决：

```text
不解释 Tree / Graph / Body scope
不做 Scope / Resolver / edge filter
不直接读取 GridPosition / TreeChild / GraphEdge / BodyMember 来生成表现语义
不写 GridPosition / TreeChild / GraphEdge / BodyMember
不创建 DestroyRequest
不新增 EventBus
不创建 GameObject proxy
不实现 UGUI
第一版不实现真实 BehaviorPresentationEmissionSystem
第一版不实现真实 BehaviorPresentationCueBridgeSystem
```

表现层的直接输入是 `BehaviorPresentation*View` 和 `Presentation*Cue`。这些输入第一版可以由 EditMode 测试手动创建；后续 Service / Behavior 读取 Relation public facts 后也必须发同一组输入。Presentation 本体只消费这些结果和 `PresentationPrefabCatalog`。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Presentation/PresentationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Authoring/Presentation/PresentationPrefabCatalogAuthoring.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Baker/Presentation/PresentationPrefabCatalogBaker.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Presentation/PresentationCueBridgeSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Presentation/PresentationProjectionSystem.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationSystemTests.cs
```

当前 Presentation 代码仍是旧切片状态：`PresentationProjectionSystem` 和 `PresentationSystemTests` 处于注释态，`PresentationCueBridgeSystem` 仍是待替换的旧桥接代码。实现 `add-presentation-layer` 第一版时应先实现 presentation input contract、prefab catalog 和 `PresentationMaterializationSystem`，不要绑定旧 Subject 位移切片，也不要在 Presentation 内直接读取 Relation / Body 当前底层组件。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Presentation 组件、Authoring、Baker、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：PresentationMaterializationSystem 需要在明确 tick / presentation 更新位置运行；后续 BehaviorPresentationEmissionSystem 和 CueBridgeSystem 也需要在 TickEnd / EventCleanup 前后的明确顺序运行。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Presentation cue 应复用 TransientEventTag / TransientEventWriter / EventCleanupSystem，不新增 EventBus；真实 cue bridge 后续接入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：后续 Behavior / Resolver 只发出同一组 `BehaviorPresentation*View` 和 `Presentation*Cue`，Presentation 不直接读取 Behavior 内部状态。

## 被谁依赖

- 无

## 目标组件

```text
PresentationPrefabCatalog
PresentationSource
PresentationNodeState
PresentationRelationState
PresentationCueTag
PresentationDisplacementCue
PresentationDestroyingCue
PresentationDestroyedCue
```

表现输入组件归 Service / Behavior 契约拥有，但第一版可以由测试手动创建：

```text
BehaviorPresentationNodeView
BehaviorPresentationRelationView
BehaviorPresentationBodyView<TScope>
```

这些 view 可以记录 Tree root、Graph edge、`Body<TScope>`、scope、成员数量等调试信息，但 Presentation 只按 view 字段 materialize，不反向读取 Domain。`BehaviorPresentationBodyView<TScope>` 第一版只用于调试显示，不支持交互选择，不作为行为入口或权威事实。

## 第一版目标流程

```text
EditMode test / debug bootstrap
-> 创建 BehaviorPresentationNodeView
-> 创建 BehaviorPresentationRelationView
-> 创建 BehaviorPresentationBodyView<TScope>
-> 创建 PresentationDisplacementCue / DestroyingCue / DestroyedCue
-> PresentationMaterializationSystem
-> Instantiate baked ECS prefab from PresentationPrefabCatalog
-> 写 PresentationSource / PresentationNodeState / PresentationRelationState / LocalTransform
```

## 后续接入流程

```text
Relation public read-only facts / Behavior result
-> Service / Behavior emission / cue bridge
-> BehaviorPresentationNodeView
-> BehaviorPresentationRelationView
-> BehaviorPresentationBodyView<TScope>
-> PresentationDisplacementCue / DestroyingCue / DestroyedCue
-> PresentationMaterializationSystem
```

后续接入必须复用第一版输入契约，不能新增第二套表现输入路径。

## 设计边界

```text
Presentation 只消费 presentation view / cue 和 prefab catalog
Presentation 不直接扫描 Tree / Graph / Body<TScope> 来决定表现语义
Presentation 不把 scoped Body debug view 当行为入口或权威事实
Presentation 不写任何 Domain fact
Presentation 不绕过 EntityLifecycle 处理销毁
Presentation cue 是瞬时表现输入，不是长期状态
长期表现状态必须由 presentation view 重建，再由 Presentation materialize
Prefab 只能来自 Baker 写入的 PresentationPrefabCatalog
运行时不创建 Mesh / Material，不调用 GameObject.Instantiate
旧 view 不可用时只能根据 view 生命周期、tick 或显式 destroyed cue 处理表现实体，不能反查 Domain
```

## 当前未实现

```text
BehaviorPresentationNodeView / RelationView / BodyView<TScope>
PresentationPrefabCatalogAuthoring / Baker
PresentationMaterializationSystem
Presentation cue 组件和消费路径
Presentation Path 对应 EditMode 测试
```

后续未实现：

```text
BehaviorPresentationEmissionSystem
BehaviorPresentationCueBridgeSystem
Body displacement result / behavior result 的 cue bridge
真实 Relation / Behavior 上游接入
```

## 下一步

```text
1. 定义 `BehaviorPresentation*View` 和 `Presentation*Cue` 输入组件。
2. 实现 PresentationPrefabCatalogAuthoring / Baker。
3. 实现 PresentationMaterializationSystem，只消费 view / cue 和 prefab catalog。
4. 用 EditMode 测试手动创建 view / cue，验证 materialization。
5. 验证 Presentation 不直接读取 Tree / Graph / Body。
6. 后续单独接入 BehaviorPresentationEmissionSystem 和真实 cue bridge。
```

## 测试清单

```text
PresentationMaterialization_CreatesNodePresentationFromManualNodeView
PresentationMaterialization_UpdatesTransformFromManualNodeView
PresentationMaterialization_CreatesRelationPresentationFromManualRelationView
PresentationMaterialization_ConsumesScopedBodyDebugViewAsDebugOnly
PresentationMaterialization_DoesNotReadTreeGraphOrBodyDirectly
PresentationCue_DisplacementCueDoesNotWriteDomainFacts
PresentationCue_DestroyingAndDestroyedCueDoNotBypassEntityLifecycle
PresentationMaterialization_WaitsWithoutPrefabCatalog
PresentationLayer_DoesNotRequireBehaviorEmissionSystemInFirstVersion
```

## 手动端到端验证

```text
1. 在 Sandbox SubScene 中放入 PresentationPrefabCatalogAuthoring，并绑定 node / relation ECS prefab。
2. 通过测试 bootstrap 或 EditMode 测试手动创建 BehaviorPresentationNodeView(A)。
3. 推进表现系统，确认 Presentation 根据 node view 创建 presentation entity。
4. 修改 node view 的 GridPosition，再推进表现系统，确认 presentation entity 位置更新。
5. 手动创建 BehaviorPresentationRelationView(A-B)，确认 relation presentation entity 创建或更新。
6. 手动创建 PresentationDisplacementCue，确认只产生表现反馈，不写 Domain fact。
7. 手动创建 PresentationDestroyingCue / PresentationDestroyedCue，确认不绕过 EntityLifecycle 或直接销毁 Domain entity。
8. 删除 PresentationPrefabCatalog 后推进系统，确认系统等待且不创建 GameObject proxy 或独立渲染路径。
```
