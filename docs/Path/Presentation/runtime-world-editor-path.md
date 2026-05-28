# Runtime World Editor 路径

## 目的

Runtime World Editor 是 Editor / Development Build only 的运行时调试编辑入口。它是 Move / Push v1 的最小手动端到端验证工具：可以放置 `Actor`、`PushBox`、`Wall`，选中 Actor 创建标准 `BehaviorRequest(Move)`，通过 `TickDriverRequest` 推进 Full / Presentation / Cleanup tick，并只读展示 selected entity facts、最近 Move / Push request 状态和 Behavior Trace。

Debug PlayerControl 复用 Runtime World Editor 设置和标记的 Actor，用键盘创建同一类标准 Move request。Runtime World Editor 创建 Actor 时会创建或复用该 Actor 对应的 `PlayerControllerBodySource`；选中 Actor 后点 `Set Player` 会把该 Actor 标记为可响应 WASD，不覆盖其他 Actor 的控制 source。这个 source 只是 Ability / 输入侧引用，不是 Relation Body membership。

它不实现正式 tile、MovementPermission、PushBackfill、Actor 跟随箱子移动，也不绕过 TickPipeline / Resolver / Plan Arbitration / Commit。Runtime World Editor 只提供 port GE apply 调试按钮来创建标准 `GameplayEffectApplyRequest`，不直接写 GE view、Graph、Body 或 Grid。Runtime World Editor 的 request inspection、port / hard edge inspection 和 trace inspection 都是只读 debug view，不是权威缓存，不创建 presentation entity 或 GameObject proxy。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/RuntimeDebugUtility.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Trace/Components/BehaviorTraceComponents.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Scenes/Sandbox/MovePushDebug.unity
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorStructuredTraceTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：复用 Runtime Debug Utility 的 tick / destroy / inspection primitive，不保留旧 IMGUI 场景 UI。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：`Move selected` 和 Debug PlayerControl 只创建标准 `BehaviorRequest(Move) + MoveDirection`，Move / Push 结果仍由业务链路产生。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Runtime World Editor 只读 Move / Push request 的 `BehaviorTraceRecord`，显示 stage / kind / reason / related request / plan / cell，不通过 Trace 推导权威状态。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Full / Presentation / Cleanup 只创建 `TickDriverRequest`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：`Actor`、`PushBox`、`Wall` 写入最小 Grid facts，GridSpatialIndex 仍是派生快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：`Actor`、`PushBox`、`Wall` 调试 fixture 通过 Relation Protocol 的 BodySource grant 入口声明 `RigidBodyScopeTag` source，并在需要时修复最小 RigidBody membership，供 TargetScopedBody resolver 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Runtime World Editor 的 port GE 按钮只创建 `GameplayEffectApplyRequest`，并只读 `OwnedGameplayTag` inspection。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Runtime World Editor 依赖 Gameplay RigidBody relation adapter 在 ActiveGameplay tick 中把 port tag view 翻译为 Relation Protocol input；调试 fixture 自身的 RigidBody source 通过 BodySource grant 输入。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Delete 只创建 runtime debug destroy request，后续通过 EntityLifecycle 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Runtime World Editor 只写 source entity 上的 debug node view，不创建 presentation entity 或 GameObject proxy。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 复用 Runtime World Editor 设置的 Actor、`PlayerControllerBodySource` 标记和 `RuntimeWorldEditorUtility.CreateMoveRequest / CreateFullTickRequest`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Runtime World Editor 的只读 debug 展示边界。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Gameplay RigidBody relation adapter 的手动端到端验证使用 Runtime World Editor 施加 port GE 并查看只读 port / hard edge inspection。

## 当前组件与类型

```text
RuntimeWorldEditor
RuntimeWorldEditorState
RuntimeWorldEditorUtility
RuntimeWorldEditorSlot
RuntimeWorldEditorEntityKind
RuntimeWorldEditorEntityMetadata
RuntimeWorldEditorSelectionSet
RuntimeWorldEditorMovePushInspection
RuntimeWorldEditorMovePushRequestSnapshot
RuntimeWorldEditorTraceSnapshot
RuntimeWorldEditorLayoutDocument
```

## 当前流程

Palette Place：

```text
RuntimeWorldEditorUtility.CreateEntity
-> GridPosition + GridPresenceTag + StableEntityId
-> RuntimeDebugFixtureTag + RuntimeWorldEditorEntityMetadata
-> GridBlockerTag
-> PushBox 额外 PushableTag
-> 通过 RelationCrud.GrantBodySource<RigidBodyScopeTag> 创建 BodySourceGrantRequest
-> BodyTag / BodyTag<RigidBodyScopeTag> / BodyMember / BodyMemberOwner<RigidBodyScopeTag>
-> source entity 上的 debug BehaviorPresentationNodeView
-> Actor 额外创建或复用指向自己的 PlayerControllerBodySource
-> 创建或合并 TickDriverRequest(ActiveGameplay)
```

Move selected：

```text
RuntimeWorldEditorUtility.CreateMoveRequest
-> BehaviorRequest(RequestTypeId = Move, Actor = selected Actor, Target = selected Actor)
-> MoveDirection
-> 不写 GridPosition
```

Apply Port GE：

```text
RuntimeWorldEditorUtility.ApplyPortGameplayEffect
-> PortEffectSpecRegistration.Register()
-> GameplayEffectApplyRequest(SpecId = Port Direction, Source = selected, Instigator = selected, Target = selected)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不写 OwnedGameplayTag / GraphCreateRequest / GraphEdge / BodyMember / GridPosition / BehaviorRequest
```

Port 单源：Runtime World Editor 把 `OwnedGameplayTag` 视为 port 唯一权威。`TrySnapshot` 通过 `GameplayTagViewQuery` 把所有 4 个 port tag 读成 `RuntimeWorldEditorPortDirectionFlags`（位掩码），写入 `snapshot.PortDirections`；`PortDirection` 字段仅作为 flags 的 first 方向兼容只读视图，不再读 `RuntimeWorldEditorEntityMetadata.PortDirection`。Save layout 因此记录的是 entity 当前真实的全部 GE port 状态。

`SaveLayout` 在序列化前调 `selection.RemoveMissing(entityManager)` 强制按当前 World 重建所有 selection snapshot，避免 selection 在加入后世界状态变化（例如 Apply Port GE 后 OwnedGameplayTag 才出现）导致 layout 写出过期 snapshot。

`SaveLayout` / `TryLoadLayout` 通过 `Newtonsoft.Json` 序列化与反序列化，支持 `RuntimeWorldEditorLayoutEntry.PortDirections : List<string>` 多 port，并兼容旧版只有 `PortDirection` 字符串的 layout（加载时若 `PortDirections` 为空且 `PortDirection` 非空则降级填充单 port flag）。

Layout Place port：

```text
RuntimeWorldEditorUtility.PlaceLayout / CopySelectionTo
-> CreateEntity 写 metadata.RuntimeEffectKind=None
-> 当 entry / source.EffectKind 为 TemporaryPort 时调 SetRuntimeEffect(TemporaryPort, direction)
-> SetRuntimeEffect 写 metadata.PortDirection 作为 layout 输入缓冲
-> SetRuntimeEffect 调 ApplyPortGameplayEffect 走标准 GameplayEffectApplyRequest 路径
-> 不直接写 OwnedGameplayTag / ActiveGameplayEffect / GraphEdge
```

`metadata.PortDirection` 仅作为 layout / Copy 的一次性输入缓冲，不参与 inspection 与 save 的 port 真相判断。

Tick buttons：

```text
Full Tick: TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)
Presentation Tick: TickDriverRequest(ActiveGameplay | AdvanceSimulation)
Cleanup Tick: TickDriverRequest(Cleanup)
-> 如果已有同 source 的 debug tick request，则合并 flags
-> 不写 SimulationTick / TickPipelineEvent
```

Request inspection：

```text
RuntimeWorldEditorUtility.InspectMovePush
-> 只读 selected entity facts
-> 只读最近 MoveRequest / PushRequest 的 target、direction、ready tick、waiting、terminal result / reason
-> 只读最近 MoveRequest / PushRequest 的 Trace count 和最新 Trace stage / kind / reason / related request / plan / entity / cell / detail
-> 不写业务事实
```

## 测试清单

```text
RuntimeWorldEditorTests
BehaviorStructuredTraceTests
MovePushDebugPlaytestTests
RuntimeDebugUtilityTests
BehaviorMovePushTests
BehaviorPresentationEmissionTests
PresentationSystemTests
ApplyPortGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly
Inspection_ReadsOwnedPortTagsAndHardEdgesWithoutWritingFacts
LayoutPortDirectionPlacesApplyRequestWithoutGraphAuthority
LayoutPortRoundTrip_RebuildsApplyRequestFromOwnedPortTag
LayoutMultiPortRoundTrip_PreservesAllPortDirections
LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort
SaveLayout_RefreshesStaleSnapshotsBeforeSerialization
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 用 Runtime World Editor 放置 `Actor(0,0)` 和 `PushBox(1,0)`。
4. 选中 Actor，点 `Move Right`，确认只出现 MoveRequest，实体不移动。
5. 点 `Full Tick` 一次，确认 MoveRequest terminal 为 `PushRequestCreated`，出现 PushRequest，Actor 和 PushBox 都不动，并显示 push-created Trace。
6. 再点 `Full Tick` 一次，确认 PushBox 从 `(1,0)` 到 `(2,0)`，PushRequest 显示 plan / commit / result emitted Trace。
7. 用 `Wall(1,0)` 替代 PushBox，确认 MoveRequest blocked 且显示 blocked Trace。
8. Actor 前方留空，确认 Full Tick 后 Actor 到 `(1,0)`，Trace 显示 plan accepted / commit applied。
9. 设置两个 Actor，分别选中后点 `Set Player`，确认第二个不会覆盖第一个；重复点同一个 Actor 不会新增重复 source。
10. 按 WASD，确认 Debug PlayerControl 为每个被 Set Player 标记的 Actor 各创建一个 MoveRequest，且只发一个 Full Tick request。
11. 选中 Actor 点 `Apply Port Right GE`，确认只创建 GE apply request 和 ActiveGameplay tick request。
12. 选中 PushBox 点 `Apply Port Left GE`，推进两次 `Full Tick`，确认 inspection 出现 port tag 和 hard edge 数量，且不是 Runtime World Editor 直接写 Graph / Body。
13. 全程确认没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit，也没有通过 Trace 创建 Presentation cue。
```
