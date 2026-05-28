# Runtime World Editor 路径

## 目的

Runtime World Editor 是 Editor / Development Build only 的运行时调试编辑入口。它是 Move / Push v1 的最小手动端到端验证工具：可以放置 `Actor`、`PushBox`、`Wall`，选中 Actor 创建标准 `BehaviorRequest(Move)`，通过 `TickDriverRequest` 推进 Full / Presentation / Cleanup tick，并只读展示 selected entity facts、最近 Move / Push request 状态和 Behavior Trace。

Debug PlayerControl 复用 Runtime World Editor 设置和标记的 Actor，用键盘创建同一类标准 Move request。Runtime World Editor 创建 Actor 时会创建或复用该 Actor 对应的 `PlayerControllerBodySource`；选中 Actor 后点 `Set Player` 会把该 Actor 标记为可响应 WASD，不覆盖其他 Actor 的控制 source。这个 source 只是 Presentation debug input 引用，不是 Relation Body membership，也不是正式 Ability runtime。

它不实现正式 tile、MovementPermission、PushBackfill、Actor 跟随箱子移动，也不绕过 TickPipeline / Resolver / Plan Arbitration / Commit。Runtime World Editor 只提供 port GE apply 调试按钮来创建标准 `GameplayEffectApplyRequest`，不直接写 GE view、Graph、Body 或 Grid。Runtime World Editor 的 request inspection、port / hard edge inspection 和 trace inspection 都是只读 debug view，不是权威缓存，不创建 presentation entity 或 GameObject proxy。

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Components/DebugPlayerInputComponents.cs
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
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：`Actor`、`PushBox`、`Wall` 调试 fixture 通过 Relation Protocol 声明 `RigidBodyScopeTag` source，并在需要时修复最小 RigidBody membership，供 TargetScopedBody resolver 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Runtime World Editor 的 GE 调试入口只创建 `GameplayEffectApplyRequest`；layout 保存 / 加载通过 `ActiveGameplayEffect` 反查和回放 `ActiveSpecIds`，inspection 仍只读 `OwnedGameplayTag` 展示 port。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Runtime World Editor inspection 只读 `OwnedGameplayTag` 展示 port 状态。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Runtime World Editor 依赖 Gameplay RigidBody relation adapter 在 ActiveGameplay tick 中把 `BodySource.Rigid` 与 port tag view 翻译为 Relation Protocol input。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Delete 只创建 runtime debug destroy request，后续通过 EntityLifecycle 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Runtime World Editor 只写 source entity 上的 debug node view，不创建 presentation entity 或 GameObject proxy。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 复用 Runtime World Editor 设置的 Actor、`PlayerControllerBodySource` 标记和 `RuntimeWorldEditorUtility.CreateMoveRequest / CreateFullTickRequest`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Behavior Structured Trace 依赖 Runtime World Editor 的只读 debug 展示边界。

## 当前组件与类型

```text
RuntimeWorldEditor
RuntimeWorldEditorState
RuntimeWorldEditorUtility
RuntimeWorldEditorSlot
RuntimeWorldEditorEntityKind
RuntimeWorldEditorEntityMetadata
RuntimeWorldEditorEntitySnapshot
RuntimeWorldEditorSelectionSet
RuntimeWorldEditorMovePushInspection
RuntimeWorldEditorMovePushRequestSnapshot
RuntimeWorldEditorTraceSnapshot
RuntimeWorldEditorLayoutDocument
RuntimeWorldEditorLayoutEntry
PlayerControllerBodySource
```

## 当前流程

Palette Place：

```text
RuntimeWorldEditorUtility.CreateEntity
-> GridPosition + GridPresenceTag + StableEntityId
-> RuntimeDebugFixtureTag + RuntimeWorldEditorEntityMetadata
-> GridBlockerTag
-> PushBox 额外 legacy PushableTag（Movement semantics compatibility）
-> 通过 RelationCrud.GrantBodySource<RigidBodyScopeTag> 创建 BodySourceGrantRequest
-> BodyTag / BodyTag<RigidBodyScopeTag> / BodyMember / BodyMemberOwner<RigidBodyScopeTag>
-> source entity 上的 debug BehaviorPresentationNodeView
-> Actor 额外创建或复用指向自己的 PlayerControllerBodySource（Presentation debug input）
-> 创建或合并 TickDriverRequest(ActiveGameplay)
```

Move selected：

```text
RuntimeWorldEditorUtility.CreateMoveRequest
-> BehaviorRequest(RequestTypeId = Move, Actor = selected Actor, Target = selected Actor)
-> MoveDirection（MovePush request input）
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

GE 单源：Runtime World Editor 把 `ActiveGameplayEffect` 视为 layout 中所有 GE 状态的唯一权威。`TrySnapshot` 通过 `ActiveGameplayEffect` query 反查 `Target == entity && State == Active`，把所有命中的 `SpecId` 收集为 `snapshot.ActiveSpecIds : List<GameplayEffectSpecId>`，按 spec id 数字升序去重。`RuntimeWorldEditorEntityMetadata` 仅保留 `Kind` / `Direction`，不再缓存任何 GE / port 状态。Save layout 写出的 `ActiveSpecIds` 因此就是 entity 当前真实的全部 GE 状态。

`SaveLayout` 在序列化前调 `selection.RemoveMissing(entityManager)` 强制按当前 World 重建所有 selection snapshot，避免 selection 在加入后世界状态变化（例如 Apply GE 后 `ActiveGameplayEffect` 才出现）导致 layout 写出过期 snapshot。

`SaveLayout` / `TryLoadLayout` 通过 `Newtonsoft.Json` 序列化与反序列化，写出的字段是 `RuntimeWorldEditorLayoutEntry.ActiveSpecIds : List<ulong>`，与 GE spec id 一一对应。旧版只有 `EffectKind` / `PortDirection` / `PortDirections` 字段的 layout 在 `TryLoadLayout` 后通过兼容映射写入 `ActiveSpecIds`：`EffectKind == "TemporaryPort"` 时把 `PortDirection` 与 `PortDirections` 中的方向映射到对应的 `GameplayPortEffectSpecIds.{Right/Down/Left/Up}`；`EffectKind == "TemporaryAutoMove"` / `"TemporaryImmobile"` 仅复原 fixture，不映射任何 spec id。

Layout Place / Copy：

```text
RuntimeWorldEditorUtility.PlaceLayout / CopySelectionTo
-> CreateEntity 写 fixture（GridPosition / GridPresenceTag / RuntimeDebugFixtureTag / RuntimeWorldEditorEntityMetadata{Kind, Direction} / GridBlockerTag / 可选 legacy PushableTag / RigidBody）
-> 遍历 entry.ActiveSpecIds（layout）或 source.ActiveSpecIds（copy）
-> 若 spec id 为 4 个 port spec id 之一则先调 PortEffectSpecRegistration.Register()
-> GameplayEffectStaticSpecRegistry.TryGet 命中才调 RuntimeWorldEditorUtility.ApplyGameplayEffect 走标准 GameplayEffectApplyRequest 路径
-> 未注册的 spec id 通过 GameplayPortDiagnostics.Log 记录 "layout apply skipped: ... reason=unregistered" 并跳过，不创建 ApplyRequest
-> 不直接写 OwnedGameplayTag / ActiveGameplayEffect / GraphCreateRequest / GraphEdge / BodyMember / GridPosition / BehaviorRequest
```

`RuntimeWorldEditorEntityMetadata` 不再持有任何 GE / port 状态字段；layout 的 GE 通用化让 PushBox / Wall / Actor 在 layout 中可以任意叠加多个已注册 spec id，而不局限于 port。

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
LayoutPortRoundTrip_RebuildsApplyRequestFromActiveGameplayEffect
LayoutMultiPortRoundTrip_PreservesAllActiveSpecIds
LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort
LayoutLegacyPortDirectionsListLoadsAsMultiPort
LayoutNonPortGameplayEffectSpecIdRoundTrip
LayoutSkipsUnregisteredSpecId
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
11. 选中 Actor 点 `Apply Port Right GE`，点 `Full Tick`，再点 `Apply Port Up GE`，再点 `Full Tick`。
12. Save layout，确认生成 json 的 `ActiveSpecIds` 同时包含 Right / Up 对应 spec id 数字，且不写 `EffectKind` / `PortDirection` / `PortDirections` 作为新真相。
13. 删除该 Actor 后 Load layout 并放置，点 `Full Tick`，确认 inspection `Owned ports` 显示 `Right,Up`。
14. 使用旧 `debug-selection.dgentitylayout.json` 加载，确认 PushBox 五连仍正常重建。
15. 手工编辑 layout json 写入未注册 spec id，确认 PlaceLayout 仍创建 fixture，但不创建 ApplyRequest。
16. 全程确认没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit，也没有通过 Trace 创建 Presentation cue。
```
