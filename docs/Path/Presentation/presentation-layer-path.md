# Presentation Layer 路径

## 目的

Presentation Layer 是 ECS 实体表现 materialization 层。它只消费 presentation view / cue 和 prefab catalog，把这些输入 materialize 成 ECS presentation entity。当前 Runtime World Editor 可以在 debug fixture source entity 上写 `BehaviorPresentationNodeView`，但不会创建 presentation entity 或 GameObject proxy。

它解决：

```text
把 presentation view 变成可渲染 ECS presentation entity
把 presentation cue 当作瞬时表现输入
通过烘焙 prefab catalog 统一选择 node / relation 表现 prefab
让 Runtime World Editor 的 debug node view 走同一套 materialization 链路
为后续 presentation-only 插值复用通用 RuntimeEasing 数学采样
为 Body translate / rebound 提供 presentation-only 组合体动画 root
```

它不解决：

```text
不解释 Tree / Graph / Body scope
不直接读取 GridPosition / TreeChild / GraphEdge / BodyMember 来生成表现语义
不写 Domain fact
不创建 DestroyRequest
不新增 EventBus
不创建 GameObject proxy
不保留 MovePushDebugPlaytestConsole 作为表现旁路
不让 RuntimeEasing 改变当前 materialization 跳格行为
不让 Body 动画写 GridPosition / BodyMember / BehaviorResult 等权威事实
```

在 Gameplay Pipeline Contract 中，Presentation Layer 落在 `Presentation Read`。它只消费 view / cue 并维护 presentation-only display state；future GameplayCue bridge 只能把状态或结果翻译成 Presentation cue input，不能让 Presentation 写 Domain、Behavior、GE、Attribute、Relation 或 Destroy 权威事实。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/PresentationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Components/BehaviorPresentationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Components/PresentationBodyAnimationComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Authoring/PresentationBodyAnimationTimingAuthoring.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Systems/PresentationBodyMotionSampler.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Animation/Systems/PresentationBodyAnimationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Authoring/PresentationPrefabCatalogAuthoring.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/PrefabCatalog/Bakers/PresentationPrefabCatalogBaker.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationNodeEmissionSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/RopeConstraint/Systems/BehaviorRopePresentationBridgeSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Components/BehaviorPresentationBodyMotionBridgeComponents.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/Grid/Systems/BehaviorPresentationBodyMotionBridgeSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Materialization/Systems/PresentationMaterializationSystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorPresentationEmissionTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationBodyAnimationTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/PresentationSystemTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Presentation 组件、Authoring、Baker、系统和 EditMode 测试需要通过 ECS 运行时与测试程序集编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Build\runtime-folder-layout-path.md：当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：BehaviorPresentationNodeEmissionSystem 与 PresentationMaterializationSystem 需要在明确 tick / presentation 更新位置运行。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Presentation cue 应复用 TransientEventTag / TransientEventWriter / EventCleanupSystem，不新增 EventBus。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\math-utility-path.md：Presentation 后续插值可以复用 RuntimeEasing 进行 presentation-only 数值采样，但当前 materialization 仍保持跳格行为。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior / Service 侧复用 Presentation 输入契约，并通过 node emission 发出 `BehaviorPresentationNodeView`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Rope presentation bridge 读取 rope relation facts 并投影为 presentation view；materialization 不直接读 Relation Graph。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Presentation Layer 作为 Presentation Read 阶段受 Gameplay Pipeline Contract 约束，只读 view / cue，不写玩法权威事实。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 依赖 Presentation Layer 作为当前 Presentation Read / materialization 落地路径。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior / Service 侧复用 Presentation 输入契约，并通过 node emission 发出 `BehaviorPresentationNodeView`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 的表现反馈依赖 Presentation Body motion cue、bridge 和 animation root。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug Utility inspection 只读 `BehaviorPresentationNodeView`、`PresentationSource` 和 `PresentationNodeState`，不创建 presentation view 或 presentation entity。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-world-editor-path.md：Runtime World Editor 的 palette fixture 可写同 source entity 上的 debug node view 以便现有表现链路读取，但不创建 presentation entity 或 GameObject proxy。

## 当前 node emission 流程

```text
GridPosition + GridPresenceTag + StableEntityId
-> BehaviorPresentationNodeEmissionSystem（Movement/Grid presentation adapter）
-> BehaviorPresentationNodeView
-> PresentationMaterializationSystem
-> PresentationSource / PresentationNodeState / LocalTransform
```

`PresentationMaterializationSystem` materialize node view 后会检查已有 `PresentationSource + PresentationNodeState`。如果 source 不存在、进入 PendingDestroy、不可用，或已经没有任何可用 `BehaviorPresentationNodeView` 指向该 source，它会销毁对应 node presentation，避免 Cleanup-only 删除后留下可见但不可选的 stale presentation。

当前 materialization 在单次 `OnUpdate` 内为 node、relation、`RigidBodyScopeTag` body debug、`HealthBodyScopeTag` body debug 分别构建本帧临时 `PresentationSource.Source -> presentation entity` 索引；node stale cleanup 同帧收集可用 `BehaviorPresentationNodeView.Source` 集合。view materialization 先查本帧索引，缺失时才 instantiate prefab，并在写入 `PresentationSource` 后立即把新 presentation 写回本帧索引，避免同一帧重复 source view 生成重复 presentation。`PresentationDestroyedCue` cleanup 先收集本帧 destroyed source，再单次扫描 `PresentationSource` 删除匹配 presentation。

这些索引只存在于 `PresentationMaterializationSystem.OnUpdate` 的 `Allocator.Temp` 生命周期内，不是长期 registry、缓存、Domain / Service / Relation / Gameplay 权威事实，也不会被其他系统读取。屏幕外 tile 可见性、camera culling、interest set、chunk streaming 或“屏幕外逻辑 tile 不物化”的规则不属于当前实现路径；node view eligible 条件仍由 `BehaviorPresentationNodeEmissionSystem` 的现有契约决定。

## 当前 Body 动画流程

```text
BehaviorCommitApplied + BehaviorGridDisplacementEffect
-> BehaviorPresentationBodyMotionBridgeSystem（Movement/Grid presentation adapter）
-> PresentationBodyMotionCue(Translate) + PresentationBodyMotionMember buffer
-> PresentationMaterializationSystem 先同步最新 node presentation
-> PresentationBodyAnimationSystem 创建 presentation-only root
-> member presentation entity 挂到 root 下并保持 local offset
-> root 按 cue tick window / PresentationBodyAnimationTimingConfig.SecondsPerTick 播放
-> 完成后释放 ownership，并把 member presentation 对齐最终 presentation pose
```

`BehaviorPresentationBodyMotionBridgeSystem` 会在同一个 applied plan 内按 `BehaviorGridDisplacementEffect.ToCell - FromCell` 分组创建 `Translate` cue。同方向位移可以共享一个 animation root；不同方向位移必须拆成多个 cue / root，避免蛇腱转弯或跟随时把整组成员当成同一个刚体平移。

```text
BehaviorMovementSolveOutcome(BlockedByObstacle / BlockedByPushable)
-> BehaviorPresentationBodyMotionBridgeSystem
-> PresentationBodyMotionCue(Rebound) + PresentationBodyMotionMember buffer
-> PresentationBodyAnimationSystem 创建 presentation-only root
-> root 沿 blocked direction 前探 ReboundDistanceCells 后回到原点
-> 完成后 member presentation 回到原 presentation pose
```

`PresentationBodyAnimationTimingConfig` 第一版由 ECS singleton / authoring 写入，包含 `SecondsPerTick`、`TranslateDurationTicks`、`ReboundDurationTicks`、`ReboundDistanceCells`。推荐 `0.12s / 0.10s / 0.25 cell` 只作为配置输入和测试 fixture，不写入 sampler 常量。

`PresentationMaterializationSystem` 在 presentation entity 带 `PresentationBodyAnimationOwnership` 时不覆盖当前播放 transform；ownership 释放后，下一次 materialization 会按 `BehaviorPresentationNodeView` 重新对齐。

`PresentationBodyAnimationSystem` 采样时同步 root / member 的 `LocalTransform` 与 `LocalToWorld`。动画 root 是 presentation-only entity，但可见 member 必须在同帧拥有正确 world pose，避免 root 已缓动而渲染表现仍停在原格。

`PresentationBodyAnimationSystem` 直接挂在 `SimulationSystemGroup`，并通过 `[UpdateAfter(typeof(TickEndSystemGroup))] [UpdateBefore(typeof(EventCleanupSystem))]` 固定相对 `BehaviorPresentationBodyMotionBridgeSystem` 与 `EventCleanupSystem` 的顺序，不写 `RequireForUpdate<TickPipelineEvent>`。它每帧都运行，把 cue 在 `EventCleanupSystem` 销毁前消费一次，并按 render frame `SystemAPI.Time.DeltaTime` 累计 `ElapsedSeconds` 推进 root 缓动；非 tick 帧只 sample 已存在的 animation root，cue 与 ownership 仍只在 tick 帧由 bridge 与 materialization 写入。

`RuntimeEasing` 当前是可复用数学函数库。Body 动画 sampler 复用它计算 eased progress；普通 node materialization 没有 ownership 时仍直接把 `GridPosition(x, y)` 映射到 `LocalTransform(x, 0, y)`。

## 当前 rope relation view 流程

```text
GraphEdge + RopeEdgeTag + endpoint GridPosition + RopeEdgeDefinitionRef(optional)
-> BehaviorRopePresentationBridgeSystem
-> BehaviorPresentationRelationView + BehaviorPresentationRopeRelationView
-> PresentationMaterializationSystem
-> PresentationRelationState + PresentationRopeRelationState
```

`BehaviorRopePresentationBridgeSystem` 是已批准的 Service / Presentation bridge，可以读取 Relation Graph edge、endpoint `GridPosition` 和静态 RopeDefinition。它只写 presentation view，不写 `GraphEdge`、`RopeEdgeTag`、`GridPosition`、GE authority facts 或 Behavior result facts。若任一 endpoint 缺少可用 `GridPosition`，bridge 会移除 / 不生成 rope relation view。

`PresentationMaterializationSystem` 只消费 `BehaviorPresentationRelationView` / `BehaviorPresentationRopeRelationView` 与 prefab catalog。它不直接扫描 Relation Graph，也不自行计算 rope blocked / unresolved authority；`PresentationRopeRelationState` 中的 length / style 只用于展示。

## 测试清单

```text
RuntimeEasingTests
PresentationSystemTests
BehaviorPresentationEmissionTests
RopePresentationBridge_EmitsRopeRelationView
RopePresentationBridge_SkipsMissingEndpointPosition
PresentationMaterialization_ConsumesRopeRelationView
PresentationBodyAnimationTests
RuntimeWorldEditorTests
MovePushDebugPlaytestTests
```

