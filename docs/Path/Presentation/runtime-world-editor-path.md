# Runtime World Editor 路径

## 目的

Runtime World Editor 是 Editor / Development Build only 的运行时调试编辑入口。它是 Move / Push v1 的最小手动端到端验证工具：可以放置 `Actor`、`PushBox`、`Wall`，对 `Actor` debug fixture 启动配置行为 `尝试移动`，通过 `TickDriverRequest` 推进 Full / Presentation / Cleanup tick，并只读展示 selected entity facts、最近 Move / Push request 状态和 Behavior Trace。`PushBox` 只作为 pushable blocker / push subject，不作为 debug MoveActor。

Debug PlayerControl 复用 Runtime World Editor 设置和标记的 Actor，用键盘启动同一个 `尝试移动` 行为。Runtime World Editor 创建 Actor 时会创建或复用该 Actor 对应的 `PlayerControllerBodySource`；选中 Actor 后点 `Set Player` 会把该 Actor 标记为可响应 WASD，不覆盖其他 Actor 的控制 source。这个 source 只是 Presentation debug input 引用，不是 Relation Body membership，也不是正式 Ability runtime。

它不实现正式 tile、MovementPermission、PushBackfill、Actor 跟随箱子移动，也不绕过 TickPipeline / Resolver / Plan Arbitration / Commit。Runtime World Editor 提供 GE apply / remove 调试按钮来创建标准 `GameplayEffectApplyRequest` / `GameplayEffectRemoveRequest`，包括 Ropeable GE；它不直接写 GE view、Graph、Body 或 Grid。Runtime World Editor 的 request inspection、port / hard edge / rope inspection 和 trace inspection 都是只读 debug view，不是权威缓存，不创建 presentation entity 或 GameObject proxy。

Runtime World Editor 的诊断日志默认关闭；需要排查输入或 GE 调试按钮时才显式打开 `LogInputDiagnostics` / `GameplayEffectDiagnostics.Enabled`。`RuntimeWorldEditor.DebugEnabled` 是本地调试开关；关闭后不处理鼠标 / 键盘、不绘制 IMGUI、不读取 inspection / world snapshot / layout 文件列表，也不扫描 port / hard edge overlay。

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
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：`Move selected` 和 Debug PlayerControl 只启动 `BehaviorStartRequest(尝试移动)` 并携带运行时 `MoveDirection`，Move / Push 结果仍由业务链路产生。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-structured-trace-path.md：Runtime World Editor 只读 Move / Push request 的 `BehaviorTraceRecord`，显示 stage / kind / reason / related request / plan / cell，不通过 Trace 推导权威状态。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：Full / Presentation / Cleanup 只创建 `TickDriverRequest`，不直接写 `SimulationTick` 或 `TickPipelineEvent`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：`Actor`、`PushBox`、`Wall` 写入最小 Grid facts，GridSpatialIndex 仍是派生快照。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：`Actor`、`PushBox`、`Wall` 调试 fixture 通过 Relation Protocol 声明 `RigidBodyScopeTag` source，并在需要时修复最小 RigidBody membership，供 TargetScopedBody resolver 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Runtime World Editor 的 GE 调试入口只创建 `GameplayEffectApplyRequest`；layout 保存 / 加载通过 `ActiveGameplayEffect` 反查和回放 `ActiveSpecIds`，inspection 仍只读 `OwnedGameplayTag` 展示 port。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Tag\gameplay-tag-path.md：Runtime World Editor inspection 只读 `OwnedGameplayTag` 展示 port 状态。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Runtime World Editor 创建 / 删除 rope edge 只通过 RelationCrud 提交 Graph request，不直接写 `GraphEdge` / `RopeEdgeTag`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-rope-constraint-path.md：Runtime World Editor 的 Ropeable / rope edge debug 入口服务于 rope constraint 手动验证，但不参与 rope 求解。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-forced-adjacency-constraint-path.md：Runtime World Editor 的 ForcedAdjacency 点击工具服务于强制相邻约束手动验证，但不代表最终玩家 UI。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Relation\rigid-body-relation-adapter-path.md：Runtime World Editor 依赖 Gameplay RigidBody relation adapter 在 ActiveGameplay tick 中把 `BodySource.Rigid` 与 port tag view 翻译为 Relation Protocol input。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Delete 只创建 runtime debug destroy request，后续通过 EntityLifecycle 和 Deferred Destroy 落地。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Runtime World Editor 只写 source entity 上的 debug node view，不创建 presentation entity 或 GameObject proxy。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 复用 Runtime World Editor 设置的 Actor、`PlayerControllerBodySource` 标记和 `RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest / CreateFullTickRequest`。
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
RuntimeWorldEditorLayoutRopeRelationEntry
RuntimeWorldEditorRopeInspection
RuntimeWorldEditorRopeEdgeSnapshot
RuntimeWorldEditorForcedAdjacencyInspection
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
RuntimeWorldEditorUtility.CreateMoveBehaviorStartRequest
-> BehaviorGeneratedCommandBindingCatalog.TryGetBinding(调试移动)
-> 读取 behaviorId = 尝试移动 / runtimeInputSlotId = 网格位移输入 / requestId = 移动请求 / targetBindingId = Owner目标
-> BehaviorStartRequest(DefinitionId = command binding.behaviorId, Owner = selected movable fixture, Anchor = selected movable fixture)
-> BehaviorRuntimeRequestInputTarget(RequestTypeId = command binding.requestId, Target = selected movable fixture)
-> MoveDirection（MovePush runtime input）
-> 不写 GridPosition
-> 不直接创建 BehaviorRequest(Move)
```

`BehaviorCommandBinding.xlsx` 只配置入口命令和行为定义 / request 类型 / target 绑定关系，不配置 `Right / Left / Up / Down` 方向值，不配置运行时 target entity、blocker、winner 或当前格查询结果。方向仍由本次点击或键盘输入写成 `MoveDirection` 运行时组件。

Apply Port GE：

```text
RuntimeWorldEditorUtility.ApplyPortGameplayEffect
-> GameplayEffectApplyRequest(SpecId = Port Direction, Source = selected, Instigator = selected, Target = selected)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不写 OwnedGameplayTag / GraphCreateRequest / GraphEdge / BodyMember / GridPosition / BehaviorRequest
```

Ropeable / Rope Edge debug：

```text
Apply Ropeable
-> GameplayEffectApplyRequest(SpecId = GameplayEffectStaticIds.Ropeable, Source = selected, Instigator = selected, Target = selected)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不写 OwnedGameplayTag / ActiveGameplayEffect

Remove Ropeable
-> 查找 selected 上 ActiveGameplayEffect(SpecId = Ropeable, State = Active)
-> GameplayEffectRemoveRequest(ActiveEffect)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不直接删除 ActiveGameplayEffect / OwnedGameplayTag

Create Rope
-> RWE debug UX 要求两个 selected fixtures 已有 Ropeable tag view
-> RelationCrud.CreateEdge(A, B).WithEdgeTag<RopeEdgeTag>().WithRopeDefinition(definitionId)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不直接写 GraphEdge / RopeEdgeTag / RopeEdgeDefinitionRef authority

Delete First Rope
-> RelationCrud.DestroyEdge(edge)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不直接 DestroyEntity / PendingDestroy
```

RWE 一键 rope 测试场景只创建 Actor / PushBox / Wall debug fixtures、Ropeable GE apply request、GraphCreateRequest(RopeEdgeTag + RopeDefinitionRef) 和 debug tick request；GE tag view 与 Graph edge 仍要由 ActiveGameplay tick 中的正式系统落地。

Forced Adjacency debug：

```text
ForcedAdjacency slot / Tool
-> 第一次点击 debug fixture A
-> RuntimeWorldEditorState.PendingForcedAdjacencyEndpoint = A
-> RuntimeWorldEditorState.SelectedEntity = A
-> 不写 ECS facts
-> 第二次点击 debug fixture B
-> RelationCrud.CreateEdge(A, B).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()
-> 保持 RuntimeWorldEditorState.SelectedEntity = A，便于立即对 endpoint 发起 Move selected 验证强制相邻约束 scope
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不直接写 GraphEdge / ForcedAdjacencyConstraintEdgeTag

点击已有 unordered endpoint pair
-> RelationCrud.DestroyEdge(edge)
-> 创建或合并 TickDriverRequest(ActiveGameplay)
-> 不直接 DestroyEntity / PendingDestroy
```

ForcedAdjacency debug 不读取 4 向 port，不要求 Ropeable，也不决定最终玩家道具 / tile / 材料形态。overlay 只读 `GraphEdge + ForcedAdjacencyConstraintEdgeTag + GridPosition`，画无向 endpoint 连接线。一个 endpoint 可以拥有多个强制相邻约束 neighbor；只有 exact unordered duplicate pair 会被跳过或通过点击 pair 删除。

GE 单源：Runtime World Editor 把 `ActiveGameplayEffect` 视为 layout 中所有 GE 状态的唯一权威。`TrySnapshot` 通过 `ActiveGameplayEffect` query 反查 `Target == entity && State == Active`，把所有命中的 `SpecId` 收集为 `snapshot.ActiveSpecIds : List<GameplayEffectSpecId>`，按 spec id 数字升序去重。`RuntimeWorldEditorEntityMetadata` 仅保留 `Kind` / `Direction`，不再缓存任何 GE / port 状态。Save layout 写出的 `ActiveSpecIds` 因此就是 entity 当前真实的全部 GE 状态。

`SaveLayout` 在序列化前调 `selection.RemoveMissing(entityManager)` 强制按当前 World 重建所有 selection snapshot，避免 selection 在加入后世界状态变化（例如 Apply GE 后 `ActiveGameplayEffect` 才出现）导致 layout 写出过期 snapshot。

`SaveLayout` / `TryLoadLayout` 通过 `Newtonsoft.Json` 序列化与反序列化，写出的字段是 `RuntimeWorldEditorLayoutEntry.ActiveSpecIds : List<ulong>`，与 GE spec id 一一对应。旧版只有 `EffectKind` / `PortDirection` / `PortDirections` 字段的 layout 在 `TryLoadLayout` 后通过兼容映射写入 `ActiveSpecIds`：`EffectKind == "TemporaryPort"` 时把 `PortDirection` 与 `PortDirections` 中的方向映射到对应的 `GameplayPortEffectSpecIds.{Right/Down/Left/Up}`；`EffectKind == "TemporaryAutoMove"` / `"TemporaryImmobile"` 仅复原 fixture，不映射任何 spec id。

Layout Place / Copy：

```text
RuntimeWorldEditorUtility.PlaceLayout / CopySelectionTo
-> CreateEntity 写 fixture（GridPosition / GridPresenceTag / RuntimeDebugFixtureTag / RuntimeWorldEditorEntityMetadata{Kind, Direction} / GridBlockerTag / 可选 legacy PushableTag / RigidBody）
-> 遍历 entry.ActiveSpecIds（layout）或 source.ActiveSpecIds（copy）
-> GameplayEffectSpecProvider.TryGet 命中才调 RuntimeWorldEditorUtility.ApplyGameplayEffect 走标准 GameplayEffectApplyRequest 路径
-> 未命中的 spec id 通过 GameplayEffectDiagnostics.Log 记录 "layout apply skipped: ... reason=unregistered" 并跳过，不创建 ApplyRequest
-> 不直接写 OwnedGameplayTag / ActiveGameplayEffect / GraphCreateRequest / GraphEdge / BodyMember / GridPosition / BehaviorRequest
```

layout 可以保存 `RopeRelations` 调试数据，字段只记录两个 endpoint 相对 offset 与静态 `DefinitionId`。加载时先重建 fixture 与 `ActiveSpecIds` apply request，再把 `RopeRelations` 翻译为 Relation Protocol GraphCreateRequest；这不会把 layout 数据当作 Graph authority，也不会伪造 GE / OwnedGameplayTag。

layout 可以保存 `ForcedAdjacencyRelations` 调试数据，字段只记录 endpoint A 与 endpoint B 的相对 offset。旧 `SnakeTendonRelations`、`LeaderOffset*` / `FollowerOffset*` 字段只作为 legacy layout 兼容输入读取，新保存不再写旧 snake 字段。强制相邻约束不是 GE 状态，不写入 `ActiveSpecIds`，也不要求 port GE / Ropeable GE。加载时先重建 fixture，再把 `ForcedAdjacencyRelations` 或旧兼容字段翻译为 `RelationCrud.CreateEdge(endpointA, endpointB).WithEdgeTag<ForcedAdjacencyConstraintEdgeTag>()`；这只创建 GraphCreateRequest，并请求 ActiveGameplay tick，不直接写 `GraphEdge` / `ForcedAdjacencyConstraintEdgeTag` authority fact。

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

Debug 面板刷新：

```text
RuntimeWorldEditor.OnGUI
-> 若 RuntimeWorldEditor.DebugEnabled == false，直接返回
-> 开启时按现有面板读取 request inspection / world snapshot / layout 文件列表
-> overlay 只读 OwnedGameplayTag / GraphEdge
-> 不创建 TickDriverRequest、BehaviorRequest、Presentation entity 或 GameObject proxy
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
RuntimeWorldEditorDiagnostics_AreDisabledByDefault
RuntimeWorldEditorDebugSwitch_IsEnabledByDefault
Inspection_ReadsOwnedPortTagsAndHardEdgesWithoutWritingFacts
LayoutPortDirectionPlacesApplyRequestWithoutGraphAuthority
LayoutPortRoundTrip_RebuildsApplyRequestFromActiveGameplayEffect
LayoutMultiPortRoundTrip_PreservesAllActiveSpecIds
LayoutLegacyPortDirectionFieldStillLoadsAsSinglePort
LayoutLegacyPortDirectionsListLoadsAsMultiPort
LayoutNonPortGameplayEffectSpecIdRoundTrip
LayoutSkipsUnregisteredSpecId
SaveLayout_RefreshesStaleSnapshotsBeforeSerialization
ApplyRopeableGameplayEffect_CreatesGeApplyRequestAndActiveGameplayTickOnly
RemoveRopeableGameplayEffect_CreatesRemoveRequestWithoutDeletingActiveEffect
CreateRopeEdge_CreatesGraphCreateRequestOnlyWhenSelectionIsRopeable
CreateRopeEdge_RejectsMissingRopeableWithoutGraphRequest
DeleteRopeEdge_CreatesGraphDestroyRequestOnly
RopeInspection_ReadsRopeFactsWithoutWritingAuthority
RopeTestScene_CreatesRequestsWithoutGraphOrTagAuthority
LayoutRopeRelations_PlaceCreatesGeAndGraphRequestsOnly
SaveLayout_PreservesSelectedRopeRelationDebugDataWithoutWritingAuthority
LayoutForcedAdjacencyRelations_PlaceCreatesGraphRequestsOnly
LegacySnakeTendonRelations_PlaceCreatesForcedAdjacencyGraphRequestsOnly
SaveLayout_PreservesSelectedForcedAdjacencyRelationDebugDataWithoutWritingAuthority
CreateForcedAdjacencyEdge_CreatesGraphCreateRequestWithoutPorts
CreateForcedAdjacencyEdge_AllowsExistingEndpointNeighborWithoutGraphAuthority
DeleteForcedAdjacencyEdge_CreatesGraphDestroyRequestOnly
ForcedAdjacencyClickTool_ClickEndpointsCreatesRequest
ForcedAdjacencyClickTool_ClickExistingPairDeletesLink
ForcedAdjacencyClickTool_CancelClearsPendingWithoutRequest
ForcedAdjacencyInspection_ReadsUndirectedFactsWithoutWritingAuthority
ForcedAdjacencyTestScene_CreatesRequestsWithoutGraphAuthority
```

## 手动端到端验证

```text
1. 运行 `DG Entity/Debug/Setup Move Push Playtest`。
2. Play `BootStrap` 进入 `MovePushDebug`。
3. 确认 `MovePushDebugConsole` 上的 `RuntimeWorldEditor.DebugEnabled` 默认开启。
4. 关闭 `RuntimeWorldEditor.DebugEnabled`，确认 Runtime World Editor 面板和 overlay 消失，鼠标点击场景不会创建 Debug fixture；重新开启后继续验证。
5. 用 Runtime World Editor 放置 `Actor(0,0)` 和 `PushBox(1,0)`。
6. 选中 Actor，点 `Move Right`，确认只出现 `BehaviorStartRequest(尝试移动)`，实体不移动，且入口没有直接创建 MoveRequest；选中 PushBox 或 Wall 时不会创建请求。
7. 点 `Full Tick` 一次，确认 VM 发出 MoveRequest，MoveRequest terminal 为 `PushRequestCreated`，出现 PushRequest，Actor 和 PushBox 都不动，并显示 push-created Trace。
8. 再点 `Full Tick` 一次，确认 PushBox 从 `(1,0)` 到 `(2,0)`，PushRequest 显示 plan / commit / result emitted Trace。
9. 用 `Wall(1,0)` 替代 PushBox，确认 MoveRequest blocked 且显示 blocked Trace。
10. Actor 前方留空，确认 Full Tick 后 Actor 到 `(1,0)`，Trace 显示 plan accepted / commit applied。
11. 设置两个 Actor，分别选中后点 `Set Player`，确认第二个不会覆盖第一个；重复点同一个 Actor 不会新增重复 source。
12. 按 WASD，确认 Debug PlayerControl 为每个被 Set Player 标记的 Actor 各启动一个 `尝试移动` 行为，且只发一个 Full Tick request；Full Tick 后再看到 VM 发出的 MoveRequest。
13. 选中 Actor 点 `Apply Port Right GE`，点 `Full Tick`，再点 `Apply Port Up GE`，再点 `Full Tick`。
14. Save layout，确认生成 json 的 `ActiveSpecIds` 同时包含 Right / Up 对应 spec id 数字，且不写 `EffectKind` / `PortDirection` / `PortDirections` 作为新真相。
15. 删除该 Actor 后 Load layout 并放置，点 `Full Tick`，确认 inspection `Owned ports` 显示 `Right,Up`。
16. 使用旧 `debug-selection.dgentitylayout.json` 加载，确认 PushBox 五连仍正常重建。
17. 手工编辑 layout json 写入未注册 spec id，确认 PlaceLayout 仍创建 fixture，但不创建 ApplyRequest。
18. 全程确认没有正式 tile、没有绕过 TickPipeline / Plan Arbitration / Commit，也没有通过 Trace 创建 Presentation cue。
19. 切换 ForcedAdjacency 工具，点击 A 再点击 B，确认只出现 GraphCreateRequest，ActiveGameplay 后显示 A--B overlay。
20. 再点击 A 与 B 这对已有 unordered pair，确认只出现 GraphDestroyRequest，Cleanup 后 overlay 消失。
21. 全程确认 ForcedAdjacency 工具不需要 port GE / 4 向 port。
```
