# Runtime World Editor 路径

## 目的

Runtime World Editor 是 Editor / Development Build only 的运行时调试编辑入口。它是 Move / Push v1 的最小手动验证工具：可以放置 `Actor`、`PushBox`、`Wall`，选中 Actor 创建标准 `BehaviorRequest(Move)`，通过 `TickDriverRequest` 推进 Full / Presentation / Cleanup tick，并只读展示 Move / Push request 状态。

Debug PlayerControl 复用 Runtime World Editor 放置和标记的 Actor，用键盘创建同一类标准 Move request。Runtime World Editor 创建 Actor 时会创建或复用该 Actor 对应的 `PlayerControllerBodySource`；选中 Actor 后点 `Set Player` 会把该 Actor 标记为可响应 WASD，不会覆盖其他 Actor 的控制 source。这个 source 只是 Ability / 输入侧引用，不是 Relation Body membership。

它解决：

```text
运行时 hover cell 和 ghost preview
Actor / PushBox / Wall 最小 Move Push fixture 放置
单选、Shift 追加选择、矩形框选和清空选择
debug fixture copy / move / layout save / load / place
selected Actor 的 Move Right / Left / Up / Down 请求创建
selected Actor 的 Set Player 调试控制源创建 / 复用；旧 debug Actor 缺少 rigid body owner 时可修复最小调试 body fixture
Full Tick / Presentation Tick / Cleanup Tick 请求创建
selected entity 的 Grid / Pushable / Body facts 只读显示
最近 MoveRequest / PushRequest 状态只读显示
delete request 走 EntityLifecycle / DeferredDestroy
```

它不解决：

```text
不实现 GE
不实现正式 tile
不实现 MovementPermission
不实现 PushBackfill 或 Actor 跟随箱子移动
不绕过 TickPipeline / Resolver / Plan Arbitration / Commit
不把 request inspection 当权威缓存
不保留 RuntimeDebugImGuiConsole 或 MovePushDebugPlaytestConsole 场景 UI
不创建 presentation entity 或 GameObject proxy
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/MovePushDebugPlayerControl.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/RuntimeDebugUtility.cs
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation/Debug/Systems/RuntimeDebugEntityDestroySystem.cs
Client/DG_ECS_Client/Assets/Game/Editor/MovePushDebugPlaytestSetup.cs
Client/DG_ECS_Client/Assets/Scenes/Sandbox/MovePushDebug.unity
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/RuntimeWorldEditorTests.cs
Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/MovePushDebugPlaytestTests.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：复用 Runtime Debug Utility 的 tick / destroy / inspection primitive，不保留旧 IMGUI 场景 UI。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：`Move selected` 和 Debug PlayerControl 只创建标准 `BehaviorRequest(Move) + MoveDirection`，Move / Push 结果仍由业务链路产生。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Full / Presentation / Cleanup 只创建 `TickDriverRequest`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：`Actor`、`PushBox`、`Wall` 写入最小 Grid facts，GridSpatialIndex 仍是派生快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：`Actor`、`PushBox`、`Wall` 调试 fixture 通过 Relation Protocol 声明 `RigidBodyScopeTag` source，并在需要时修复最小 RigidBody membership，供 TargetScopedBody resolver 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Delete 只创建 runtime debug destroy request，后续通过 EntityLifecycle 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Runtime World Editor 只写 source entity 上的 debug node view，不创建 presentation entity 或 GameObject proxy。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 复用 Runtime World Editor 设置的 Actor、`PlayerControllerBodySource` 标记和 `RuntimeWorldEditorUtility.CreateMoveRequest / CreateFullTickRequest`。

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
RuntimeWorldEditorLayoutDocument
```

## 当前流程

```text
Palette Place
-> RuntimeWorldEditorUtility.CreateEntity
-> GridPosition + GridPresenceTag + StableEntityId
-> RuntimeDebugFixtureTag + RuntimeWorldEditorEntityMetadata
-> GridBlockerTag
-> PushBox 额外 PushableTag
-> 通过 RelationCrud.DeclareBodySource<RigidBodyScopeTag> 创建 BodySourceDeclareRequest
-> BodyTag / BodyTag<RigidBodyScopeTag> / BodyMember / BodyMemberOwner<RigidBodyScopeTag>
-> source entity 上的 debug BehaviorPresentationNodeView
-> Actor 额外创建或复用指向自己的 PlayerControllerBodySource
-> 创建或合并 TickDriverRequest(ActiveGameplay)，让 Body source command、Body lifecycle 和 GridSpatialIndex 在正常 tick 中刷新派生事实
-> 不直接写 BodySourceTag<RigidBodyScopeTag> / BodyDirtyTag<RigidBodyScopeTag>；Body source 仍经 Relation Protocol 落地
```

```text
Move selected
-> RuntimeWorldEditorUtility.CreateMoveRequest
-> BehaviorRequest(RequestTypeId = Move, Actor = selected Actor, Target = selected Actor)
-> MoveDirection
-> 不写 GridPosition
```

```text
Set Player
-> RuntimeWorldEditorUtility.EnsurePlayerControllerBodySource
-> 若 selected Actor 是 Runtime World Editor debug fixture 且缺少 BodyMemberOwner<RigidBodyScopeTag>，先经 Relation Protocol 补 RigidBody source 声明、最小 RigidBody membership 和 debug node view
-> 若已有 PlayerControllerBodySource.SourceEntity 指向 selected Actor，复用该 source
-> 若没有指向 selected Actor 的 source，新建一个 debug control source entity
-> 不覆盖其他 Actor 的 PlayerControllerBodySource
-> 不把 PlayerControllerBodySource 当成 Relation Body source
```

```text
Tick buttons
-> Full Tick: TickDriverRequest(ActiveGameplay | BehaviorVm | Commit | AdvanceSimulation)
-> Presentation Tick: TickDriverRequest(ActiveGameplay | AdvanceSimulation)
-> Cleanup Tick: TickDriverRequest(Cleanup)
-> 若已有同 source 的 debug tick request，则合并 flags，避免同一调试输入留下多个待消费 tick request
-> 不写 SimulationTick / TickPipelineEvent
```

```text
Request inspection
-> RuntimeWorldEditorUtility.InspectMovePush
-> 只读 selected entity facts
-> 只读最近 MoveRequest / PushRequest 的 target、direction、ready tick、waiting、terminal result / reason
-> 不写业务事实
```

## 测试清单

```text
RuntimeWorldEditorTests
MovePushDebugPlaytestTests
RuntimeDebugUtilityTests
BehaviorMovePushTests
BehaviorPresentationEmissionTests
PresentationSystemTests
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 用 Runtime World Editor 放置 `Actor(0,0)` 和 `PushBox(1,0)`。
4. 选中 Actor，点 `Move Right`，确认只出现 MoveRequest，实体不移动。
5. 点 `Full Tick` 一次，确认 MoveRequest terminal 为 `PushRequestCreated`，出现 PushRequest，Actor 和 PushBox 都不动。
6. 再点 `Full Tick` 一次，确认 PushBox 从 `(1,0)` 到 `(2,0)`，Actor 仍在 `(0,0)`。
7. 用 `Wall(1,0)` 替代 PushBox，确认 MoveRequest blocked。
8. Actor 前方留空，确认 Full Tick 后 Actor 到 `(1,0)`。
9. 放置两个 Actor，分别选中后点 `Set Player`，确认第二个不会覆盖第一个；重复点同一个 Actor 不会新增重复 source。
10. 按 WASD，确认 Debug PlayerControl 为每个被 Set Player 标记的 Actor 各创建一个 MoveRequest，且只发一个 Full Tick request。
11. 全程确认没有 GE、没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit。
```
