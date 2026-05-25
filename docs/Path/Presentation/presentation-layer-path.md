# Presentation Layer 路径

## 目的

Presentation Layer 是 ECS 实体表现 materialization 层。

第一版目标是让表现层可以和 Relation / Behavior 并行开发：测试或调试 bootstrap 可以手动创建 presentation view / cue，Service / Behavior 也可以通过同一组输入契约发射 node view，Presentation 只负责把这些输入 materialize 成 ECS presentation entity。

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
第一版只实现 node view emission，不实现 relation / body debug view emission
第一版不实现真实 BehaviorPresentationCueBridgeSystem
```

表现层的直接输入是 `BehaviorPresentation*View` 和 `Presentation*Cue`。这些输入可以由 EditMode 测试手动创建，也可以由 Service / Behavior 发射。当前已接入 `BehaviorPresentationNodeEmissionSystem`，它从 `GridPosition + GridPresenceTag + StableEntityId` 发射 `BehaviorPresentationNodeView`；Presentation 本体只消费这些结果和 `PresentationPrefabCatalog`。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/PresentationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/PresentationGenericRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/BehaviorPresentationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/BehaviorPresentationGenericRegistrations.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Authoring/PresentationPrefabCatalogAuthoring.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Bakers/PresentationPrefabCatalogBaker.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Presentation/Systems/BehaviorPresentationNodeEmissionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Systems/PresentationMaterializationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeDebugImGuiConsole.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlaytestConsole.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPresentationEmissionTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationSystemTests.cs
```

当前第一版已实现 presentation input contract、prefab catalog、`BehaviorPresentationNodeEmissionSystem`、`PresentationMaterializationSystem` 和对应 EditMode 测试。旧 `PresentationProjectionSystem` / `PresentationCueBridgeSystem` 已移除；第一版不绑定旧 Subject 位移切片，也不在 Presentation 内直接读取 Relation / Body 当前底层组件。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Presentation 组件、Authoring、Baker、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：BehaviorPresentationNodeEmissionSystem 与 PresentationMaterializationSystem 需要在明确 tick / presentation 更新位置运行；后续 CueBridgeSystem 也需要在 TickEnd / EventCleanup 前后的明确顺序运行。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Presentation cue 应复用 TransientEventTag / TransientEventWriter / EventCleanupSystem，不新增 EventBus；真实 cue bridge 后续接入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：后续 Behavior / Resolver 只发出同一组 `BehaviorPresentation*View` 和 `Presentation*Cue`，Presentation 不直接读取 Behavior 内部状态。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior / Service 侧复用 Presentation 输入契约，并通过 node emission 发出 `BehaviorPresentationNodeView`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug IMGUI Console 只读 `BehaviorPresentationNodeView`、`PresentationSource` 和 `PresentationNodeState`，不创建 presentation view 或 presentation entity。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 palette fixture 可写同 source entity 上的 debug node view 以便现有表现链路读取，但不创建 presentation entity 或 GameObject proxy。

## 目标组件

```text
PresentationPrefabCatalog
PresentationSource
PresentationNodeState
PresentationRelationState
PresentationBodyDebugState<TScope>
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
-> Service / Behavior relation/body emission / cue bridge
-> BehaviorPresentationNodeView
-> BehaviorPresentationRelationView
-> BehaviorPresentationBodyView<TScope>
-> PresentationDisplacementCue / DestroyingCue / DestroyedCue
-> PresentationMaterializationSystem
```

后续接入必须复用第一版输入契约，不能新增第二套表现输入路径。

## 当前 node emission 流程

```text
GridPosition + GridPresenceTag + StableEntityId
-> BehaviorPresentationNodeEmissionSystem
-> BehaviorPresentationNodeView
-> PresentationMaterializationSystem
-> PresentationSource / PresentationNodeState / LocalTransform
```

`BehaviorPresentationNodeEmissionSystem` 挂在 `TickEndSystemGroup`，晚于 `GridSpatialIndexBuildSystem`，早于 `PresentationMaterializationSystem`。它只在 `TickPipelineEvent.Flags` 包含 `ActiveGameplay`、`Commit` 或 `Cleanup` 时更新；不满足 `GridPresenceTag` / `StableEntityId` 或 `EntityLifecycle.CanUse` 的 source 不会保留长期 node view。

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
BehaviorPresentationNodeEmissionSystem 只写 BehaviorPresentationNodeView，不创建 presentation entity
RuntimeDebugImGuiConsole 只读 Presentation 状态并显示，不创建 presentation entity
MovePushDebugPlaytestSetup 必须把 `PresentationPrefabCatalogAuthoring` 放进 SubScene 让 Baker 生成 `PresentationPrefabCatalog`，不能在主 debug 场景用普通 GameObject catalog 当表现旁路
MovePushDebugPlaytestConsole 只能通过 `BehaviorPresentationNodeView -> PresentationMaterializationSystem` 观察 node，不能创建 debug-only floor、proxy 或直接渲染 GameObject
```

## 当前未实现

```text
BehaviorPresentationRelationView emission
BehaviorPresentationBodyView<TScope> emission
真实 BehaviorPresentationCueBridgeSystem
Body displacement result / behavior result 的 cue bridge
真实 Relation / Body 上游表现接入
运行时美术反馈系统
```

后续未实现：

```text
BehaviorPresentationRelationView emission
BehaviorPresentationBodyView<TScope> emission
BehaviorPresentationCueBridgeSystem
Body displacement result / behavior result 的 cue bridge
真实 Relation / Body 上游表现接入
```

## 下一步

```text
1. 后续单独接入 BehaviorPresentationRelationView emission。
2. 后续单独接入 BehaviorPresentationBodyView<TScope> emission。
3. 后续单独接入真实 BehaviorPresentationCueBridgeSystem。
4. 后续将 Body displacement result / behavior result 桥接到 PresentationDisplacementCue。
5. 后续为 cue 增加具体视觉反馈系统。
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
BehaviorPresentationNodeEmission_CreatesNodeViewFromGridPresenceEntity
BehaviorPresentationNodeEmission_UpdatesNodeViewWhenGridPositionChanges
BehaviorPresentationNodeEmission_SkipsEntityWithoutGridPresenceTag
BehaviorPresentationNodeEmission_SkipsEntityWithoutStableEntityId
BehaviorPresentationNodeEmission_SkipsPendingDestroyEntity
BehaviorPresentationNodeEmission_RemovesViewWhenEntityNoLongerEligible
BehaviorPresentationNodeEmission_WaitsWithoutAuthorizedTickFlag
BehaviorPresentationNodeEmission_DoesNotWriteDomainFacts
PresentationMaterialization_ConsumesEmittedNodeView
RuntimeDebugInspector_ReadsPresentationNodeStateWithoutWritingFacts
MovePushDebugPlaytest_SetupMenu_ConfiguresPresentationCatalogThroughSubScene
```

## 手动端到端验证

```text
1. 在 Sandbox SubScene 中放入 PresentationPrefabCatalogAuthoring，并绑定 node / relation ECS prefab。
2. 创建一个拥有 GridPosition + GridPresenceTag + StableEntityId 的 source entity。
3. 推进包含 ActiveGameplay 或 Commit 的 tick，确认 source entity 自动获得 BehaviorPresentationNodeView。
4. 推进表现系统，确认 Presentation 根据 node view 创建 presentation entity。
5. 修改 source entity 的 GridPosition，再推进授权 tick，确认 node view 和 presentation entity 位置更新。
6. 手动创建 BehaviorPresentationRelationView(A-B)，确认 relation presentation entity 创建或更新。
7. 手动创建 PresentationDisplacementCue，确认只产生表现反馈，不写 Domain fact。
8. 手动创建 PresentationDestroyingCue / PresentationDestroyedCue，确认不绕过 EntityLifecycle 或直接销毁 Domain entity。
9. 删除 PresentationPrefabCatalog 后推进系统，确认系统等待且不创建 GameObject proxy 或独立渲染路径。
10. 运行 MovePushDebug setup 菜单，确认 catalog 位于 `MovePushDebugPresentationSubScene`，Play 后点击 `Setup Push Box` 并推进 tick，确认可见 node 来自 `PresentationMaterializationSystem` 产出的 `PresentationNodeState`。
```
